using UnityEngine;
using TMPro;
using WFC.Terrain;
using UnityEngine.UI;
using System.Collections;

public class UIController : MonoBehaviour
{
    [Header("Generator")]
    [SerializeField] private WFCTerrainGenerator generator;

    [Header("Generation UI")]
    [SerializeField] private TMP_InputField seedInput;
    [SerializeField] private TMP_InputField widthInput;
    [SerializeField] private TMP_InputField heightInput;
    [SerializeField] private Slider regionalBiasSlider;
    [SerializeField] private TMP_Text regionalBiasValue;
    [SerializeField] private TMP_InputField biomeScaleInput;

    private Coroutine regenerationCoroutine;

    private void Start()
    {
        // initialize slider
        regionalBiasSlider.SetValueWithoutNotify(generator.regionalBias);
        regionalBiasValue.text = generator.regionalBias.ToString("F2");

        // initialize values
        seedInput.SetTextWithoutNotify(generator.seed.ToString());
        widthInput.SetTextWithoutNotify(generator.width.ToString());
        heightInput.SetTextWithoutNotify(generator.height.ToString());
        biomeScaleInput.SetTextWithoutNotify(generator.biomeScale.ToString());

        // listeners
        seedInput.onEndEdit.AddListener(ChangeSeed);
        widthInput.onEndEdit.AddListener(ChangeWidth);
        heightInput.onEndEdit.AddListener(ChangeHeight);
        regionalBiasSlider.onValueChanged.AddListener(ChangeRegionalBias);
        biomeScaleInput.onEndEdit.AddListener(ChangeBiomeScale);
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

        seedInput.SetTextWithoutNotify(generator.seed.ToString());
    }

    public void RandomizeSeed()
    {
        int newSeed = UnityEngine.Random.Range(0, int.MaxValue);
        ChangeSeed(newSeed.ToString());
    }

    private void ChangeWidth(string value)
    {
        if (int.TryParse(value, out int newWidth))
        {
            newWidth = Mathf.Clamp(newWidth, 1, 256);

            if (generator.width != newWidth)
            {
                generator.width = newWidth;
                generator.Generate();
            }
        }

        widthInput.SetTextWithoutNotify(generator.width.ToString());
    }

    private void ChangeHeight(string value)
    {
        if (int.TryParse(value, out int newHeight))
        {
            newHeight = Mathf.Clamp(newHeight, 1, 256);

            if (generator.height != newHeight)
            {
                generator.height = newHeight;
                generator.Generate();
            }
        }

        heightInput.SetTextWithoutNotify(generator.height.ToString());
    }

    private void ChangeRegionalBias(float value)
    {
        generator.regionalBias = value;
        regionalBiasValue.text = value.ToString("F2");

        generator.Generate();
    }

    private void ChangeBiomeScale(string value)
    {
        if (float.TryParse(value, out float newScale)
            && !float.IsNaN(newScale)
            && !float.IsInfinity(newScale))
        {
            newScale = Mathf.Max(1f, newScale);

            if (!Mathf.Approximately(generator.biomeScale, newScale))
            {
                generator.biomeScale = newScale;
                generator.Generate();
            }
        }

        biomeScaleInput.SetTextWithoutNotify(
            generator.biomeScale.ToString()
        );
    }

    private void OnDestroy()
    {
        seedInput.onEndEdit.RemoveListener(ChangeSeed);
        widthInput.onEndEdit.RemoveListener(ChangeWidth);
        heightInput.onEndEdit.RemoveListener(ChangeHeight);
        regionalBiasSlider.onValueChanged.RemoveListener(ChangeRegionalBias);
        biomeScaleInput.onEndEdit.RemoveListener(ChangeBiomeScale);
    }
}