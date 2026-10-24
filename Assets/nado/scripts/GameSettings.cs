using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.IO;
using UnityEngine.SceneManagement;

public class GameSettings : MonoBehaviour
{
    public static GameSettings Instance { get; private set; }

    [Header("Post-Processing Profiles")]
    [SerializeField] private VolumeProfile defaultVolumeProfile;
    [SerializeField] private VolumeProfile performanceVolumeProfile;

    [Header("Health Vignette Settings (Эффект крови/урона)")]
    [SerializeField] private Color vignetteColor = Color.red;
    [Range(0f, 1f)] [SerializeField] private float vignetteIntensityAtMaxHP = 0f;
    [Range(0f, 1f)] [SerializeField] private float vignetteIntensityAtMinHP = 0.5f;

    private DepthOfField depthOfField;
    private LiftGammaGain liftGammaGain;
    private MotionBlur motionBlur;
    private Vignette vignette;
    private Volume activeVolume;

    private string savePath;

    [System.Serializable]
    public class SettingsSaveData
    {
        public float gamma = 1.25f;
        public bool isDofEnabled = false;
        public float motionBlurIntensity = 0.0f;
        public bool isAudioEnabled = true;
        public bool isPerformanceModeEnabled = false;
        public bool isVignetteEnabled = true;

        // Сохраняемый индекс разрешения
        public int resolutionIndex = 0;
    }

    public SettingsSaveData CurrentSettings { get; private set; } = new SettingsSaveData();

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        SceneManager.sceneLoaded += OnSceneLoaded;

        // На мобилках используем persistentDataPath, на ПК — текущую папку с биндом
        if (Application.isMobilePlatform)
            savePath = Path.Combine(Application.persistentDataPath, "settings.json");
        else
            savePath = Path.Combine(Directory.GetCurrentDirectory(), "settings.json");

        LoadSettings();
        SetupVolumeProfile();
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        DisableVignette();
        SetupVolumeProfile();
        ApplyAllSettings();
    }

    private void SetupVolumeProfile()
    {
        if (defaultVolumeProfile == null) return;

        activeVolume = FindFirstObjectByType<   Volume   >();

        if (activeVolume == null)
        {
            GameObject volObj = new GameObject("GameSettings_GlobalVolume");
            activeVolume = volObj.AddComponent<   Volume   >();
            activeVolume.isGlobal = true;
            DontDestroyOnLoad(volObj);
        }

        activeVolume.priority = float.MaxValue;
        DisableOtherVolumes();
        UpdateVolumeProfileAsset(CurrentSettings.isPerformanceModeEnabled);
    }

    private void DisableOtherVolumes()
    {
        Volume[] allVolumes = FindObjectsByType<   Volume   >(FindObjectsSortMode.None);
        foreach (Volume vol in allVolumes)
        {
            if (vol != activeVolume) vol.enabled = false;
        }
    }

    private void UpdateVolumeProfileAsset(bool isPerformance)
    {
        if (activeVolume == null) return;

        activeVolume.sharedProfile = (isPerformance && performanceVolumeProfile != null) 
            ? performanceVolumeProfile 
            : defaultVolumeProfile;

        VolumeProfile currentProfile = activeVolume.sharedProfile;
        currentProfile.TryGet(out depthOfField);
        currentProfile.TryGet(out liftGammaGain);
        currentProfile.TryGet(out motionBlur);
        currentProfile.TryGet(out vignette);

        if (depthOfField != null) depthOfField.active = false;
        if (liftGammaGain != null) liftGammaGain.active = true;
        if (motionBlur != null) motionBlur.active = false;

        DisableVignette();
    }

    public void ApplyAllSettings()
    {
        bool isPerf = CurrentSettings.isPerformanceModeEnabled;
        UpdateVolumeProfileAsset(isPerf);

        // Гамма
        if (liftGammaGain != null)
        {
            Vector4 gammaVal = liftGammaGain.gamma.value;
            gammaVal.w = CurrentSettings.gamma - 1f;
            liftGammaGain.gamma.value = gammaVal;
        }

        // DOF
        bool effectiveDof = !isPerf && CurrentSettings.isDofEnabled;
        if (depthOfField != null)
        {
            depthOfField.active = effectiveDof;
            depthOfField.mode.overrideState = effectiveDof;
            depthOfField.focusDistance.overrideState = effectiveDof;
            if (effectiveDof)
            {
                depthOfField.mode.value = DepthOfFieldMode.Bokeh;
                depthOfField.focusDistance.value = 0.75f;
            }
        }

        // Motion Blur
        float effectiveMb = isPerf ? 0f : CurrentSettings.motionBlurIntensity;
        bool mbOn = effectiveMb > 0f;
        if (motionBlur != null)
        {
            motionBlur.active = mbOn;
            motionBlur.intensity.overrideState = mbOn;
            motionBlur.intensity.value = mbOn ? effectiveMb : 0f;
        }

        // Audio
        AudioListener.volume = CurrentSettings.isAudioEnabled ? 1f : 0f;
    }

    // Методы изменения параметров
    public void SetGamma(float val) { CurrentSettings.gamma = val; ApplyAllSettings(); SaveSettings(); }
    public void SetDepthOfField(bool isOn) { CurrentSettings.isDofEnabled = isOn; ApplyAllSettings(); SaveSettings(); }
    public void SetMotionBlur(float val) { CurrentSettings.motionBlurIntensity = val; ApplyAllSettings(); SaveSettings(); }
    public void SetAudio(bool isOn) { CurrentSettings.isAudioEnabled = isOn; ApplyAllSettings(); SaveSettings(); }
    public void SetPerformanceMode(bool isOn) { CurrentSettings.isPerformanceModeEnabled = isOn; ApplyAllSettings(); SaveSettings(); }
    public void SetVignetteToggle(bool isOn) { CurrentSettings.isVignetteEnabled = isOn; if(!isOn) DisableVignette(); SaveSettings(); }
    
    public void SetResolutionIndex(int index) 
    { 
        CurrentSettings.resolutionIndex = index; 
        SaveSettings(); 
    }

    public void DisableVignette()
    {
        if (vignette != null)
        {
            vignette.active = false;
            vignette.intensity.overrideState = false;
        }
    }

    public void UpdatePlayerHealthVignette(float currentHealth, float maxHealth)
    {
        if (vignette == null || !CurrentSettings.isVignetteEnabled) { DisableVignette(); return; }

        float healthPercent = Mathf.Clamp01(currentHealth / maxHealth);
        float damagePercent = 1f - healthPercent;
        float targetIntensity = Mathf.Lerp(vignetteIntensityAtMaxHP, vignetteIntensityAtMinHP, damagePercent);

        if (targetIntensity <= 0.001f) { DisableVignette(); return; }

        vignette.active = true;
        vignette.intensity.overrideState = true;
        vignette.color.overrideState = true;
        vignette.intensity.value = targetIntensity;
        vignette.color.value = vignetteColor;
    }

    public void SaveSettings()
    {
        string json = JsonUtility.ToJson(CurrentSettings, true);
        File.WriteAllText(savePath, json);
    }

    public void LoadSettings()
    {
        if (File.Exists(savePath))
        {
            string json = File.ReadAllText(savePath);
            CurrentSettings = JsonUtility.FromJson<   SettingsSaveData   >(json);
        }
        else
        {
            CurrentSettings = new SettingsSaveData();
            SaveSettings();
        }
    }
}