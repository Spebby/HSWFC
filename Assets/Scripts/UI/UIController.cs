using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WFC.Terrain;


namespace WFC.UI {
    public class UIController : MonoBehaviour {
        [Header("Map Editor")]
        [SerializeField] MapEditorBehaviour mapEditor;

        [Header("Generator")]
        [SerializeField] WFCTerrainGenerator generator;

        [Header("Generation UI")]
        [SerializeField] TMP_InputField seedInput;

        [SerializeField] TMP_InputField widthInput;
        [SerializeField] TMP_InputField heightInput;
        [SerializeField] Slider regionalBiasSlider;
        [SerializeField] TMP_Text regionalBiasValue;
        [SerializeField] TMP_InputField biomeScaleInput;
        [SerializeField] GameObject brushSizeObj;
        [SerializeField] TMP_Text brushSizeValue;
        Slider _brushSizeSlider;

        Coroutine _regRoutine;

        void Start() {
            // init slider
            regionalBiasSlider.SetValueWithoutNotify(generator.regionalBias);
            regionalBiasValue.text = generator.regionalBias.ToString("F2", CultureInfo.InvariantCulture);

            // init values
            seedInput.SetTextWithoutNotify(generator.seed.ToString());
            widthInput.SetTextWithoutNotify(generator.width.ToString());
            heightInput.SetTextWithoutNotify(generator.height.ToString());
            biomeScaleInput.SetTextWithoutNotify(generator.biomeScale.ToString(CultureInfo.InvariantCulture));

            // listeners
            seedInput.onEndEdit.AddListener(ChangeSeed);
            widthInput.onEndEdit.AddListener(ChangeWidth);
            heightInput.onEndEdit.AddListener(ChangeHeight);
            regionalBiasSlider.onValueChanged.AddListener(ChangeRegionalBias);
            biomeScaleInput.onEndEdit.AddListener(ChangeBiomeScale);

            _brushSizeSlider              = brushSizeObj.GetComponentInChildren<Slider>();
            _brushSizeSlider.wholeNumbers = true;
            _brushSizeSlider.minValue     = 1;
            _brushSizeSlider.maxValue     = 10;

            _brushSizeSlider.SetValueWithoutNotify(mapEditor.BrushSize);
            brushSizeValue.text = mapEditor.BrushSize.ToString();

            _brushSizeSlider.onValueChanged.AddListener(ChangeBrushSize);

            mapEditor.ActiveToolChanged += OnActiveToolChanged;
            OnActiveToolChanged(mapEditor.IsPaintToolActive ? MapToolId.Paint : MapToolId.Rectangle);
        }

        void ChangeSeed(string value) {
            if (int.TryParse(value, out int newSeed)) {
                if (generator.seed != newSeed) {
                    generator.seed = newSeed;
                    generator.Generate();
                }
            }

            seedInput.SetTextWithoutNotify(generator.seed.ToString());
        }

        public void RandomizeSeed() {
            int newSeed = Random.Range(0, int.MaxValue);
            ChangeSeed(newSeed.ToString());
        }

        public void SetFinalView() => generator.SetViewMode(WFCTerrainGenerator.ViewMode.Final);
        public void SetLogicView() => generator.SetViewMode(WFCTerrainGenerator.ViewMode.Logic);
        public void SetRegionsView() => generator.SetViewMode(WFCTerrainGenerator.ViewMode.Regions);

        void ChangeWidth(string value) {
            if (int.TryParse(value, out int newWidth)) {
                newWidth = Mathf.Clamp(newWidth, 1, 256);

                if (generator.width != newWidth) {
                    generator.width = newWidth;
                    generator.Generate();
                }
            }

            widthInput.SetTextWithoutNotify(generator.width.ToString());
        }

        void ChangeHeight(string value) {
            if (int.TryParse(value, out int newHeight)) {
                newHeight = Mathf.Clamp(newHeight, 1, 256);

                if (generator.height != newHeight) {
                    generator.height = newHeight;
                    generator.Generate();
                }
            }

            heightInput.SetTextWithoutNotify(generator.height.ToString());
        }

        void ChangeRegionalBias(float value) {
            generator.regionalBias = value;
            regionalBiasValue.text = value.ToString("F2", CultureInfo.InvariantCulture);

            generator.Generate();
        }

        void ChangeBiomeScale(string value) {
            if (float.TryParse(value, out float newScale)
             && !float.IsNaN(newScale)
             && !float.IsInfinity(newScale)) {
                newScale = Mathf.Max(1f, newScale);

                if (!Mathf.Approximately(generator.biomeScale, newScale)) {
                    generator.biomeScale = newScale;
                    generator.Generate();
                }
            }

            biomeScaleInput.SetTextWithoutNotify(
                generator.biomeScale.ToString(CultureInfo.InvariantCulture)
            );
        }

        void ChangeBrushSize(float value) {
            int size = Mathf.RoundToInt(value);

            mapEditor.BrushSize = size;
            brushSizeValue.text = size.ToString();
        }

        void OnActiveToolChanged(MapToolId id) {
            brushSizeObj.SetActive(id == MapToolId.Paint);
        }

        void OnDestroy() {
            seedInput.onEndEdit.RemoveListener(ChangeSeed);
            widthInput.onEndEdit.RemoveListener(ChangeWidth);
            heightInput.onEndEdit.RemoveListener(ChangeHeight);
            regionalBiasSlider.onValueChanged.RemoveListener(ChangeRegionalBias);
            biomeScaleInput.onEndEdit.RemoveListener(ChangeBiomeScale);

            if (_brushSizeSlider) {
                _brushSizeSlider.onValueChanged.RemoveListener(ChangeBrushSize);
            }

            if (mapEditor) {
                mapEditor.ActiveToolChanged -= OnActiveToolChanged;
            }
        }
    }
}