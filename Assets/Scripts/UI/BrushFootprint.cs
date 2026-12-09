using UnityEngine;


namespace WFC.UI {
    public static class BrushFootprint {
        public static int Extent(int size) =>
            Mathf.CeilToInt(Mathf.Max(1, size) * 0.5f);

        public static bool Contains(int x, int y, int size) {
            float radius = Mathf.Max(1, size) * 0.5f;
            return x * x + y * y <= radius * radius;
        }
    }
}