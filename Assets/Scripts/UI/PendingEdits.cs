using System;
using System.Collections.Generic;
using UnityEngine;
using WFC.Terrain;


namespace WFC.UI {
    /// <summary>Cells painted since the last successful generation. ViewMode-facing bookkeeping only;
    /// the actual constraints live in PaintedTerrain.</summary>
    public sealed class PendingEdits {
        readonly Dictionary<Vector2Int, SemanticTile> edits = new();

        public int Count => edits.Count;
        public bool Any => edits.Count > 0;

        public event Action<Vector2Int, SemanticTile> EditSet;
        public event Action Cleared;

        public void Set(Vector2Int cell, SemanticTile terrain) {
            edits[cell] = terrain;
            EditSet?.Invoke(cell, terrain);
        }

        public void Clear() {
            if (edits.Count == 0) return;

            edits.Clear();
            Cleared?.Invoke();
        }
    }
}