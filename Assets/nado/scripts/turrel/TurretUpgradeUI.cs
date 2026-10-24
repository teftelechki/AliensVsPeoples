using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class TurretUpgradeUI : MonoBehaviour
{
    [Header("Тексты UI")]
    public TextMeshProUGUI levelText;
    public TextMeshProUGUI statsText;
    public TextMeshProUGUI priceText;
    public Button upgradeButton;

    void Start()
    {
        UpdateUI();
    }

    public void UpdateUI()
    {
        if (TurretSaveData.Instance == null) return;

        int currentLvl = TurretSaveData.Instance.GetCurrentLevel();
        var stats = TurretSaveData.Instance.GetCurrentStats();

        if (levelText != null)
            levelText.text = $"Turret LVL: {currentLvl}";

        if (statsText != null)
            statsText.text = $"Damage: {stats.damage}\nSpeed: {stats.fireRate}\nRange: {stats.range}M";

        if (currentLvl < TurretSaveData.Instance.turretLevels.Length)
        {
            var nextStats = TurretSaveData.Instance.turretLevels[currentLvl];

            if (priceText != null)
                priceText.text = $"{nextStats.upgradePrice} Coins";

            if (upgradeButton != null)
                upgradeButton.interactable = true;
        }
        else
        {
            if (priceText != null)
                priceText.text = "MAX LVL";

            if (upgradeButton != null)
                upgradeButton.interactable = false;
        }
    }

    public void BuyUpgrade()
    {
        if (TurretSaveData.Instance == null || CoinManager.Instance == null) return;

        int currentLvl = TurretSaveData.Instance.GetCurrentLevel();

        if (currentLvl < TurretSaveData.Instance.turretLevels.Length)
        {
            var nextStats = TurretSaveData.Instance.turretLevels[currentLvl];

            if (CoinManager.Instance.SpendCoins(nextStats.upgradePrice))
            {
                int newLvl = currentLvl + 1;
                TurretSaveData.Instance.SetCurrentLevel(newLvl);
                TurretSaveData.Instance.SaveDataFile();

                UpdateUI();
                Debug.Log("Турель успешно прокачана!");
            }
            else
            {
                Debug.Log("Не хватает монет!");
            }
        }
    }
}