using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SettingsPanelBridge : MonoBehaviour
{
    [Header("UI элементы на сцене настроек")]
    [SerializeField] private Slider gammaSlider;
    [SerializeField] private TextMeshProUGUI gammaText;
    
    [SerializeField] private Toggle dofToggle;
    
    [SerializeField] private Slider motionBlurSlider;
    [SerializeField] private TextMeshProUGUI motionBlurText;
    [SerializeField] private GameObject motionBlurGroup;
    
    [SerializeField] private Toggle audioToggle;
    [SerializeField] private Toggle performanceToggle;
    [SerializeField] private Toggle vignetteToggle;

    void Start()
    {
        if (GameSettings.Instance == null) return;

        var data = GameSettings.Instance.CurrentSettings;

        // Инициализируем слайдеры значениями из сохраненных данных
        if (gammaSlider != null)
        {
            gammaSlider.value = data.gamma;
            UpdateGammaText(data.gamma);
            gammaSlider.onValueChanged.AddListener(val => {
                GameSettings.Instance.SetGamma(val);
                UpdateGammaText(val);
            });
        }

        if (dofToggle != null)
        {
            dofToggle.isOn = data.isDofEnabled;
            dofToggle.onValueChanged.AddListener(GameSettings.Instance.SetDepthOfField);
        }

        if (motionBlurSlider != null)
        {
            motionBlurSlider.value = data.motionBlurIntensity;
            UpdateMotionBlurText(data.motionBlurIntensity);
            motionBlurSlider.onValueChanged.AddListener(val => {
                GameSettings.Instance.SetMotionBlur(val);
                UpdateMotionBlurText(val);
            });
        }

        if (audioToggle != null)
        {
            audioToggle.isOn = data.isAudioEnabled;
            audioToggle.onValueChanged.AddListener(GameSettings.Instance.SetAudio);
        }

        if (performanceToggle != null)
        {
            performanceToggle.isOn = data.isPerformanceModeEnabled;
            performanceToggle.onValueChanged.AddListener(val => {
                GameSettings.Instance.SetPerformanceMode(val);
                UpdateUIPerformanceState(val);
            });
            UpdateUIPerformanceState(data.isPerformanceModeEnabled);
        }

        if (vignetteToggle != null)
        {
            vignetteToggle.isOn = data.isVignetteEnabled;
            vignetteToggle.onValueChanged.AddListener(GameSettings.Instance.SetVignetteToggle);
        }
    }

    private void UpdateGammaText(float val)
    {
        if (gammaText != null) gammaText.text = val.ToString("F2");
    }

    private void UpdateMotionBlurText(float val)
    {
        if (motionBlurText != null) motionBlurText.text = val.ToString("F2");
    }

    private void UpdateUIPerformanceState(bool isPerf)
    {
        if (dofToggle != null) dofToggle.interactable = !isPerf;
        if (motionBlurSlider != null) motionBlurSlider.interactable = !isPerf;
        if (motionBlurGroup != null) motionBlurGroup.SetActive(!isPerf);
    }
}