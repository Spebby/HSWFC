using System;
using System.Collections.Generic;


namespace WFC.Core {
    public static class SemanticGraphCompiler {
        // Path counts can grow exponentially with shared descendants. Check sizes
        // before expanding paths so an oversized authored graph fails predictably.
        public const int MAX_PATH_COUNT = 16_384;
        public const int MAX_PATH_NODE_COUNT = 1_048_576;

        /// <summary>
        /// The hierarchy of an ungrouped terrain set: a root with one leaf per terrain, in terrain order.
        /// Every path is a terrain, so solving it is plain WFC.
        /// </summary>
        public static CompiledSemanticGraph Flat(int terrainCount) {
            if (terrainCount < 1) throw new ArgumentOutOfRangeException(nameof(terrainCount));

            SemanticGraph graph = new(0);
            graph.nodes.Add(new SemanticNode(0));
            for (int terrain = 0; terrain < terrainCount; terrain++) {
                graph.nodes.Add(new SemanticNode(terrain + 1, terrain));
                graph.nodes[0].children.Add(new SemanticEdge(terrain + 1, 1f));
            }

            return Compile(graph, terrainCount);
        }

        public static CompiledSemanticGraph Compile(SemanticGraph graph, int terrainCount) {
            int[] order     = Validate(graph, terrainCount, out int edgeCount);
            int   nodeCount = graph.nodes.Count;
            CompiledSemanticGraph compiled = new() {
                rootId           = graph.rootId,
                nodeCount        = nodeCount,
                terrainCount     = terrainCount,
                childOffsets     = new int[nodeCount + 1],
                childIds         = new int[edgeCount],
                childWeights     = new float[edgeCount],
                leafTerrainIds   = new int[nodeCount],
                nodeBiomeCenters = new float[nodeCount],
                adjacencies      = CompileAdjacencies(graph)
            };

            int edgeIndex = 0;
            for (int nodeId = 0; nodeId < nodeCount; nodeId++) {
                SemanticNode node = graph.nodes[nodeId];
                compiled.childOffsets[nodeId]     = edgeIndex;
                compiled.leafTerrainIds[nodeId]   = node.terrainId;
                compiled.nodeBiomeCenters[nodeId] = node.biomeCenter;

                foreach (SemanticEdge edge in node.children) {
                    compiled.childIds[edgeIndex]     = edge.childId;
                    compiled.childWeights[edgeIndex] = edge.weight;
                    edgeIndex++;
                }
            }

            compiled.childOffsets[nodeCount] = edgeIndex;
            BuildPaths(compiled, order);
            BuildPathBiomeCenters(compiled);
            return compiled;
        }

        static int[] Validate(SemanticGraph graph, int terrainCount, out int edgeCount) {
            if (graph == null) throw new ArgumentNullException(nameof(graph));
            if (terrainCount < 1) throw new ArgumentOutOfRangeException(nameof(terrainCount));
            if (!graph.HasValidReferences()) {
                throw new ArgumentException("The graph contains invalid node or edge references.", nameof(graph));
            }

            if (!graph.TryGetTopologicalOrder(out int[] order)) {
                throw new ArgumentException("The graph contains a cycle.", nameof(graph));
            }

            if (!graph.AllNodesReachableFromRoot()) {
                throw new ArgumentException("Every node must be reachable from the root.", nameof(graph));
            }

            edgeCount = 0;
            for (int nodeId = 0; nodeId < graph.nodes.Count; nodeId++) {
                SemanticNode node = graph.nodes[nodeId];
                if (node.id != nodeId)
                    throw new ArgumentException("Node IDs must match their positions in Nodes.", nameof(graph));

                if (node.children.Count == 0) {
                    if (node.terrainId < 0 || node.terrainId >= terrainCount) {
                        throw new ArgumentException($"Leaf {nodeId} has invalid terrain ID {node.terrainId}.", nameof(graph));
                    }

                    continue;
                }

                if (node.terrainId != -1)
                    throw new ArgumentException($"Non-leaf node {nodeId} must have terrain ID -1.", nameof(graph));

                edgeCount = checked(edgeCount + node.children.Count);
                HashSet<int> seenChildren = new();
                foreach (SemanticEdge edge in node.children) {
                    if (!seenChildren.Add(edge.childId)) {
                        throw new ArgumentException($"Node {nodeId} lists child {edge.childId} twice.", nameof(graph));
                    }

                    if (edge.weight < 0 || float.IsNaN(edge.weight) || float.IsInfinity(edge.weight)) {
                        throw new ArgumentException($"Edge {nodeId} -> {edge.childId} has an invalid weight.", nameof(graph));
                    }
                }
            }

            return order;
        }

        static SemanticAdjacency[] CompileAdjacencies(SemanticGraph graph) {
            switch (graph.adjacencies) {
                case null:
                    throw new ArgumentException("The adjacency list must be initialized.", nameof(graph));
            }

            List<SemanticAdjacency>        result = new();
            HashSet<(int, Direction, int)> seen   = new();
            foreach (SemanticAdjacency rule in graph.adjacencies) {
                if (rule.sourceId < 0 || rule.sourceId >= graph.nodes.Count ||
                    rule.neighborId < 0 || rule.neighborId >= graph.nodes.Count ||
                    (int)rule.direction >= Dirs.COUNT) {
                    throw new ArgumentException("A semantic adjacency has an invalid node ID or direction.",
                                                nameof(graph));
                }

                if (seen.Add((rule.sourceId, rule.direction, rule.neighborId))) {
                    result.Add(rule);
                }

                Direction opposite = Dirs.Opposite(rule.direction);
                if (seen.Add((rule.neighborId, opposite, rule.sourceId))) {
                    result.Add(new SemanticAdjacency(rule.neighborId, opposite, rule.sourceId));
                }
            }

            return result.ToArray();
        }

        // A path is biased by the deepest node on it that states a preference.
        static void BuildPathBiomeCenters(CompiledSemanticGraph graph) {
            graph.pathBiomeCenters = new float[graph.PathCount];
            for (int path = 0; path < graph.PathCount; path++) {
                float center = float.NaN;
                for (int i = graph.pathNodeOffsets[path + 1] - 1; i >= graph.pathNodeOffsets[path]; i--) {
                    float candidate = graph.nodeBiomeCenters[graph.pathNodes[i]];
                    if (float.IsNaN(candidate)) continue;

                    center = candidate;
                    break;
                }

                graph.pathBiomeCenters[path] = center;
                if (!float.IsNaN(center)) graph.HasBiome = true;
            }
        }

        static void BuildPaths(CompiledSemanticGraph graph, int[] order) {
            int[] pathCounts     = new int[graph.nodeCount];
            int[] pathNodeCounts = new int[graph.nodeCount];

            // Length sum includes the current node once for every path below it.
            // All nodes are reachable, so a limit exceeded by any subtree also
            // implies the limit would be exceeded by the whole graph.
            for (int i = order.Length - 1; i >= 0; i--) {
                int nodeId = order[i];
                int start  = graph.childOffsets[nodeId];
                int end    = graph.childOffsets[nodeId + 1];
                if (start == end) {
                    pathCounts[nodeId]     = 1;
                    pathNodeCounts[nodeId] = 1;
                    continue;
                }

                long pathCount     = 0;
                long pathNodeCount = 0;
                for (int edge = start; edge < end; edge++) {
                    int childId = graph.childIds[edge];
                    pathCount     += pathCounts[childId];
                    pathNodeCount += pathNodeCounts[childId] + pathCounts[childId];
                    if (pathCount > MAX_PATH_COUNT || pathNodeCount > MAX_PATH_NODE_COUNT) {
                        throw new ArgumentException($"Semantic graph exceeds the limit of {MAX_PATH_COUNT} paths or {MAX_PATH_NODE_COUNT} total nodes across paths.");
                    }
                }

                pathCounts[nodeId]     = (int)pathCount;
                pathNodeCounts[nodeId] = (int)pathNodeCount;
            }

            int root = graph.rootId;
            graph.pathTerrainIds  = new int[pathCounts[root]];
            graph.pathNodeOffsets = new int[pathCounts[root] + 1];
            graph.pathNodes       = new int[pathNodeCounts[root]];
            graph.pathEdgeIndices = new int[pathNodeCounts[root]];

            // Traverse each distinct path in child ordering. These parallel
            // arrays are a reusable DFS stack, so deep graphs avoid recursion.
            int[] nodes          = new int[graph.nodeCount];
            int[] incomingEdges  = new int[graph.nodeCount];
            int[] nextChildEdges = new int[graph.nodeCount];
            nodes[0]          = root;
            incomingEdges[0]  = -1;
            nextChildEdges[0] = graph.childOffsets[root];

            int pathIndex = 0;
            int nodeOffset = 0;
            int depth      = 0;
            while (depth >= 0) {
                int nodeId    = nodes[depth];
                int terrainId = graph.leafTerrainIds[nodeId];
                if (terrainId >= 0) {
                    int length = depth + 1;
                    graph.pathTerrainIds[pathIndex]    = terrainId;
                    graph.pathNodeOffsets[pathIndex++] = nodeOffset;
                    Array.Copy(nodes, 0, graph.pathNodes, nodeOffset, length);
                    Array.Copy(incomingEdges, 0, graph.pathEdgeIndices, nodeOffset, length);
                    nodeOffset += length;
                    depth--;
                    continue;
                }

                int edge = nextChildEdges[depth];
                if (edge == graph.childOffsets[nodeId + 1]) {
                    depth--;
                    continue;
                }

                nextChildEdges[depth]++;
                int childId = graph.childIds[edge];
                depth++;
                nodes[depth]          = childId;
                incomingEdges[depth]  = edge;
                nextChildEdges[depth] = graph.childOffsets[childId];
            }

            graph.pathNodeOffsets[pathIndex] = nodeOffset;
        }
    }
}
