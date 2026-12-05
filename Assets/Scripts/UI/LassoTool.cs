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

            if (p.Pressed && !p.OverUI && p.InsideMap) {
                lasso.Begin(p.GridPoint);
            } else if (lasso.IsSelecting && !p.OverUI && p.InsideMap && (p.Held || p.Released)) {
                lasso.AddPoint(p.GridPoint);
            }

            if (p.Released)
                lasso.End(ctx.Grid);
        }
    }
}