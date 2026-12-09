using System.Collections.Generic;
using UnityEngine;

namespace WFC.UI {
    public sealed class PaintTool : IMapTool {
        readonly MapEditorContext _ctx;
        readonly HashSet<Vector2Int> _paintedCells = new();

        bool _painting;
        Vector2Int? _lastPainted;

        public int BrushSize { get; set; } = 1;

        public PaintTool(MapEditorContext ctx) => _ctx = ctx;

        public MapToolId Id => MapToolId.Paint;
        public bool ShowsHover => true;

        public void Activate() { }

        public void Deactivate() => ResetStroke();
        public void Cancel() => ResetStroke();

        void ResetStroke() {
            _painting    = false;
            _lastPainted = null;
            _paintedCells.Clear();
        }

        public void OnPointer(in PointerSample p) {
            if (p.Pressed) {
                _painting = !p.OverUI;
                _paintedCells.Clear();
                _lastPainted = null;
            }

            if (!p.Held) {
                ResetStroke();
                return;
            }

            if (!_painting || p.OverUI) return;

            if (!p.InsideMap) {
                _lastPainted = null;
                return;
            }

            if (_lastPainted == p.Cell) return;

            PaintBrush(p.Cell);
            _lastPainted = p.Cell;
        }

        void PaintBrush(Vector2Int center) {
            int extent = BrushFootprint.Extent(BrushSize);

            for (int y = -extent; y <= extent; y++) {
                for (int x = -extent; x <= extent; x++) {
                    if (!BrushFootprint.Contains(x, y, BrushSize)) continue;

                    Vector2Int cell = center + new Vector2Int(x, y);

                    if (!_paintedCells.Add(cell)) continue;

                    _ctx.TryPaint(cell);
                }
            }
        }
    }
}