using UnityEngine;
using TMPro;
using System.Collections.Generic;

public class ResolutionManager : MonoBehaviour
{
    public TMP_Dropdown resolutionDropdown;

    // Массив доступных разрешений
    private readonly (int width, int height)[] resolutions = new (int, int)[]
    {
        (1920, 1080), // 0
        (1280, 720),  // 1
        (1024, 768),  // 2
        (800, 600),   // 3
        (400, 300),   // 4
        (1080, 1080), // 5
        (720, 1280),  // 6
        (1080, 1920), // 7
        (1366, 768),  // 8
        (850, 400),   // 9
        (400, 225),   // 10
        (85, 40)      // 11
    };

    void Start()
    {
        // 1. Сбрасываем VSync и снятие лимита FPS
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 1000;

        // 2. Очищаем UI и набиваем варианты
        resolutionDropdown.ClearOptions();

        var options = new List<   string   >
        {
            "1920x1080",
            "1280x720",
            "1024x768",
            "800x600",
            "400x300",
            "1080x1080",
            "720x1280",
            "1080x1920",
            "1366x768",
            "850x400",
            "400x225",
            "85x40"
        };

        resolutionDropdown.AddOptions(options);

        // 3. Берем сохраненный индекс из GameSettings
        int savedIndex = 0;
        if (GameSettings.Instance != null)
        {
            savedIndex = GameSettings.Instance.CurrentSettings.resolutionIndex;
        }

        if (savedIndex < 0 || savedIndex >= resolutions.Length)
        {
            savedIndex = 0;
        }

        resolutionDropdown.value = savedIndex;
        resolutionDropdown.RefreshShownValue();

        ApplyResolution(savedIndex);

        resolutionDropdown.onValueChanged.AddListener(SetResolution);
    }

    public void SetResolution(int index)
    {
        ApplyResolution(index);

        if (GameSettings.Instance != null)
        {
            GameSettings.Instance.SetResolutionIndex(index);
        }
    }

    private void ApplyResolution(int index)
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 1000;

        if (index >= 0 && index < resolutions.Length)
        {
            var res = resolutions[index];
            Screen.SetResolution(res.width, res.height, FullScreenMode.ExclusiveFullScreen);
        }
    }
}