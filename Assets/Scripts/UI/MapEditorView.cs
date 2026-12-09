using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WFC.Terrain;


namespace WFC.UI {
    /// <summary>Renders editor state: hover cell, polygon outline/highlights, pending previews, HUD. Holds no logic.</summary>
    public class MapEditorView : MonoBehaviour {
        [Header("References")]
        [SerializeField] WFCTerrainGenerator generator;

        [Header("Hover")]
        [SerializeField] GameObject hoverHighlight;

        [Header("Pending Edits")]
        [SerializeField] PaintedTilePreview paintedTilePreview;
        [SerializeField] TMP_Text pendingEditsLabel;
        [SerializeField] Button applyChangesButton;
        readonly List<GameObject> _brushHighlights = new();

        [Header("Polygon")]
        [SerializeField] LineRenderer outline;
        [SerializeField] GameObject highlightPrefab;
        [SerializeField] Transform highlightContainer;

        [Header("Tool Buttons")]
        [SerializeField] Button paintButton;
        [SerializeField] Button lassoButton;
        [SerializeField] Color normalToolColor = new Color32(48, 70, 61, 255);
        [SerializeField] Color selectedToolColor = new Color32(100, 130, 100, 255);

        readonly List<GameObject> _highlightPool = new();

        MapEditorContext _ctx;
        MapToolController _tools;

        public void Bind(MapEditorContext context, MapToolController toolController) {
            Unbind();

            _ctx   = context;
            _tools = toolController;

            _ctx.Polygon.PointsChanged    += OnPolygonPointsChanged;
            _ctx.Polygon.SelectionChanged += OnPolygonSelectionChanged;
            _ctx.Pending.EditSet          += OnEditSet;
            _ctx.Pending.Cleared          += OnPendingCleared;
            _tools.ActiveToolChanged      += OnToolChanged;

            SetHover(null);
            OnPolygonPointsChanged();
            OnPolygonSelectionChanged();
            RefreshPending();
            OnToolChanged(_tools.Active?.Id ?? MapToolId.Paint);
        }

        void Unbind() {
            if (_ctx == null) return;

            _ctx.Polygon.PointsChanged    -= OnPolygonPointsChanged;
            _ctx.Polygon.SelectionChanged -= OnPolygonSelectionChanged;
            _ctx.Pending.EditSet          -= OnEditSet;
            _ctx.Pending.Cleared          -= OnPendingCleared;
            _tools.ActiveToolChanged      -= OnToolChanged;

            _ctx   = null;
            _tools = null;
        }

        void OnDestroy() => Unbind();

        // ---- Hover ----
        public void SetHover(Vector2Int? cell, int brushSize = 1) {
            TerrainGrid grid = generator.Grid;

            if (!cell.HasValue || grid == null) {
                HideBrushPreview();
                return;
            }

            if (_brushHighlights.Count == 0) {
                _brushHighlights.Add(hoverHighlight);
            }

            int used   = 0;
            int extent = BrushFootprint.Extent(brushSize);

            for (int y = -extent; y <= extent; y++) {
                for (int x = -extent; x <= extent; x++) {
                    if (!BrushFootprint.Contains(x, y, brushSize)) continue;

                    Vector2Int target = cell.Value + new Vector2Int(x, y);

                    if (target.x < 0 || target.x >= grid.Width ||
                        target.y < 0 || target.y >= grid.Height)
                        continue;

                    if (used == _brushHighlights.Count) {
                        GameObject highlight = Instantiate(
                            hoverHighlight,
                            hoverHighlight.transform.parent
                        );

                        _brushHighlights.Add(highlight);
                    }

                    GameObject preview = _brushHighlights[used++];
                    preview.SetActive(true);

                    PlaceCellObject(preview.transform, grid, target, 0f);
                }
            }

            for (int i = used; i < _brushHighlights.Count; i++)
                _brushHighlights[i].SetActive(false);
        }

        void HideBrushPreview() {
            foreach (GameObject highlight in _brushHighlights)
                highlight.SetActive(false);
        }

        // ---- Polygon ----
        void OnPolygonPointsChanged() {
            IReadOnlyList<Vector2> points = _ctx.Polygon.Points;
            TerrainGrid            grid   = generator.Grid;

            outline.positionCount = points.Count;
            outline.loop          = !_ctx.Polygon.IsSelecting && points.Count >= 3;

            if (grid == null) return;

            for (int i = 0; i < points.Count; i++) {
                outline.SetPosition(
                    i,
                    generator.transform.TransformPoint(grid.GridToLocal(points[i], -0.1f))
                );
            }
        }

        void OnPolygonSelectionChanged() {
            TerrainGrid grid = generator.Grid;
            int         used = 0;

            if (grid != null) {
                foreach (Vector2Int cell in _ctx.Polygon.SelectedCells) {
                    if (used == _highlightPool.Count)
                        _highlightPool.Add(Instantiate(highlightPrefab, highlightContainer));

                    GameObject highlight = _highlightPool[used++];
                    highlight.SetActive(true);
                    PlaceCellObject(highlight.transform, grid, cell, -0.05f);
                }
            }

            for (int i = used; i < _highlightPool.Count; i++)
                _highlightPool[i].SetActive(false);
        }

        void PlaceCellObject(Transform t, TerrainGrid grid, Vector2Int cell, float depth) {
            t.position   = generator.transform.TransformPoint(grid.CellToLocal(cell, depth));
            t.localScale = new Vector3(grid.CellSize, grid.CellSize, 1f);
        }

        // ---- Pending edits ----
        void OnEditSet(Vector2Int cell, SemanticTile tile) {
            paintedTilePreview.ShowPreview(cell, tile);
            RefreshPending();
        }

        void OnPendingCleared() {
            paintedTilePreview.ClearPreviews();
            RefreshPending();
        }

        void RefreshPending() {
            int count = _ctx.Pending.Count;

            pendingEditsLabel.text = count switch {
                0 => "No pending edits",
                1 => "1 pending tile edit",
                _ => $"{count} pending tile edits"
            };

            applyChangesButton.interactable = _ctx.Pending.Any;
        }

        public void ShowMessage(string message) => pendingEditsLabel.text = message;

        // ---- Tools ----
        void OnToolChanged(MapToolId active) {
            paintButton.image.color = active == MapToolId.Paint ? selectedToolColor : normalToolColor;
            lassoButton.image.color = active == MapToolId.Lasso ? selectedToolColor : normalToolColor;
        }
    }
}