using System.Collections.Generic;
using UnityEngine;


namespace WFC.Terrain {
    public sealed class PaintedTerrain {
        TerrainGrid grid;
        TerrainSet terrainSet;
        readonly Dictionary<Vector2Int, TerrainDef> paintedTiles = new();

		internal PaintedTerrain() { }
        internal void Bind(TerrainGrid grid, TerrainSet terrainSet) {
            this.grid = grid;
            this.terrainSet = terrainSet;
        }

		public bool PaintTile(int x, int y, TerrainDef terrain) {
			// TODO: do actual checks to ensure painted attempt is valid

			if (grid == null || !grid.Contains(x, y)) return false;
			if (!terrain || !terrainSet || !terrainSet.terrains.Contains(terrain)) return false;
			paintedTiles[new Vector2Int(x, y)] = terrain;
			return true;
		}

        public void EraseTile(int x, int y) {
            paintedTiles.Remove(new Vector2Int(x, y));
        }

        public void ClearPainting() {
            paintedTiles.Clear();
        }

        public int Count => paintedTiles.Count;

        public IEnumerable<KeyValuePair<Vector2Int, TerrainDef>> Tiles => paintedTiles;
    }
}
