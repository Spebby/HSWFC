using System;
using UnityEngine;
using WFC.Core;


namespace WFC.Terrain {
    /// <summary>
    /// Interface for Terrain renderer implementations.
    /// </summary>
    public interface ITerrainRenderer : IDisposable {
        void Render(TerrainRenderContext ctx);
    }

    public enum TerrainRenderStrategy {
        ChunkMesh,
        Tilemap
    }

    public interface ITerrainSpriteSink {
        void AddSprite(Sprite sprite, int x, int y, int order, int layer);
        void AddFlat(Color color, int x, int y, int order);
    }

    public sealed class TerrainRenderContext {
        public readonly Transform Root;
        public readonly CompiledTerrain Terrain;
        readonly int[] _layout;
        public readonly float[] RegionNoise;

        public readonly int Width, Height;
        public readonly float CellSize;
        public readonly WFCTerrainGenerator.ViewMode ViewMode;
        public readonly bool Overlays;
        internal readonly Func<int, Color> SemanticColorAt;

        public TerrainRenderContext(WFCTerrainGenerator generator, Transform root) {
            Root   = root;
            Terrain     = generator.Ct;
            _layout      = generator.Grid.Layout;
            RegionNoise = generator.RegionNoise;

            Width    = generator.Grid.Width;
            Height   = generator.Grid.Height;
            CellSize = generator.Grid.CellSize;
            ViewMode = generator.View;
            Overlays = generator.overlays;
            if (ViewMode == WFCTerrainGenerator.ViewMode.Logic) {
                SemanticColorAt = generator.SemanticColorAt;
            }
        }

        public int TerrainAt(int x, int y) => WFCSolver.IsOutOfBounds(x, y, Width, Height) ? -1 : _layout[y * Width + x];
    }
}
