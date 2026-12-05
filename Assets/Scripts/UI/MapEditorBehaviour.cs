using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using WFC.Terrain;


namespace WFC.UI {
    /// <summary>Composition root + Unity input adapter. Everything else is plain C# or view-only.</summary>
    public class MapEditorBehaviour : MonoBehaviour {
        [Header("References")] [SerializeField]
        WFCTerrainGenerator generator;

        [SerializeField] TilePaletteUI tilePalette;
        [SerializeField] Camera mapCamera;
        [SerializeField] MapEditorView view;

        [SerializeField] MapToolId startingTool = MapToolId.Paint;

        MapEditorContext ctx;
        MapPointerInput pointer;
        MapToolController tools;

        void Start() {
            ctx = new MapEditorContext(generator, tilePalette);
            pointer = new MapPointerInput(generator, mapCamera);
            tools   = new MapToolController();

            tools.Register(new PaintTool(ctx));
            tools.Register(new LassoTool(ctx));
            tools.Select(startingTool);

            view.Bind(ctx, tools);
        }

        void OnDestroy() => ctx?.Dispose();

        void Update() {
            Mouse mouse = Mouse.current;

            if (mouse == null) {
                view.SetHover(null);
                return;
            }

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                tools.Cancel();

            bool overUI = EventSystem.current != null &&
                          EventSystem.current.IsPointerOverGameObject();

            ButtonControl left = mouse.leftButton;

            PointerSample sample = pointer.Sample(
                mouse.position.ReadValue(),
                left.wasPressedThisFrame,
                left.isPressed,
                left.wasReleasedThisFrame,
                overUI
            );

            tools.Dispatch(sample);

            if (tools.Active != null && tools.Active.ShowsHover && sample.InsideMap && !sample.OverUI)
                view.SetHover(sample.Cell);
            else
                view.SetHover(null);
        }

        // ---- Hooked up to UI buttons (same names MapPainter used) ----

        public void SelectPaintTool() => tools.Select(MapToolId.Paint);
        public void SelectLassoTool() => tools.Select(MapToolId.Lasso);

        public void FillSelection() {
            if (!ctx.Lasso.HasSelection || !ctx.SelectedTerrain) return;

            foreach (Vector2Int cell in ctx.Lasso.SelectedCells)
                ctx.TryPaint(cell);

            ctx.Lasso.Clear();
        }

        public void Regenerate() {
            if (!ctx.Pending.Any) return;

            // On success the generator's Generated event clears pending edits + selection.
            generator.Generate();

            if (!generator.LastGenerationSucceeded)
                view.ShowMessage("Generation failed. Try editing your tiles.");
        }
    }
}