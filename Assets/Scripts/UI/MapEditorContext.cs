using System;
using UnityEngine;
using WFC.Terrain;


namespace WFC.UI {
    /// <summary>Shared state and services the tools operate on.</summary>
    public sealed class MapEditorContext : IDisposable
    {
        readonly WFCTerrainGenerator generator;
        readonly TilePaletteUI palette;

        public LassoSelection Lasso { get; } = new();
        public PendingEdits Pending { get; } = new();

        public TerrainGrid Grid => generator.Grid;
        public PaintedTerrain Painted => generator.Painted;
        public TerrainDef SelectedTerrain => palette.SelectedTerrain;

        public MapEditorContext(WFCTerrainGenerator generator, TilePaletteUI palette)
        {
            this.generator = generator;
            this.palette   = palette;

            generator.Generated += OnGenerated;
        }

        /// <summary>Paints the palette's selected terrain into PaintedTerrain and records it as pending.</summary>
        public bool TryPaint(Vector2Int cell)
        {
            TerrainDef terrain = SelectedTerrain;
            if (!terrain || Painted == null) return false;

            if (!Painted.PaintTile(cell.x, cell.y, terrain)) return false;

            Pending.Set(cell, terrain);
            return true;
        }

        // A successful generation (from any source, including UIController) applies all
        // painted constraints and may have changed the grid, so previews and selection are stale.
        void OnGenerated()
        {
            Pending.Clear();
            Lasso.Clear();
        }

        public void Dispose() => generator.Generated -= OnGenerated;
    }
}
