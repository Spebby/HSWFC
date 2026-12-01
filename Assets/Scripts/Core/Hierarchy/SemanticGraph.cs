using System.Collections.Generic;
using System.Linq;


namespace WFC.Core {
    /// <summary>A rooted DAG whose node IDs match their indices in <see cref="nodes"/>.</summary>
    public class SemanticGraph {
        public readonly int rootId;
        public readonly List<SemanticNode> nodes = new();
        public readonly List<SemanticAdjacency> adjacencies = new();

        public SemanticGraph(int rootId) => this.rootId = rootId;

        public bool IsLeaf(int nodeId) => nodes[nodeId].children.Count == 0;

        /// <summary>Permits paths through <paramref name="neighborId"/> beside paths through <paramref name="sourceId"/> in all eight directions.</summary>
        public void AllowNeighbors(int sourceId, int neighborId) {
            for (int d = 0; d < Dirs.COUNT; d++)
                adjacencies.Add(new SemanticAdjacency(sourceId, (Direction)d, neighborId));
        }

        public HashSet<int> GetLeafIds(int nodeId) {
            HashSet<int> leaves = new();
            foreach (int reachableId in GetReachableIds(nodeId).Where(IsLeaf)) {
                leaves.Add(reachableId);
            }

            return leaves;
        }

        public bool HasValidReferences() {
            if (nodes == null || rootId < 0 || rootId >= nodes.Count) return false;
            return nodes.All(node => !node.children.Any(edge => edge is not { childId: >= 0 } || edge.childId >= nodes.Count));
        }

        public bool HasCycle() => !TryGetTopologicalOrder(out _);

        public bool AllNodesReachableFromRoot() =>
            GetReachableIds(rootId).Count == nodes.Count;

        HashSet<int> GetReachableIds(int startNode) {
            HashSet<int> reachable = new() { startNode };
            Stack<int>   pending   = new();
            pending.Push(startNode);

            while (pending.Count > 0) {
                foreach (SemanticEdge edge in
                         nodes[pending.Pop()].children.Where(edge => reachable.Add(edge.childId))) {
                    pending.Push(edge.childId);
                }
            }

            return reachable;
        }

        // Kahn's algorithm emits parents before children. A cycle leaves some nodes unprocessed.
        internal bool TryGetTopologicalOrder(out int[] order) {
            int nodeCount = nodes.Count;
            order = new int[nodeCount];
            int[] incoming = new int[nodeCount];

            foreach (SemanticEdge edge in nodes.SelectMany(node => node.children)) {
                incoming[edge.childId]++;
            }

            // Reuse the output array as a queue of nodes with no remaining parents.
            int written = 0;
            for (int nodeId = 0; nodeId < nodeCount; nodeId++) {
                if (incoming[nodeId] == 0) order[written++] = nodeId;
            }

            for (int read = 0; read < written; read++) {
                foreach (SemanticEdge edge in nodes[order[read]].children.Where(edge => --incoming[edge.childId] == 0)) {
                    order[written++] = edge.childId;
                }
            }

            return written == nodeCount;
        }
    }
}