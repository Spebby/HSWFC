using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using WFC.Terrain;

public class MapPainter : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private WFCTerrainGenerator generator;
    [SerializeField] private TilePaletteUI tilePalette;
    [SerializeField] private Camera mapCamera;

    [Header("Hover Highlight")]
    [SerializeField] private GameObject hoverHighlight;

    private void Start()
    {
        hoverHighlight.SetActive(false);
    }

    private void Update()
    {
        if (Mouse.current == null)
        {
            hoverHighlight.SetActive(false);
            return;
        }

        // prevent painting when clicking on ui
        if (EventSystem.current != null &&
            EventSystem.current.IsPointerOverGameObject())
        {
            hoverHighlight.SetActive(false);
            return;
        }

        if (TryGetHoveredCell(out Vector2Int cell))
        {
            UpdateHighlight(cell);

            if (Mouse.current.leftButton.wasPressedThisFrame)
            {
                PaintCell(cell);
            }
        }
        else
        {
            hoverHighlight.SetActive(false);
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

        generator.PaintTile(cell.x, cell.y, terrain);

        Debug.Log($"Painted {terrain.name} at {cell}");

        generator.Generate();
    }
}