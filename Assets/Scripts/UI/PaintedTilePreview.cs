using System.Collections.Generic;
using UnityEngine;
using WFC.Terrain;


namespace WFC.UI {
    public class PaintedTilePreview : MonoBehaviour {
        [Header("References")] [SerializeField]
        WFCTerrainGenerator generator;

        [SerializeField] Transform previewContainer;

        readonly Dictionary<Vector2Int, SpriteRenderer> previews = new();

        // 1x1 world-unit white sprite, tinted for tiles without a sprite
        static Sprite swatch;

        static Sprite Swatch {
            get {
                if (!swatch) {
                    Texture2D tex = Texture2D.whiteTexture;

                    swatch = Sprite.Create(
                        tex,
                        new Rect(0, 0, tex.width, tex.height),
                        new Vector2(0.5f, 0.5f),
                        tex.width
                    );
                }

                return swatch;
            }
        }

        public int PendingEditCount => previews.Count;
        public bool HasPendingEdits => previews.Count > 0;

        public void ShowPreview(Vector2Int cell, SemanticTile tile) {
            TerrainGrid grid = generator.Grid;

            if (tile == null || grid == null)
                return;

            // reuse the preview if the cell was already painted
            if (!previews.TryGetValue(cell, out SpriteRenderer renderer)) {
                GameObject preview = new GameObject(
                    $"Preview_{cell.x}_{cell.y}"
                );

                preview.transform.SetParent(previewContainer);

                renderer              = preview.AddComponent<SpriteRenderer>();
                renderer.sortingOrder = 99;

                previews.Add(cell, renderer);
            }

            // terrain sprite if there is one, otherwise a flat colour swatch
            bool hasSprite = tile.Sprite != null;

            renderer.sprite = hasSprite ? tile.Sprite : Swatch;
            renderer.color  = hasSprite ? Color.white : tile.Color;

            renderer.transform.position =
                generator.transform.TransformPoint(grid.CellToLocal(cell, -0.02f));

            // scale the sprite to fit one cell
            Vector2 spriteSize = renderer.sprite.bounds.size;

            renderer.transform.localScale = new Vector3(
                grid.CellSize / spriteSize.x,
                grid.CellSize / spriteSize.y,
                1f
            );
        }

        public void RemovePreview(Vector2Int cell) {
            if (previews.TryGetValue(cell, out SpriteRenderer renderer)) {
                Destroy(renderer.gameObject);
                previews.Remove(cell);
            }
        }

        public void ClearPreviews() {
            foreach (SpriteRenderer renderer in previews.Values) {
                Destroy(renderer.gameObject);
            }

            previews.Clear();
        }
    }
}