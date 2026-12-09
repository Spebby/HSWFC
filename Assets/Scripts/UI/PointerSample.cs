using UnityEngine;

namespace WFC.UI {
    /// <summary>One frame of pointer state, already resolved into grid space.</summary>
    public readonly struct PointerSample {
        public readonly bool OverUI;
        public readonly bool InsideMap;
        public readonly Vector2 GridPoint;
        public readonly Vector2Int Cell;
        public readonly bool Pressed;
        public readonly bool Held;
        public readonly bool Released;

        public PointerSample(bool overUI, bool insideMap, Vector2 gridPoint, Vector2Int cell, bool pressed, bool held, bool released) {
            OverUI    = overUI;
            InsideMap = insideMap;
            GridPoint = gridPoint;
            Cell      = cell;
            Pressed   = pressed;
            Held      = held;
            Released  = released;
        }
    }
}