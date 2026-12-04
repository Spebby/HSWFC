using System.Collections.Generic;
using UnityEngine;
using WFC.Terrain;

public class LassoSelection : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private WFCTerrainGenerator generator;
    [SerializeField] private LineRenderer outline;

    [Header("Selection Highlights")]
    [SerializeField] private GameObject highlightPrefab;
    [SerializeField] private Transform highlightContainer;

    // Stores the points drawn by the user in grid space.
    private readonly List<Vector2> points = new();

    // Stores all cells enclosed by the lasso.
    private readonly HashSet<Vector2Int> selectedCells = new();
    private readonly List<GameObject> cellHighlights = new();

    public IReadOnlyCollection<Vector2Int> SelectedCells
        => selectedCells;

    public bool IsSelecting { get; private set; }

    public bool HasSelection => selectedCells.Count > 0;

    private void Start()
    {
        ClearSelection();
    }

    // Starts drawing a new lasso.
    public void BeginSelection(Vector2 point)
    {
        ClearSelection();

        IsSelecting = true;

        AddPoint(point);
    }

    // Adds a point to the lasso outline.
    public void AddPoint(Vector2 point)
    {
        if (!IsSelecting)
            return;

        // Avoid adding too many nearly identical points.
        if (points.Count > 0 &&
            Vector2.Distance(points[points.Count - 1], point) < 0.15f)
            return;

        points.Add(point);

        UpdateOutline();
    }

    // Closes the lasso and calculates the selected cells.
    public void EndSelection()
    {
        if (!IsSelecting)
            return;

        IsSelecting = false;

        if (points.Count < 3)
        {
            ClearSelection();
            return;
        }

        outline.loop = true;

        CalculateSelectedCells();
        ShowCellHighlights();

        Debug.Log($"Selected {selectedCells.Count} cells.");
    }

    public void ClearSelection()
    {
        IsSelecting = false;

        points.Clear();
        selectedCells.Clear();

        ClearCellHighlights();

        outline.loop = false;
        outline.positionCount = 0;
    }

    // Updates the visible lasso outline.
    private void UpdateOutline()
    {
        outline.positionCount = points.Count;

        for (int i = 0; i < points.Count; i++)
        {
            Vector3 localPosition = new Vector3(
                points[i].x * generator.cellSize,
                points[i].y * generator.cellSize,
                -0.1f
            );

            outline.SetPosition(
                i,
                generator.transform.TransformPoint(localPosition)
            );
        }
    }

    // Checks every map cell to see if it is inside the lasso.
    private void CalculateSelectedCells()
    {
        selectedCells.Clear();

        for (int y = 0; y < generator.height; y++)
        {
            for (int x = 0; x < generator.width; x++)
            {
                if (IsInsidePolygon(new Vector2(x, y)))
                {
                    selectedCells.Add(new Vector2Int(x, y));
                }
            }
        }
    }

    // Uses ray casting to determine whether a point is
    // inside the polygon drawn by the user.
    private bool IsInsidePolygon(Vector2 point)
    {
        bool inside = false;

        for (int i = 0, j = points.Count - 1;
             i < points.Count;
             j = i++)
        {
            Vector2 a = points[i];
            Vector2 b = points[j];

            if ((a.y > point.y) != (b.y > point.y) &&
                point.x < (b.x - a.x) *
                (point.y - a.y) / (b.y - a.y) + a.x)
            {
                inside = !inside;
            }
        }

        return inside;
    }

    // Creates a visual highlight for each selected cell.
    private void ShowCellHighlights()
    {
        ClearCellHighlights();

        foreach (Vector2Int cell in selectedCells)
        {
            GameObject highlight = Instantiate(
                highlightPrefab,
                highlightContainer
            );

            Vector3 localPosition = new Vector3(
                cell.x * generator.cellSize,
                cell.y * generator.cellSize,
                -0.05f
            );

            highlight.transform.position =
                generator.transform.TransformPoint(localPosition);

            highlight.transform.localScale = new Vector3(
                generator.cellSize,
                generator.cellSize,
                1f
            );

            cellHighlights.Add(highlight);
        }
    }

    // Removes all visual highlights from the previous selection.
    private void ClearCellHighlights()
    {
        foreach (GameObject highlight in cellHighlights)
        {
            Destroy(highlight);
        }

        cellHighlights.Clear();
    }
}