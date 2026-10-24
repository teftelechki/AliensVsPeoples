 using UnityEngine;

using UnityEngine.UI;

using TMPro;


public class SkinShop : MonoBehaviour

{

    [Header("Настройки конкретного скина")]

    public string skinId = "skin_gold";

    public int skinPrice = 100;          // Цена покупки

    public int sellPrice = 50;           // Цена продажи (НОВОЕ)


    [Header("UI Кнопки и текст")]

    public Button buyButton;

    public Button selectButton;

    public Button sellButton;            // Кнопка продажи (НОВОЕ)

   

    public TextMeshProUGUI statusText;  

    public TextMeshProUGUI quantityText; // Текст "В наличии: X шт." (НОВОЕ)


    void Update()

    {

        UpdateUI();

    }


    void UpdateUI()

    {

        if (GameManager.Instance == null) return;


        // Считаем сколько таких скинов у нас есть

        int count = GameManager.Instance.GetSkinCount(skinId);

        bool isUnlocked = count > 0;

        bool isSelected = GameManager.Instance.selectedSkin == skinId;


        // Купить можно только если скина нет вообще (count == 0)

        if (buyButton != null) buyButton.gameObject.SetActive(!isUnlocked);

       

        // Выбрать можно, если есть хотя бы 1

        if (selectButton != null) selectButton.gameObject.SetActive(isUnlocked);


        // Продать можно только если скин не дефолтный и он есть в наличии

        if (sellButton != null)

        {

            if (skinId == "default")

                sellButton.gameObject.SetActive(false); // Дефолтный продавать нельзя, иначе останемся голыми

            else

                sellButton.gameObject.SetActive(isUnlocked);

        }


        // Обновляем текст количества

        if (quantityText != null)

        {

            if (isUnlocked) quantityText.text = "" + count;

            else quantityText.text = ""; // Если нет, текст прячем

        }


        if (isSelected)

        {

            if (statusText != null) statusText.text = "Selected";

            if (selectButton != null) selectButton.interactable = false;

        }

        else if (isUnlocked)

        {

            if (statusText != null) statusText.text = "Select";

            if (selectButton != null) selectButton.interactable = true;

        }

        else

        {

            if (statusText != null) statusText.text = "Buy: " + skinPrice;

        }

    }


    public void BuySkin()

    {

        if (CoinManager.Instance == null || GameManager.Instance == null) return;


        if (GameManager.Instance.GetSkinCount(skinId) > 0) return; // Защита от двойной покупки


        if (CoinManager.Instance.SpendCoins(skinPrice))

        {

            GameManager.Instance.unlockedSkins.Add(skinId);

            GameManager.Instance.selectedSkin = skinId;

            GameManager.Instance.SaveSkins();

        }

    }


    public void SelectSkin()

    {

        if (GameManager.Instance == null) return;


        if (GameManager.Instance.GetSkinCount(skinId) > 0)

        {

            GameManager.Instance.selectedSkin = skinId;

            GameManager.Instance.SaveSkins();

        }

    }


    // НОВЫЙ МЕТОД: Вешать на кнопку "Продать"

    public void SellSkin()

    {

        if (skinId == "default") return; // Защита на всякий случай

       

        int count = GameManager.Instance.GetSkinCount(skinId);

       

        if (count > 0)

        {

            // Забираем 1 скин и выдаем монеты

            GameManager.Instance.RemoveSkin(skinId);

            CoinManager.Instance.AddCoins(sellPrice);

           

            // Если мы продали ПОСЛЕДНИЙ скин, и он был выбран, то сбрасываем оружие на дефолтное

            if (GameManager.Instance.GetSkinCount(skinId) == 0 && GameManager.Instance.selectedSkin == skinId)

            {

                GameManager.Instance.selectedSkin = "default";

                GameManager.Instance.SaveSkins();

            }

           

            Debug.Log($"Продан 1 скин {skinId}. Осталось: {GameManager.Instance.GetSkinCount(skinId)}");

        }

    }

} 