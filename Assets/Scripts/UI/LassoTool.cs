namespace WFC.UI {
    public sealed class LassoTool : IMapTool {
        readonly MapEditorContext ctx;

        public LassoTool(MapEditorContext ctx) => this.ctx = ctx;

        public MapToolId Id => MapToolId.Lasso;
        public bool ShowsHover => false;

        public void Activate() { }
        public void Deactivate() => ctx.Lasso.Clear();
        public void Cancel() => ctx.Lasso.Clear();

        public void OnPointer(in PointerSample p) {
            LassoSelection lasso = ctx.Lasso;

            if (p is { Pressed: true, OverUI: false, InsideMap: true }) {
                lasso.Begin(p.GridPoint);
            } else if (lasso.IsSelecting && p is { OverUI: false, InsideMap: true } && (p.Held || p.Released)) {
                lasso.AddPoint(p.GridPoint);
            }

            if (p.Released) {
                lasso.End(ctx.Grid);
            }
        }
    }
}