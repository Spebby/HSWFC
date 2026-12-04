using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;
using WFC.Terrain;

public class MapPainter : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private WFCTerrainGenerator generator;
    [SerializeField] private TilePaletteUI tilePalette;
    [SerializeField] private Camera mapCamera;

    [Header("Hover Highlight")]
    [SerializeField] private GameObject hoverHighlight;

    [Header("Lasso Selection")]
    [SerializeField] private LassoSelection lassoSelection;
    [SerializeField] private bool lassoMode = false;
    private Vector2Int? lastPaintedCell;
    private bool isPainting;

    [Header("Painting Preview")]
    [SerializeField] private PaintedTilePreview paintedTilePreview;

    [Header("Tool Buttons")]
    [SerializeField] private Button paintButton;
    [SerializeField] private Button lassoButton;

    [SerializeField] private Color normalToolColor =
        new Color32(48, 70, 61, 255);

    [SerializeField] private Color selectedToolColor =
        new Color32(100, 130, 100, 255);

    [Header("Painting Feedback")]
    [SerializeField] private TMP_Text pendingEditsLabel;
    [SerializeField] private Button applyChangesButton;

    private void Start()
    {
        hoverHighlight.SetActive(false);

        UpdateToolButtons();
        UpdatePaintingFeedback();
    }

    private void Update()
    {
        if (Mouse.current == null)
        {
            hoverHighlight.SetActive(false);
            return;
        }

        // esc to clear selection
        if (Keyboard.current != null &&
            Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            lassoSelection.ClearSelection();
        }

        bool overUI = EventSystem.current != null &&
                    EventSystem.current.IsPointerOverGameObject();

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            isPainting = !overUI && !lassoMode;
        }

        if (!Mouse.current.leftButton.isPressed)
        {
            isPainting = false;
            lastPaintedCell = null;
        }

        if (lassoMode)
        {
            hoverHighlight.SetActive(false);

            if (!overUI &&
                TryGetGridPosition(out Vector2 point))
            {
                if (Mouse.current.leftButton.wasPressedThisFrame)
                {
                    lassoSelection.BeginSelection(point);
                }
                else if (lassoSelection.IsSelecting &&
                        (Mouse.current.leftButton.isPressed ||
                        Mouse.current.leftButton.wasReleasedThisFrame))
                {
                    lassoSelection.AddPoint(point);
                }
            }

            if (Mouse.current.leftButton.wasReleasedThisFrame)
            {
                lassoSelection.EndSelection();
            }

            return;
        }

        if (overUI)
        {
            hoverHighlight.SetActive(false);
            return;
        }

        if (TryGetHoveredCell(out Vector2Int cell))
        {
            UpdateHighlight(cell);

            if (isPainting && Mouse.current.leftButton.isPressed &&
                lastPaintedCell != cell)
            {
                PaintCell(cell);
                lastPaintedCell = cell;
            }
        }
        else
        {
            hoverHighlight.SetActive(false);
            lastPaintedCell = null;
        }
    }

    private void UpdateHighlight(Vector2Int cell)
    {
        hoverHighlight.SetActive(true);

        Vector3 localPosition = new Vector3(
            cell.x * generator.cellSize,
            cell.y * generator.cellSize,
            0f
        );

        hoverHighlight.transform.position =
            generator.transform.TransformPoint(localPosition);

        hoverHighlight.transform.localScale = new Vector3(
            generator.cellSize,
            generator.cellSize,
            1f
        );
    }

    // convert mouse position to a grid cell
    private bool TryGetHoveredCell(out Vector2Int cell)
    {
        cell = Vector2Int.zero;

        Vector2 mousePosition = Mouse.current.position.ReadValue();

        if (!mapCamera.pixelRect.Contains(mousePosition))
            return false;

        Ray ray = mapCamera.ScreenPointToRay(mousePosition);

        Plane mapPlane = new Plane(
            generator.transform.forward,
            generator.transform.position
        );

        if (!mapPlane.Raycast(ray, out float distance))
            return false;

        Vector3 worldPosition = ray.GetPoint(distance);

        Vector3 localPosition =
            generator.transform.InverseTransformPoint(worldPosition);

        int x = Mathf.FloorToInt(
            localPosition.x / generator.cellSize + 0.5f
        );

        int y = Mathf.FloorToInt(
            localPosition.y / generator.cellSize + 0.5f
        );

        cell = new Vector2Int(x, y);

        return x >= 0 && x < generator.width &&
               y >= 0 && y < generator.height;
    }

    private void PaintCell(Vector2Int cell)
    {
        TerrainDef terrain = tilePalette.SelectedTerrain;

        if (!terrain)
            return;

        if (cell.x < 0 || cell.x >= generator.width ||
            cell.y < 0 || cell.y >= generator.height)
            return;

        generator.PaintTile(cell.x, cell.y, terrain);

        paintedTilePreview.ShowPreview(cell, terrain);

        UpdatePaintingFeedback();
    }

    private bool TryGetGridPosition(out Vector2 point)
    {
        point = Vector2.zero;

        Vector2 mousePosition = Mouse.current.position.ReadValue();

        if (!mapCamera.pixelRect.Contains(mousePosition))
            return false;

        Ray ray = mapCamera.ScreenPointToRay(mousePosition);

        Plane mapPlane = new Plane(
            generator.transform.forward,
            generator.transform.position
        );

        if (!mapPlane.Raycast(ray, out float distance))
            return false;

        Vector3 worldPosition = ray.GetPoint(distance);

        Vector3 localPosition =
            generator.transform.InverseTransformPoint(worldPosition);

        point = new Vector2(
            localPosition.x / generator.cellSize,
            localPosition.y / generator.cellSize
        );

        return point.x >= -0.5f &&
            point.x <= generator.width - 0.5f &&
            point.y >= -0.5f &&
            point.y <= generator.height - 0.5f;
    }

    public void SelectPaintTool()
    {
        lassoMode = false;
        isPainting = false;

        lassoSelection.ClearSelection();

        UpdateToolButtons();
    }

    public void SelectLassoTool()
    {
        lassoMode = true;
        isPainting = false;

        hoverHighlight.SetActive(false);

        UpdateToolButtons();
    }

    public void FillSelection()
    {
        if (!lassoSelection.HasSelection)
            return;

        TerrainDef terrain = tilePalette.SelectedTerrain;

        if (!terrain)
            return;

        foreach (Vector2Int cell in lassoSelection.SelectedCells)
        {
            PaintCell(cell);
        }

        Debug.Log(
            $"Filled {lassoSelection.SelectedCells.Count} cells " +
            $"with {terrain.name}"
        );

        lassoSelection.ClearSelection();
    }

    private void UpdateToolButtons()
    {
        paintButton.image.color = lassoMode
            ? normalToolColor
            : selectedToolColor;

        lassoButton.image.color = lassoMode
            ? selectedToolColor
            : normalToolColor;
    }

    private void UpdatePaintingFeedback()
    {
        int count = paintedTilePreview.PendingEditCount;

        pendingEditsLabel.text = count == 0
            ? "No pending edits"
            : count == 1
                ? "1 pending tile edit"
                : $"{count} pending tile edits";

        applyChangesButton.interactable =
            paintedTilePreview.HasPendingEdits;
    }

    public void Regenerate()
    {
        if (!paintedTilePreview.HasPendingEdits)
            return;

        generator.Generate();

        // only clear previews if generation succeeds
        if (generator.LastGenerationSucceeded)
        {
            paintedTilePreview.ClearPreviews();
            lassoSelection.ClearSelection();

            UpdatePaintingFeedback();
        }
        else
        {
            pendingEditsLabel.text =
                "Generation failed. Try editing your tiles.";
        }
    }
}