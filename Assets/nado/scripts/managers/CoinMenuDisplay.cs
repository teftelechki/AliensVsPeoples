using UnityEngine;
using System.Collections;
using TMPro;

[RequireComponent(typeof(TextMeshProUGUI))]
public class CoinMenuDisplay : MonoBehaviour
{
    private TextMeshProUGUI coinsText;

    void Awake()
    {
        coinsText = GetComponent<TextMeshProUGUI>();
    }

    void OnEnable()
    {
        StartCoroutine(WaitAndSubscribeRoutine());
    }

    void OnDisable()
    {
        if (CoinManager.Instance != null)
        {
            CoinManager.Instance.OnCoinsChanged -= UpdateCoinsDisplay;
        }
    }

    private IEnumerator WaitAndSubscribeRoutine()
    {
        // Ждем инициализации CoinManager
        while (CoinManager.Instance == null)
        {
            yield return null;
        }

        // Подписываемся на событие изменений монет
        CoinManager.Instance.OnCoinsChanged -= UpdateCoinsDisplay;
        CoinManager.Instance.OnCoinsChanged += UpdateCoinsDisplay;

        // Показываем текущее количество монет при включении UI
        UpdateCoinsDisplay(CoinManager.Instance.currentCoins);
    }

    private void UpdateCoinsDisplay(int amount)
    {
        if (coinsText != null)
        {
            coinsText.text = "Coins: " + amount;
        }
    }
}