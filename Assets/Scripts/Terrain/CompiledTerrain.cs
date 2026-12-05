using UnityEngine;
using WFC.Core;

namespace WFC.Terrain {
    /// <summary>
    /// A semantic graph compiled for generation: the solver's rules and hierarchy, plus the lookup tables used to
    /// place sprites once a layout is solved. Terrain IDs are indices into <see cref="Defs"/>.
    /// </summary>
    public class CompiledTerrain {
        public int Count;
        public TerrainDef[] Defs;

        // Terrain-level rules: the overlay windows. Adjacency comes from the graph.
        public WFCRules Rules;
        public CompiledSemanticGraph SemanticGraph;

        // Render data.
        public Sprite[][] BaseVariants;
        public int[] OverlayRank;          // Draw order: lower priority first.
        public ulong[] OverlayTargets;     // [tile * wordsPerDomain] -> tiles it can overlay.
        public Sprite[][][] OverlayByMask; // [overlay tile][raw 8-bit mask] -> sprites.
    }
}
