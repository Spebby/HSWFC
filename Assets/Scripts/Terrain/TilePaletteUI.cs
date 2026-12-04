using UnityEngine;
using UnityEngine.UI;
using TMPro;
using WFC.Terrain;

public class TilePaletteUI : MonoBehaviour
{
    [Header("Generator")]
    [SerializeField] private WFCTerrainGenerator generator;

    [Header("Palette UI")]
    [SerializeField] private Transform paletteContainer;
    [SerializeField] private Button tileButtonPrefab;
    [SerializeField] private TMP_Text selectedTileLabel;

    [Header("Selection Colors")]
    [SerializeField] private Color normalColor =
        new Color32(48, 70, 61, 255);

    [SerializeField] private Color selectedColor =
        new Color32(100, 130, 100, 255);

    public TerrainDef SelectedTerrain { get; private set; }

    private Button selectedButton;

    private void Start()
    {
        BuildPalette();
    }

    private void BuildPalette()
    {
        if (!generator || !generator.terrainSet)
            return;

        // build palette from available terrains
        foreach (TerrainDef terrain in generator.terrainSet.terrains)
        {
            if (!terrain)
                continue;

            Button button = Instantiate(
                tileButtonPrefab, paletteContainer
            );

            button.name = terrain.name + "_Button";
            button.image.color = normalColor;

            Image preview = button.transform
                .Find("TilePreview").GetComponent<Image>();

            TMP_Text label = button.transform
                .Find("TileName").GetComponent<TMP_Text>();

            label.text = terrain.name.Replace("Terrain_", "");

            // use terrain sprite or fallback color
            if (terrain.baseVariants != null &&
                terrain.baseVariants.Length > 0 &&
                terrain.baseVariants[0] != null)
            {
                preview.sprite = terrain.baseVariants[0];
                preview.color = Color.white;
            }
            else
            {
                preview.sprite = null;
                preview.color = terrain.debugColor;
            }

            preview.preserveAspect = true;

            button.onClick.AddListener(
                () => SelectTerrain(terrain, button)
            );

            if (!SelectedTerrain)
            {
                SelectTerrain(terrain, button);
            }
        }
    }

    private void SelectTerrain(TerrainDef terrain, Button button)
    {
        if (selectedButton != null)
        {
            selectedButton.image.color = normalColor;
        }

        SelectedTerrain = terrain;
        selectedButton = button;

        selectedButton.image.color = selectedColor;

        selectedTileLabel.text = "Selected: " +
            terrain.name.Replace("Terrain_", "");
    }
}