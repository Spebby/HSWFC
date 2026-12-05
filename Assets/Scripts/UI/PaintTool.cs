using UnityEngine;


namespace WFC.UI {
    public sealed class PaintTool : IMapTool {
        readonly MapEditorContext ctx;

        bool painting;
        Vector2Int? lastPainted;

        public PaintTool(MapEditorContext ctx) => this.ctx = ctx;

        public MapToolId Id => MapToolId.Paint;
        public bool ShowsHover => true;

        public void Activate() { }

        public void Deactivate() {
            painting    = false;
            lastPainted = null;
        }

        public void Cancel() { }

        public void OnPointer(in PointerSample p) {
            // A stroke only starts if the press began outside the UI.
            if (p.Pressed) painting = !p.OverUI;

            if (!p.Held) {
                painting    = false;
                lastPainted = null;
                return;
            }

            if (!painting || p.OverUI) return;

            if (!p.InsideMap) {
                lastPainted = null;
                return;
            }

            if (lastPainted == p.Cell) return;

            ctx.TryPaint(p.Cell);
            lastPainted = p.Cell;
        }
    }
}