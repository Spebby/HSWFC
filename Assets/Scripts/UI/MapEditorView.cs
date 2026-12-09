using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WFC.Terrain;


namespace WFC.UI {
    /// <summary>Renders editor state: hover cell, polygon outline/highlights, pending previews, HUD. Holds no logic.</summary>
    public class MapEditorView : MonoBehaviour
    {
        [Header("References")]
        [SerializeField]
        WFCTerrainGenerator generator;

        [Header("Hover")]
        [SerializeField]
        GameObject hoverHighlight;

        [Header("Pending Edits")]
        [SerializeField]
        PaintedTilePreview paintedTilePreview;
        [SerializeField] TMP_Text pendingEditsLabel;
        [SerializeField] Button applyChangesButton;

        [Header("Polygon")]
        [SerializeField]
        LineRenderer outline;
        [SerializeField] GameObject highlightPrefab;
        [SerializeField] Transform highlightContainer;

        [Header("Tool Buttons")]
        [SerializeField]
        Button paintButton;
        [SerializeField] Button lassoButton;
        [SerializeField] Color normalToolColor = new Color32(48, 70, 61, 255);
        [SerializeField] Color selectedToolColor = new Color32(100, 130, 100, 255);

        readonly List<GameObject> highlightPool = new();

        MapEditorContext ctx;
        MapToolController tools;

        public void Bind(MapEditorContext context, MapToolController toolController)
        {
            Unbind();

            ctx   = context;
            tools = toolController;

            ctx.Polygon.PointsChanged    += OnPolygonPointsChanged;
            ctx.Polygon.SelectionChanged += OnPolygonSelectionChanged;
            ctx.Pending.EditSet        += OnEditSet;
            ctx.Pending.Cleared        += OnPendingCleared;
            tools.ActiveToolChanged    += OnToolChanged;

            SetHover(null);
            OnPolygonPointsChanged();
            OnPolygonSelectionChanged();
            RefreshPending();
            OnToolChanged(tools.Active != null ? tools.Active.Id : MapToolId.Paint);
        }

        void Unbind()
        {
            if (ctx == null) return;

            ctx.Polygon.PointsChanged    -= OnPolygonPointsChanged;
            ctx.Polygon.SelectionChanged -= OnPolygonSelectionChanged;
            ctx.Pending.EditSet        -= OnEditSet;
            ctx.Pending.Cleared        -= OnPendingCleared;
            tools.ActiveToolChanged    -= OnToolChanged;

            ctx   = null;
            tools = null;
        }

        void OnDestroy() => Unbind();

        // ---- Hover ----

        public void SetHover(Vector2Int? cell)
        {
            TerrainGrid grid = generator.Grid;

            if (!cell.HasValue || grid == null)
            {
                hoverHighlight.SetActive(false);
                return;
            }

            hoverHighlight.SetActive(true);
            PlaceCellObject(hoverHighlight.transform, grid, cell.Value, 0f);
        }

        // ---- Polygon ----

        void OnPolygonPointsChanged()
        {
            IReadOnlyList<Vector2> points = ctx.Polygon.Points;
            TerrainGrid            grid   = generator.Grid;

            outline.positionCount = points.Count;
            outline.loop          = !ctx.Polygon.IsSelecting && points.Count >= 3;

            if (grid == null) return;

            for (int i = 0; i < points.Count; i++)
            {
                outline.SetPosition(
                    i,
                    generator.transform.TransformPoint(grid.GridToLocal(points[i], -0.1f))
                );
            }
        }

        void OnPolygonSelectionChanged()
        {
            TerrainGrid grid = generator.Grid;
            int         used = 0;

            if (grid != null)
            {
                foreach (Vector2Int cell in ctx.Polygon.SelectedCells)
                {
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

        void PlaceCellObject(Transform t, TerrainGrid grid, Vector2Int cell, float depth)
        {
            t.position   = generator.transform.TransformPoint(grid.CellToLocal(cell, depth));
            t.localScale = new Vector3(grid.CellSize, grid.CellSize, 1f);
        }

        // ---- Pending edits ----

        void OnEditSet(Vector2Int cell, SemanticTile tile)
        {
            paintedTilePreview.ShowPreview(cell, tile);
            RefreshPending();
        }

        void OnPendingCleared()
        {
            paintedTilePreview.ClearPreviews();
            RefreshPending();
        }

        void RefreshPending()
        {
            int count = ctx.Pending.Count;

            pendingEditsLabel.text = count == 0
                ? "No pending edits"
                : count == 1
                    ? "1 pending tile edit"
                    : $"{count} pending tile edits";

            applyChangesButton.interactable = ctx.Pending.Any;
        }

        public void ShowMessage(string message) => pendingEditsLabel.text = message;

        // ---- Tools ----

        void OnToolChanged(MapToolId active)
        {
            paintButton.image.color = active == MapToolId.Paint ? selectedToolColor : normalToolColor;
            lassoButton.image.color = active == MapToolId.Lasso ? selectedToolColor : normalToolColor;
        }
    }
}