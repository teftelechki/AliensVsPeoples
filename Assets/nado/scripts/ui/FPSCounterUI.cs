using UnityEngine;
using TMPro;

public class FPSCounterUI : MonoBehaviour
{
    [Header("Настройки")]
    [SerializeField] private TextMeshProUGUI fpsText;
    [SerializeField] private TextMeshProUGUI VersionText; // Перетащите сюда ваш UI Текст
    [SerializeField] private float updateInterval = 0.5f; // Интервал обновления (в секундах)

    private float accum = 0;
    private int frames = 0;
    private float timeleft;

    private void Start()
    {
        timeleft = updateInterval;

        // По умолчанию скрываем текст при старте
        if (fpsText != null)
        {
            fpsText.gameObject.SetActive(false);
        }

        if (VersionText != null)
        {
            VersionText.gameObject.SetActive(false);
        }
    }

    private void Update()
    {
        // Переключение видимости по F9
        if (Input.GetKeyDown(KeyCode.F9))
        {
            if (fpsText != null)
            {
                fpsText.gameObject.SetActive(!fpsText.gameObject.activeSelf);
            }

            if (VersionText != null)
            {
                VersionText.gameObject.SetActive(!VersionText.gameObject.activeSelf);
            }
        }

        // Расчет и обновление FPS только если элемент активен
        if (fpsText != null && fpsText.gameObject.activeSelf)
        {
            timeleft -= Time.unscaledDeltaTime;
            accum += 1.0f / Time.unscaledDeltaTime;
            frames++;

            if (timeleft <= 0.0f)
            {
                float fps = accum / frames;
                fpsText.text = $"FPS: {fps:F0}";

                timeleft = updateInterval;
                accum = 0.0f;
                frames = 0;
            }
        }
    }
}