using System;
using UnityEngine;
using WFC.Terrain;


namespace WFC.UI {
    /// <summary>Shared state and services the tools operate on.</summary>
    public sealed class MapEditorContext : IDisposable {
        readonly WFCTerrainGenerator generator;
        readonly TilePaletteUI palette;

        public PolygonSelection Polygon { get; } = new();
        public PendingEdits Pending { get; } = new();

        public TerrainGrid Grid => generator.Grid;
        public PaintedTerrain Painted => generator.Painted;
        public SemanticTile SelectedTile => palette.SelectedTile;

        public MapEditorContext(WFCTerrainGenerator generator, TilePaletteUI palette) {
            this.generator = generator;
            this.palette   = palette;

            generator.Generated += OnGenerated;
        }

        /// <summary>Paints the palette's selected tile (leaf or meta-tile) into PaintedTerrain and records it as pending.</summary>
        public bool TryPaint(Vector2Int cell) {
            SemanticTile tile = SelectedTile;
            if (tile == null || Painted == null) return false;

            if (!Painted.PaintNode(cell.x, cell.y, tile.NodeId)) return false;

            Pending.Set(cell, tile);
            return true;
        }

        // A successful generation (from any source, including UIController) applies all
        // painted constraints and may have changed the grid, so previews and selection are stale.
        void OnGenerated() {
            Pending.Clear();
            Polygon.Clear();
        }

        public void Dispose() => generator.Generated -= OnGenerated;
    }
}