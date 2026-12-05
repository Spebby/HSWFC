using UnityEngine;
using WFC.Terrain;


namespace WFC.UI {
    /// <summary>Converts raw pointer state into grid-space samples. Knows nothing about tools.</summary>
    public sealed class MapPointerInput {
        readonly WFCTerrainGenerator generator;
        readonly Camera camera;

        public MapPointerInput(WFCTerrainGenerator generator, Camera camera) {
            this.generator = generator;
            this.camera    = camera;
        }

        public PointerSample Sample(
            Vector2 screenPosition, bool pressed, bool held, bool released, bool overUI) {
            // Grid is replaced on every Generate(), so always read it fresh.
            TerrainGrid grid = generator.Grid;

            if (grid == null || !camera.pixelRect.Contains(screenPosition))
                return Outside(overUI, pressed, held, released);

            Transform t     = generator.transform;
            Ray       ray   = camera.ScreenPointToRay(screenPosition);
            Plane     plane = new(t.forward, t.position);

            if (!plane.Raycast(ray, out float distance))
                return Outside(overUI, pressed, held, released);

            Vector3    local  = t.InverseTransformPoint(ray.GetPoint(distance));
            Vector2    point  = grid.LocalToGrid(local);
            Vector2Int cell   = grid.LocalToCell(local);
            bool       inside = grid.ContainsGridPosition(point) && grid.Contains(cell);

            return new PointerSample(overUI, inside, point, cell, pressed, held, released);
        }

        static PointerSample Outside(bool overUI, bool pressed, bool held, bool released) =>
            new(overUI, false, default, default, pressed, held, released);
    }
}