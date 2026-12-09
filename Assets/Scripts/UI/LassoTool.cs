namespace WFC.UI {
    public sealed class LassoTool : IMapTool {
        readonly MapEditorContext ctx;

        public LassoTool(MapEditorContext ctx) => this.ctx = ctx;

        public MapToolId Id => MapToolId.Lasso;
        public bool ShowsHover => false;

        public void Activate() { }
        public void Deactivate() => ctx.Polygon.Clear();
        public void Cancel() => ctx.Polygon.Clear();

        public void OnPointer(in PointerSample p) {
            PolygonSelection polygon = ctx.Polygon;

            if (p is { Pressed: true, OverUI: false, InsideMap: true }) {
                polygon.Begin(p.GridPoint);
            } else if (polygon.IsSelecting && p is { OverUI: false, InsideMap: true } && (p.Held || p.Released)) {
                polygon.AddPoint(p.GridPoint);
            }

            if (p.Released) {
                polygon.End(ctx.Grid);
            }
        }
    }
}