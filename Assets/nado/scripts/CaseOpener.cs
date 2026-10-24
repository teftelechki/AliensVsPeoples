using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CaseOpener : MonoBehaviour
{
    [System.Serializable]
    public class CaseItem
    {
        public string skinId = "skin_gold";     // Skin ID
        public string skinName = "Golden AK";   // Display Name
        public Sprite skinIcon;                 // Icon
        [Range(0.01f, 100f)]
        public float dropChance = 10f;          // Drop chance in %
        
        [Header("Duplicate Sell Price")]
        public int sellPrice = 50;              // Reward for selling duplicate
    }

    [Header("Case Settings")]
    public string caseName = "Weapon Case";
    public int casePrice = 150;
    public List<CaseItem> itemsInCase = new List<CaseItem>();

    [Header("Shop Buttons (UI)")]
    public Button buyCaseButton;           // Single open button
    public Button buyFastButton;           // Fast single open button
    public Button buyTenButton;            // Open x10 button
    public TextMeshProUGUI priceText;
    public TextMeshProUGUI tenPriceText;

    [Header("Roulette / Win Panel (UI)")]
    public GameObject casePanel;
    public Image skinPreviewImage;
    public TextMeshProUGUI skinNameText;
    public TextMeshProUGUI duplicateNoticeText; 
    public TextMeshProUGUI multiDropListText;   // TMP field for x10 drop summary

    [Header("Action Buttons")]
    public Button equipButton;   
    public Button sellButton;    
    public Button closeButton;   

    [Header("Animation Settings")]
    public int totalTicks = 30;

    private bool isSpinning = false;
    private CaseItem currentWinningItem;
    private List<CaseItem> multiWinningItems = new List<CaseItem>();
    private bool isMultiOpen = false;

    void Start()
    {
        UpdatePriceUI();

        if (buyCaseButton != null)
            buyCaseButton.onClick.AddListener(() => BuyAndOpenCase(fastMode: false, count: 1));

        if (buyFastButton != null)
            buyFastButton.onClick.AddListener(() => BuyAndOpenCase(fastMode: true, count: 1));

        if (buyTenButton != null)
            buyTenButton.onClick.AddListener(() => BuyAndOpenCase(fastMode: false, count: 10));

        if (casePanel != null)
            casePanel.SetActive(false);

        if (equipButton != null)
            equipButton.onClick.AddListener(EquipWinningSkin);

        if (sellButton != null)
            sellButton.onClick.AddListener(SellWinningSkin);

        if (closeButton != null)
            closeButton.onClick.AddListener(ClosePanel);

        ToggleButtons(false);
    }

    private void UpdatePriceUI()
    {
        if (priceText != null)
            priceText.text = "Open: " + casePrice;

        if (tenPriceText != null)
            tenPriceText.text = "Open x10: " + (casePrice * 10);
    }

    public void BuyAndOpenCase(bool fastMode, int count)
    {
        if (isSpinning) return;

        if (CoinManager.Instance == null || GameManager.Instance == null)
            return;

        if (itemsInCase.Count == 0)
        {
            Debug.LogError("[CaseOpener] Error: Case contains no items!");
            return;
        }

        int totalPrice = casePrice * count;

        if (CoinManager.Instance.SpendCoins(totalPrice))
        {
            isMultiOpen = count > 1;
            multiWinningItems.Clear();

            for (int i = 0; i < count; i++)
            {
                multiWinningItems.Add(GetRandomItemByWeight());
            }

            // The rarest item has the lowest dropChance
            CaseItem topItem = multiWinningItems.OrderBy(item => item.dropChance).First();

            if (fastMode)
            {
                ProcessFastOpen(topItem);
            }
            else
            {
                StartCoroutine(SpinRoutine(topItem));
            }
        }
        else
        {
            Debug.Log("[CaseOpener] Not enough coins!");
        }
    }

    private CaseItem GetRandomItemByWeight()
    {
        float totalChance = 0f;
        foreach (var item in itemsInCase) totalChance += item.dropChance;

        float randomVal = Random.Range(0f, totalChance);
        float currentSum = 0f;

        foreach (var item in itemsInCase)
        {
            currentSum += item.dropChance;
            if (randomVal <= currentSum) return item;
        }
        return itemsInCase[0];
    }

    private IEnumerator SpinRoutine(CaseItem bestItem)
    {
        isSpinning = true;
        currentWinningItem = bestItem;

        SetupPanelBeforeOpen();

        // Visual roulette animation
        for (int i = 0; i < totalTicks; i++)
        {
            CaseItem randomVisualItem = itemsInCase[Random.Range(0, itemsInCase.Count)];
            UpdateVisuals(randomVisualItem);

            float progress = (float)i / totalTicks;
            float delay = Mathf.Lerp(0.04f, 0.45f, progress * progress);
            yield return new WaitForSeconds(delay);
        }

        FinalizeOpenResults(bestItem);
        isSpinning = false;
    }

    private void ProcessFastOpen(CaseItem bestItem)
    {
        currentWinningItem = bestItem;
        SetupPanelBeforeOpen();
        FinalizeOpenResults(bestItem);
    }

    private void SetupPanelBeforeOpen()
    {
        if (casePanel != null)
            casePanel.SetActive(true);

        ToggleButtons(false);
        if (duplicateNoticeText != null) duplicateNoticeText.gameObject.SetActive(false);
        if (multiDropListText != null) multiDropListText.gameObject.SetActive(false);
    }

    private void FinalizeOpenResults(CaseItem bestItem)
    {
        UpdateVisuals(bestItem);

        if (isMultiOpen)
        {
            ProcessMultiDropRewards();
        }
        else
        {
            ProcessSingleDropReward(bestItem);
        }

        // Enable action buttons
        if (equipButton != null) equipButton.gameObject.SetActive(true);
        if (closeButton != null) closeButton.gameObject.SetActive(true);
    }

    private void ProcessSingleDropReward(CaseItem item)
    {
        bool isDuplicate = GameManager.Instance.unlockedSkins.Contains(item.skinId);

        // Добавляем скин в инвентарь
        GameManager.Instance.unlockedSkins.Add(item.skinId);
        GameManager.Instance.SaveSkins();

        if (isDuplicate)
        {
            if (duplicateNoticeText != null)
            {
                duplicateNoticeText.text = "Duplicate! Added to inventory.";
                duplicateNoticeText.gameObject.SetActive(true);
            }
        }
        else
        {
            if (duplicateNoticeText != null) 
                duplicateNoticeText.gameObject.SetActive(false);
        }

        // Включаем кнопку продажи ВСЕГДА при одиночном открытии, 
        // чтобы можно было продать любой только что выпавший скин
        if (sellButton != null) 
            sellButton.gameObject.SetActive(true);
    }

    private void ProcessMultiDropRewards()
    {
        string dropSummary = "**Received items:**\n";
        int totalSellableDuplicates = 0;

        foreach (var item in multiWinningItems)
        {
            bool isDuplicate = GameManager.Instance.unlockedSkins.Contains(item.skinId);
            GameManager.Instance.unlockedSkins.Add(item.skinId);

            string dupTag = isDuplicate ? " (Duplicate)" : " (NEW!)";
            dropSummary += $"• {item.skinName}{dupTag}\n";

            if (isDuplicate) totalSellableDuplicates++;
        }

        GameManager.Instance.SaveSkins();

        if (multiDropListText != null)
        {
            multiDropListText.text = dropSummary;
            multiDropListText.gameObject.SetActive(true);
        }

        if (duplicateNoticeText != null)
        {
            duplicateNoticeText.text = $"Rarest item shown above! Opened x10 cases.";
            duplicateNoticeText.gameObject.SetActive(true);
        }

        // Hide single-sell button for multi-drop view (or optionally handle auto-sell)
        if (sellButton != null) sellButton.gameObject.SetActive(false);
    }

    private void UpdateVisuals(CaseItem item)
    {
        if (skinPreviewImage != null && item.skinIcon != null)
            skinPreviewImage.sprite = item.skinIcon;

        if (skinNameText != null)
            skinNameText.text = item.skinName;
    }

    private void ToggleButtons(bool state)
    {
        if (equipButton != null) equipButton.gameObject.SetActive(state);
        if (sellButton != null) sellButton.gameObject.SetActive(state);
        if (closeButton != null) closeButton.gameObject.SetActive(state);
    }

    public void EquipWinningSkin()
    {
        if (isSpinning || currentWinningItem == null || GameManager.Instance == null) return;

        GameManager.Instance.selectedSkin = currentWinningItem.skinId;
        GameManager.Instance.SaveSkins();

        Debug.Log($"[CaseOpener] Equipped skin: {currentWinningItem.skinName}");
        ClosePanel();
    }

    public void SellWinningSkin()
    {
        if (isSpinning || currentWinningItem == null || CoinManager.Instance == null) return;

        CoinManager.Instance.AddCoins(currentWinningItem.sellPrice);
        GameManager.Instance.unlockedSkins.Remove(currentWinningItem.skinId);
        GameManager.Instance.SaveSkins();

        Debug.Log($"[CaseOpener] Sold duplicate {currentWinningItem.skinName} for {currentWinningItem.sellPrice} coins.");
        ClosePanel();
    }

    public void ClosePanel()
    {
        if (isSpinning) return;

        if (casePanel != null)
            casePanel.SetActive(false);

        currentWinningItem = null;
        multiWinningItems.Clear();
    }
}