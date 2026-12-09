using System.Collections.Generic;
using UnityEngine;
using WFC.Terrain;


namespace WFC.UI {
    public class PaintedTilePreview : MonoBehaviour {
        [Header("References")] [SerializeField]
        WFCTerrainGenerator generator;

        [SerializeField] Transform previewContainer;

        readonly Dictionary<Vector2Int, SpriteRenderer> _previews = new();

        // 1x1 world-unit white sprite, tinted for tiles without a sprite
        static Sprite s_swatch;

        static Sprite Swatch {
            get {
                if (s_swatch) return s_swatch;
                Texture2D tex = Texture2D.whiteTexture;

                s_swatch = Sprite.Create(
                    tex,
                    new Rect(0, 0, tex.width, tex.height),
                    new Vector2(0.5f, 0.5f),
                    tex.width
                );

                return s_swatch;
            }
        }

        public int PendingEditCount => _previews.Count;
        public bool HasPendingEdits => _previews.Count > 0;

        public void ShowPreview(Vector2Int cell, SemanticTile tile) {
            TerrainGrid grid = generator.Grid;

            if (tile == null || grid == null)
                return;

            // reuse the preview if the cell was already painted
            if (!_previews.TryGetValue(cell, out SpriteRenderer r)) {
                GameObject preview = new(
                    $"Preview_{cell.x}_{cell.y}"
                );

                preview.transform.SetParent(previewContainer);

                r              = preview.AddComponent<SpriteRenderer>();
                r.sortingOrder = 99;

                _previews.Add(cell, r);
            }

            // terrain sprite if there is one, otherwise a flat colour swatch
            bool hasSprite = tile.Sprite != null;

            r.sprite = hasSprite ? tile.Sprite : Swatch;
            r.color  = hasSprite ? Color.white : tile.Color;

            Transform rTrans = r.transform;
            rTrans.position =
                generator.transform.TransformPoint(grid.CellToLocal(cell, -0.02f));

            // scale the sprite to fit one cell
            Vector2 spriteSize = r.sprite.bounds.size;

            rTrans.localScale = new Vector3(
                grid.CellSize / spriteSize.x,
                grid.CellSize / spriteSize.y,
                1f
            );
        }

        public void RemovePreview(Vector2Int cell) {
            if (!_previews.TryGetValue(cell, out SpriteRenderer r)) return;
            Destroy(r.gameObject);
            _previews.Remove(cell);
        }

        public void ClearPreviews() {
            foreach (SpriteRenderer r in _previews.Values) {
                Destroy(r.gameObject);
            }

            _previews.Clear();
        }
    }
}