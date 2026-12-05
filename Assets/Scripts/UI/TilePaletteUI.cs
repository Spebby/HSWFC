using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WFC.Terrain;


namespace WFC.UI {
    public class TilePaletteUI : MonoBehaviour {
        [Header("Generator")]
        [SerializeField]
        WFCTerrainGenerator generator;

        [Header("Palette UI")]
        [SerializeField]
        Transform paletteContainer;

        [SerializeField] Button tileButtonPrefab;
        [SerializeField] TMP_Text selectedTileLabel;

        [Header("Selection Colors")] [SerializeField]
        Color normalColor = new Color32(48, 70, 61, 255);

        [SerializeField] Color selectedColor = new Color32(100, 130, 100, 255);

        public SemanticTile SelectedTile { get; private set; }

        Button selectedButton;

        void Start() {
            BuildPalette();
        }

        void BuildPalette() {
            if (!generator || !generator.terrainGraph)
                return;

            var entries = new List<(SemanticTile tile, Button button)>();

            // one button per semantic node: leaves and meta-tiles
            foreach (SemanticTile tile in SemanticTile.FromGraph(generator.terrainGraph)) {
                Button button = Instantiate(tileButtonPrefab, paletteContainer);

                button.name        = tile.Name + "_Button";
                button.image.color = normalColor;

                Image preview = button.transform
                                      .Find("TilePreview").GetComponent<Image>();

                TMP_Text label = button.transform
                                       .Find("TileName").GetComponent<TMP_Text>();

                // the root is the "unconstrained" brush: painting it clears a cell
                label.text      = tile.IsRoot ? tile.Name + " (clear)" : tile.Name;
                label.fontStyle = tile.IsLeaf ? FontStyles.Normal : FontStyles.Italic;

                // sprite if the terrain has one, otherwise the node's colour
                if (tile.Sprite != null) {
                    preview.sprite = tile.Sprite;
                    preview.color  = Color.white;
                } else {
                    preview.sprite = null;
                    preview.color  = tile.Color;
                }

                preview.preserveAspect = true;

                SemanticTile captured = tile;
                button.onClick.AddListener(() => SelectTile(captured, button));

                entries.Add((tile, button));
            }

            if (entries.Count == 0) return;

            // default to the first leaf; the root would be an eraser
            var initial                       = entries.Find(e => e.tile.IsLeaf);
            if (initial.tile == null) initial = entries[0];

            SelectTile(initial.tile, initial.button);
        }

        void SelectTile(SemanticTile tile, Button button) {
            if (selectedButton != null) {
                selectedButton.image.color = normalColor;
            }

            SelectedTile   = tile;
            selectedButton = button;

            selectedButton.image.color = selectedColor;

            selectedTileLabel.text = $"Selected: {tile.Name} {(tile.IsLeaf ? "" : " (meta-tile)")}";
        }
    }
}