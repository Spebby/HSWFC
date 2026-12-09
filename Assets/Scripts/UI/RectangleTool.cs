using UnityEngine;

namespace WFC.UI {
    public sealed class RectangleTool : IMapTool {
        readonly MapEditorContext _ctx;
        readonly Vector2[] _corners = new Vector2[4];

        Vector2 _start;

        public RectangleTool(MapEditorContext ctx) => this._ctx = ctx;

        public MapToolId Id => MapToolId.Rectangle;
        public bool ShowsHover => false;

        public void Activate() { }
        public void Deactivate() => _ctx.Polygon.Clear();
        public void Cancel() => _ctx.Polygon.Clear();

        public void OnPointer(in PointerSample p) {
            PolygonSelection selection = _ctx.Polygon;

            if (p is { Pressed: true, OverUI: false, InsideMap: true }) {
                _start = p.GridPoint;
                UpdateRectangle(selection, _start);
            } else if (selection.IsSelecting &&
                       p is { OverUI: false, InsideMap: true } &&
                       (p.Held || p.Released)) {
                UpdateRectangle(selection, p.GridPoint);
            }

            if (p.Released)
                selection.End(_ctx.Grid);
        }

        void UpdateRectangle(PolygonSelection selection, Vector2 end) {
            _corners[0] = new Vector2(_start.x, _start.y);
            _corners[1] = new Vector2(end.x, _start.y);
            _corners[2] = new Vector2(end.x, end.y);
            _corners[3] = new Vector2(_start.x, end.y);

            selection.SetPolygon(_corners);
        }
    }
}