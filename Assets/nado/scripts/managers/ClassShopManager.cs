using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ClassShopManager : MonoBehaviour
{
    [System.Serializable]
    public struct ClassItem
    {
        public string classId;      // Например: "medic", "speedrunner", "rock", "engineer"
        public string displayName;  // Например: "Медик"
        public int price;           // Цена в монетах
        public Button buyButton;    // Кнопка покупки в UI
        public TextMeshProUGUI priceText; // Текст цены/статуса
    }

    [Header("Список товаров")]
    public ClassItem[] classItems;

    void Start()
    {
        RefreshShopUI();
    }

    void OnEnable()
    {
        RefreshShopUI();
    }

    public void RefreshShopUI()
    {
        if (GameManager.Instance == null) return;

        foreach (var item in classItems)
        {
            bool isUnlocked = GameManager.Instance.IsClassUnlocked(item.classId);

            if (isUnlocked)
            {
                if (item.priceText != null) item.priceText.text = "Purchased";
                if (item.buyButton != null) item.buyButton.interactable = false; // Блокируем кнопку
            }
            else
            {
                if (item.priceText != null) item.priceText.text = "Buy: " + FormatNumber(item.price) + " Coins";
                if (item.buyButton != null)
                {
                    item.buyButton.interactable = true;
                    // Очищаем старые события и вешаем покупку
                    item.buyButton.onClick.RemoveAllListeners();
                    string idToBuy = item.classId;
                    int cost = item.price;
                    item.buyButton.onClick.AddListener(() => BuyClass(idToBuy, cost));
                }
            }
        }
    }

    public void BuyClass(string classId, int price)
    {
        if (CoinManager.Instance != null)
        {
            // Пробуем списать монеты
            if (CoinManager.Instance.SpendCoins(price))
            {
                GameManager.Instance.UnlockClass(classId);
                Debug.Log($"Класс {classId} успешно куплен!");

                RefreshShopUI();
            }
            else
            {
                Debug.Log("Не хватает монет для покупки класса " + classId);
            }
        }
        else
        {
            Debug.LogError("CoinManager.Instance не найден!");
        }
    }

    // --- МЕТОД СОКРАЩЕНИЯ ЧИСЕЛ ---
    private string FormatNumber(int num)
    {
        if (num >= 1000000)
        {
            return (num / 1000000f).ToString("0.#") + "M";
        }
        if (num >= 1000)
        {
            return (num / 1000f).ToString("0.#") + "K";
        }
        return num.ToString();
    }
}