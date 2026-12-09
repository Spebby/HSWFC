using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using WFC.Terrain;


namespace WFC.UI {
    /// <summary>Composition root + Unity input adapter. Everything else is plain C# or ViewMode-only.</summary>
    public class MapEditorBehaviour : MonoBehaviour {
        [Header("References")] [SerializeField]
        WFCTerrainGenerator generator;

        [SerializeField] TilePaletteUI tilePalette;
        [SerializeField] Camera mapCamera;
        [SerializeField] MapEditorView view;

        [SerializeField] MapToolId startingTool = MapToolId.Paint;

        MapEditorContext _ctx;
        MapPointerInput _pointer;
        MapToolController _tools;

        void Start() {
            _ctx = new MapEditorContext(generator, tilePalette);
            _pointer = new MapPointerInput(generator, mapCamera);
            _tools   = new MapToolController();

            _tools.Register(new PaintTool(_ctx));
            _tools.Register(new RectangleTool(_ctx));
            _tools.Register(new LassoTool(_ctx));
            _tools.Select(startingTool);

            view.Bind(_ctx, _tools);
        }

        void OnDestroy() => _ctx?.Dispose();

        void Update() {
            Mouse mouse = Mouse.current;

            if (mouse == null) {
                view.SetHover(null);
                return;
            }

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) _tools.Cancel();

            bool overUI = EventSystem.current && EventSystem.current.IsPointerOverGameObject();

            var left = mouse.leftButton;

            PointerSample sample = _pointer.Sample(
                mouse.position.ReadValue(),
                left.wasPressedThisFrame,
                left.isPressed,
                left.wasReleasedThisFrame,
                overUI
            );

            _tools.Dispatch(sample);

            if (_tools.Active is { ShowsHover: true } && sample is { InsideMap: true, OverUI: false }) {
                view.SetHover(sample.Cell);
            } else {
                view.SetHover(null);
            }
        }

        // ---- Hooked up to UI buttons (same names MapPainter used) ----

        public void SelectPaintTool() => _tools.Select(MapToolId.Paint);
        public void SelectRectangleTool() => _tools.Select(MapToolId.Rectangle);
        public void SelectLassoTool() => _tools.Select(MapToolId.Lasso);

        public void FillSelection() {
            if (!_ctx.Polygon.HasSelection || _ctx.SelectedTile == null) return;

            foreach (Vector2Int cell in _ctx.Polygon.SelectedCells) {
                _ctx.TryPaint(cell);
            }

            _ctx.Polygon.Clear();
        }

        public void Regenerate() {
            if (!_ctx.Pending.Any) return;

            // On success the generator's Generated event clears pending edits + selection.
            generator.Generate();

            if (!generator.LastGenerationSucceeded) {
                view.ShowMessage("Generation failed. Try editing your tiles.");
            }
        }
    }
}