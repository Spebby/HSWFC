using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WFC.Terrain;


namespace WFC.UI {
    public class MapEditorView : MonoBehaviour {
        [Header("References")]
        [SerializeField] WFCTerrainGenerator generator;

        [Header("Hover")]
        [SerializeField] GameObject hoverHighlight;

        [Header("Pending Edits")]
        [SerializeField] PaintedTilePreview paintedTilePreview;

        [SerializeField] TMP_Text pendingEditsLabel;
        [SerializeField] Button applyChangesButton;

        [Header("Lasso")]
        [SerializeField] LineRenderer outline;
        [SerializeField] GameObject highlightPrefab;
        [SerializeField] Transform highlightContainer;

        [Header("Tool Buttons")]
        [SerializeField] Button paintButton;

        [SerializeField] Button lassoButton;
        [SerializeField] Color normalToolColor = new Color32(48, 70, 61, 255);
        [SerializeField] Color selectedToolColor = new Color32(100, 130, 100, 255);

        readonly List<GameObject> highlightPool = new();

        MapEditorContext ctx;
        MapToolController tools;

        public void Bind(MapEditorContext context, MapToolController toolController) {
            Unbind();

            ctx   = context;
            tools = toolController;

            ctx.Lasso.PointsChanged    += OnLassoPointsChanged;
            ctx.Lasso.SelectionChanged += OnLassoSelectionChanged;
            ctx.Pending.EditSet        += OnEditSet;
            ctx.Pending.Cleared        += OnPendingCleared;
            tools.ActiveToolChanged    += OnToolChanged;

            SetHover(null);
            OnLassoPointsChanged();
            OnLassoSelectionChanged();
            RefreshPending();
            OnToolChanged(tools.Active?.Id ?? MapToolId.Paint);
        }

        void Unbind() {
            if (ctx == null) return;

            ctx.Lasso.PointsChanged    -= OnLassoPointsChanged;
            ctx.Lasso.SelectionChanged -= OnLassoSelectionChanged;
            ctx.Pending.EditSet        -= OnEditSet;
            ctx.Pending.Cleared        -= OnPendingCleared;
            tools.ActiveToolChanged    -= OnToolChanged;

            ctx   = null;
            tools = null;
        }

        void OnDestroy() => Unbind();

        public void SetHover(Vector2Int? cell) {
            TerrainGrid grid = generator.Grid;

            if (!cell.HasValue || grid == null) {
                hoverHighlight.SetActive(false);
                return;
            }

            hoverHighlight.SetActive(true);
            PlaceCellObject(hoverHighlight.transform, grid, cell.Value, 0f);
        }

        void OnLassoPointsChanged() {
            IReadOnlyList<Vector2> points = ctx.Lasso.Points;
            TerrainGrid            grid   = generator.Grid;

            outline.positionCount = points.Count;
            outline.loop          = !ctx.Lasso.IsSelecting && points.Count >= 3;

            if (grid == null) return;

            for (int i = 0; i < points.Count; i++) {
                outline.SetPosition(
                    i,
                    generator.transform.TransformPoint(grid.GridToLocal(points[i], -0.1f))
                );
            }
        }

        void OnLassoSelectionChanged() {
            TerrainGrid grid = generator.Grid;
            int         used = 0;

            if (grid != null) {
                foreach (Vector2Int cell in ctx.Lasso.SelectedCells) {
                    if (used == highlightPool.Count)
                        highlightPool.Add(Instantiate(highlightPrefab, highlightContainer));

                    GameObject highlight = highlightPool[used++];
                    highlight.SetActive(true);
                    PlaceCellObject(highlight.transform, grid, cell, -0.05f);
                }
            }

            for (int i = used; i < highlightPool.Count; i++)
                highlightPool[i].SetActive(false);
        }

        void PlaceCellObject(Transform t, TerrainGrid grid, Vector2Int cell, float depth) {
            t.position   = generator.transform.TransformPoint(grid.CellToLocal(cell, depth));
            t.localScale = new Vector3(grid.CellSize, grid.CellSize, 1f);
        }

        void OnEditSet(Vector2Int cell, TerrainDef terrain) {
            paintedTilePreview.ShowPreview(cell, terrain);
            RefreshPending();
        }

        void OnPendingCleared() {
            paintedTilePreview.ClearPreviews();
            RefreshPending();
        }

        void RefreshPending() {
            int count = ctx.Pending.Count;

            pendingEditsLabel.text = count switch {
                0 => "No pending edits",
                1 => "1 pending tile edit",
                _ => $"{count} pending tile edits"
            };

            applyChangesButton.interactable = ctx.Pending.Any;
        }

        public void ShowMessage(string message) => pendingEditsLabel.text = message;

        void OnToolChanged(MapToolId active) {
            paintButton.image.color = active == MapToolId.Paint ? selectedToolColor : normalToolColor;
            lassoButton.image.color = active == MapToolId.Lasso ? selectedToolColor : normalToolColor;
        }
    }
}
