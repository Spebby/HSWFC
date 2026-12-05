using System.Collections.Generic;
using UnityEngine;


namespace WFC.Terrain {
    public sealed class TerrainGrid {
        public int Width { get; }
        public int Height { get; }
        public float CellSize { get; }

        public int[] Layout { get; internal set; }

        public TerrainGrid(int width, int height, float cellSize = 1f) {
            Width    = Mathf.Max(1, width);
            Height   = Mathf.Max(1, height);
            CellSize = cellSize;
        }

        public bool Contains(int x, int y) =>
            x >= 0 && x < Width &&
            y >= 0 && y < Height;

        public bool Contains(Vector2Int cell) => Contains(cell.x, cell.y);

        public int GetIndex(int x, int y) => Contains(x, y) ? y * Width + x : -1;

        public Vector2Int GetCell(int index) => new(index % Width, index / Width);

        public Vector3 GridToLocal(Vector2 point, float depth = 0f) => new(point.x * CellSize, point.y * CellSize, depth);

        public Vector3 CellToLocal(Vector2Int cell, float depth = 0f) => GridToLocal(cell, depth);

        public Vector2 LocalToGrid(Vector3 localPosition) => new(localPosition.x / CellSize, localPosition.y / CellSize);

        public Vector2Int LocalToCell(Vector3 localPosition) {
            Vector2 point = LocalToGrid(localPosition);

            return new Vector2Int(
                Mathf.FloorToInt(point.x + 0.5f),
                Mathf.FloorToInt(point.y + 0.5f)
            );
        }

        public bool ContainsGridPosition(Vector2 point) =>
            point.x >= -0.5f && point.x <= Width - 0.5f &&
            point.y >= -0.5f && point.y <= Height - 0.5f;
    }
}