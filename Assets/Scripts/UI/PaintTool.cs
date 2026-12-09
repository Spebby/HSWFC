using UnityEngine;


namespace WFC.UI {
    public sealed class PaintTool : IMapTool {
        readonly MapEditorContext _ctx;
        bool _painting;
        Vector2Int? _lastPainted;

        public PaintTool(MapEditorContext ctx) => _ctx = ctx;

        public MapToolId Id => MapToolId.Paint;
        public bool ShowsHover => true;

        public void Activate() { }

        public void Deactivate() {
            _painting    = false;
            _lastPainted = null;
        }

        public void Cancel() { }

        public void OnPointer(in PointerSample p) {
            // A stroke only starts if the press began outside the UI.
            if (p.Pressed) _painting = !p.OverUI;

            if (!p.Held) {
                _painting    = false;
                _lastPainted = null;
                return;
            }

            if (!_painting || p.OverUI) return;

            if (!p.InsideMap) {
                _lastPainted = null;
                return;
            }

            if (_lastPainted == p.Cell) return;

            _ctx.TryPaint(p.Cell);
            _lastPainted = p.Cell;
        }
    }
}