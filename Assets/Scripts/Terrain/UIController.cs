using UnityEngine;
using TMPro;
using WFC.Terrain;

public class WFCGeneratorUI : MonoBehaviour
{
    [Header("Generator")]
    [SerializeField] private WFCTerrainGenerator generator;

    [Header("Generation UI")]
    [SerializeField] private TMP_InputField seedInput;

    private void Start()
    {
        // Display generator seed
        seedInput.SetTextWithoutNotify(
            generator.seed.ToString()
        );

        seedInput.onEndEdit.AddListener(ChangeSeed);
    }

    private void ChangeSeed(string value)
    {
        if (int.TryParse(value, out int newSeed))
        {
            if (generator.seed != newSeed)
            {
                generator.seed = newSeed;
                generator.Generate();
            }
        }

        // Keep input and actual seed consistent
        seedInput.SetTextWithoutNotify(
            generator.seed.ToString()
        );
    }

    private void OnDestroy()
    {
        seedInput.onEndEdit.RemoveListener(ChangeSeed);
    }
}