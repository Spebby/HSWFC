using System;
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

        public event Action<MapToolId> ActiveToolChanged;

        PaintTool _paintTool;

        public int BrushSize {
            get => _paintTool?.BrushSize ?? 1;
            set {
                if (_paintTool != null)
                    _paintTool.BrushSize = Mathf.Max(1, value);
            }
        }

        public bool IsPaintToolActive => _tools?.Active?.Id == MapToolId.Paint;

        void Awake() {
            _ctx     = new MapEditorContext(generator, tilePalette);
            _pointer = new MapPointerInput(generator, mapCamera);
            _tools   = new MapToolController();

            _paintTool = new PaintTool(_ctx);

            _tools.Register(_paintTool);
            _tools.Register(new RectangleTool(_ctx));
            _tools.Register(new LassoTool(_ctx));
            _tools.Select(startingTool);
        }

        void Start() {
            view.Bind(_ctx, _tools);
            ActiveToolChanged?.Invoke(startingTool);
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
                int brushSize = _tools.Active is PaintTool paint ? paint.BrushSize : 1;
                view.SetHover(sample.Cell, brushSize);
            } else {
                view.SetHover(null);
            }
        }

        // ---- Hooked up to UI buttons (same names MapPainter used) ----
        public void SelectPaintTool() => SelectTool(MapToolId.Paint);
        public void SelectRectangleTool() => SelectTool(MapToolId.Rectangle);
        public void SelectLassoTool() => SelectTool(MapToolId.Lasso);

        void SelectTool(MapToolId id) {
            _tools.Select(id);
            ActiveToolChanged?.Invoke(id);
        }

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