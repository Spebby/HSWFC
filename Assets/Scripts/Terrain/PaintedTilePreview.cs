using System.Collections.Generic;
using UnityEngine;
using WFC.Terrain;

public class PaintedTilePreview : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private WFCTerrainGenerator generator;
    [SerializeField] private Transform previewContainer;

    private readonly Dictionary<Vector2Int, SpriteRenderer> previews = new();

    public int PendingEditCount => previews.Count;
    public bool HasPendingEdits => previews.Count > 0;

    public void ShowPreview(Vector2Int cell, TerrainDef terrain)
    {
        if (!terrain)
            return;

        // reuse the preview if the cell was already painted
        if (!previews.TryGetValue(cell, out SpriteRenderer renderer))
        {
            GameObject preview = new GameObject(
                $"Preview_{cell.x}_{cell.y}"
            );

            preview.transform.SetParent(previewContainer);

            renderer = preview.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = 99;

            previews.Add(cell, renderer);
        }

        renderer.sprite = null;

        if (terrain.baseVariants != null)
        {
            foreach (Sprite sprite in terrain.baseVariants)
            {
                if (sprite != null)
                {
                    renderer.sprite = sprite;
                    break;
                }
            }
        }

        renderer.color = Color.white;

        Vector3 localPosition = new Vector3(
            cell.x * generator.cellSize,
            cell.y * generator.cellSize,
            -0.02f
        );

        renderer.transform.position =
            generator.transform.TransformPoint(localPosition);

        // scale the sprite to fit one cell
        if (renderer.sprite != null)
        {
            Vector2 spriteSize = renderer.sprite.bounds.size;

            renderer.transform.localScale = new Vector3(
                generator.cellSize / spriteSize.x,
                generator.cellSize / spriteSize.y,
                1f
            );
        }
    }

    public void RemovePreview(Vector2Int cell)
    {
        if (previews.TryGetValue(cell, out SpriteRenderer renderer))
        {
            Destroy(renderer.gameObject);
            previews.Remove(cell);
        }
    }

    public void ClearPreviews()
    {
        foreach (SpriteRenderer renderer in previews.Values)
        {
            Destroy(renderer.gameObject);
        }

        previews.Clear();
    }
}