using System;
using System.Collections.Generic;
using Unity.Mathematics;

namespace WFC.Core {
    /// <summary>
    /// Expands terrain rules into path rules, the tile alphabet the kernel solves over. A path is a
    /// terrain in the context of the nodes above it, so two paths ending at the same terrain can differ
    /// in what may neighbour them. Everything the kernel reads about tiles (support, mustExist, window
    /// targets and markers, weights) comes out indexed by path.
    /// </summary>
    internal static class PathRules {
        const long MAX_BYTES = 64L * 1024 * 1024;

        public static WFCRules Expand(WFCRules terrain, CompiledSemanticGraph graph) {
            int terrainCount = terrain.count, terrainWords = terrain.wordsPerDomain;
            int pathCount   = graph.PathCount, pathWords = (pathCount + 63) / 64;
            if (graph.TerrainCount != terrainCount)
                throw new ArgumentException("The semantic graph must match the rules' terrain count.", nameof(graph));

            long supportWords = (long)Dirs.COUNT * pathCount * pathWords;
            if (supportWords * sizeof(ulong) > MAX_BYTES) {
                throw new ArgumentException(
                    $"Path adjacency needs {supportWords * sizeof(ulong) >> 20} MiB, above the {MAX_BYTES >> 20} MiB limit. Simplify the graph.", nameof(graph));
            }

            ulong[] pathsOfTerrain = new ulong[checked(terrainCount * pathWords)];
            for (int path = 0; path < pathCount; path++)
                pathsOfTerrain[graph.PathTerrainIds[path] * pathWords + (path >> 6)] |= 1UL << (path & 63);

            // Terrain adjacency, lifted to paths: a path supports every path of every terrain its terrain supports.
            ulong[] support  = new ulong[(int)supportWords];
            ulong[] expanded = new ulong[checked(terrainCount * pathWords)];
            for (int d = 0; d < Dirs.COUNT; d++) {
                Array.Clear(expanded, 0, expanded.Length);
                for (int t = 0; t < terrainCount; t++)
                    ExpandInto(terrain.support, (d * terrainCount + t) * terrainWords, terrainWords, terrainCount, pathsOfTerrain, pathWords, expanded, t * pathWords);

                for (int path = 0; path < pathCount; path++)
                    Array.Copy(expanded, graph.PathTerrainIds[path] * pathWords, support, (d * pathCount + path) * pathWords, pathWords);
            }

            ApplyDeclarations(terrain, graph, support, pathsOfTerrain, pathCount, pathWords);

            ulong[] mustExist = new ulong[Dirs.COUNT * pathWords];
            for (int d = 0; d < Dirs.COUNT; d++) {
                ExpandInto(terrain.mustExist, d * terrainWords, terrainWords, terrainCount, pathsOfTerrain, pathWords, mustExist, d * pathWords);
            }

            int     windowCount = terrain.windowCount;
            ulong[] targets     = new ulong[checked(windowCount * pathWords)];
            ulong[] markers     = new ulong[checked(windowCount * pathWords)];
            for (int k = 0; k < windowCount; k++) {
                ExpandInto(terrain.windowTargets, k * terrainWords, terrainWords, terrainCount, pathsOfTerrain, pathWords, targets, k * pathWords);
                ExpandInto(terrain.windowMarkers, k * terrainWords, terrainWords, terrainCount, pathsOfTerrain, pathWords, markers, k * pathWords);
            }

            float[] weight = new float[pathCount];
            for (int path = 0; path < pathCount; path++) weight[path] = terrain.weight[graph.PathTerrainIds[path]];

            return new WFCRules(pathCount, pathWords, weight, support, null, mustExist, targets, markers, terrain.windowFeasible);
        }

        /// <summary>
        /// Applies the graph's adjacency declarations. For a direction that has any, a path may neighbour the paths
        /// through every neighbour node declared by any node on it, and nothing else; the terrain table is not
        /// consulted there. Reciprocals are already in the declaration list, so the result is symmetric. Explicit
        /// directional terrain restrictions are applied on top. Directions without declarations keep the terrain table.
        /// </summary>
        static void ApplyDeclarations(WFCRules terrain, CompiledSemanticGraph graph, ulong[] support,
            ulong[] pathsOfTerrain, int pathCount, int pathWords) {
            SemanticAdjacency[] rules = graph.Adjacencies;
            if (rules.Length == 0) return;

            int terrainCount = terrain.count, terrainWords = terrain.wordsPerDomain;

            // Paths passing through each node that a declaration names as a neighbour.
            var pathsThrough = new Dictionary<int, ulong[]>();
            var neighbours    = new Dictionary<int, List<int>>[Dirs.COUNT];
            foreach (SemanticAdjacency rule in rules) {
                if (!pathsThrough.ContainsKey(rule.neighborId)) pathsThrough.Add(rule.neighborId, new ulong[pathWords]);

                neighbours[(int)rule.direction] ??= new Dictionary<int, List<int>>();
                if (!neighbours[(int)rule.direction].TryGetValue(rule.sourceId, out List<int> list)) {
                    list = new List<int>();
                    neighbours[(int)rule.direction].Add(rule.sourceId, list);
                }

                list.Add(rule.neighborId);
            }

            for (int path = 0; path < pathCount; path++) {
                for (int e = graph.PathNodeOffsets[path]; e < graph.PathNodeOffsets[path + 1]; e++) {
                    if (pathsThrough.TryGetValue(graph.PathNodes[e], out ulong[] mask))
                        mask[path >> 6] |= 1UL << (path & 63);
                }
            }

            ulong[] directional = terrain.directionalSupport == null ? null : new ulong[checked(terrainCount * pathWords)];
            for (int d = 0; d < Dirs.COUNT; d++) {
                if (neighbours[d] == null) continue;

                if (directional != null) {
                    Array.Clear(directional, 0, directional.Length);
                    for (int t = 0; t < terrainCount; t++)
                        ExpandInto(terrain.directionalSupport, (d * terrainCount + t) * terrainWords, terrainWords, terrainCount, pathsOfTerrain, pathWords, directional, t * pathWords);
                }

                for (int path = 0; path < pathCount; path++) {
                    int row = (d * pathCount + path) * pathWords;
                    Array.Clear(support, row, pathWords);

                    for (int e = graph.PathNodeOffsets[path]; e < graph.PathNodeOffsets[path + 1]; e++) {
                        if (!neighbours[d].TryGetValue(graph.PathNodes[e], out List<int> list)) continue;

                        foreach (int neighbour in list) {
                            ulong[] through = pathsThrough[neighbour];
                            for (int j = 0; j < pathWords; j++) support[row + j] |= through[j];
                        }
                    }

                    if (directional == null) continue;

                    int from = graph.PathTerrainIds[path] * pathWords;
                    for (int j = 0; j < pathWords; j++) support[row + j] &= directional[from + j];
                }
            }
        }

        /// <summary>ORs the paths of every terrain set in a terrain-level mask into a path-level mask.</summary>
        static void ExpandInto(ulong[] source, int sourceOffset, int sourceWords, int terrainCount,
            ulong[] pathsOfTerrain, int pathWords, ulong[] destination, int destinationOffset) {
            for (int w = 0; w < sourceWords; w++) {
                ulong bits = source[sourceOffset + w];
                while (bits != 0UL) {
                    int terrain = (w << 6) + math.tzcnt(bits);
                    bits &= bits - 1UL;
                    if (terrain >= terrainCount) continue;

                    int from = terrain * pathWords;
                    for (int j = 0; j < pathWords; j++) destination[destinationOffset + j] |= pathsOfTerrain[from + j];
                }
            }
        }
    }
}
