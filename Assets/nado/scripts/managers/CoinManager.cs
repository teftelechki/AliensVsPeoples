using UnityEngine;
using System;
using System.IO;

public class CoinManager : MonoBehaviour
{
    public static CoinManager Instance { get; private set; }

    // Событие для UI, вызывается при изменении монет
    public event Action<int> OnCoinsChanged;

    [Header("Монеты")]
    public int currentCoins = 0;

    [Header("UI Всплывающего текста")]
    [SerializeField] private GameObject floatingTextPrefab;
    public Canvas targetCanvas;

    [Header("Настройки спавна на экране")]
    [Range(0.1f, 0.4f)] [SerializeField] private float screenPadding = 0.2f; 

    private string savePath;

    [System.Serializable]
    private class SaveData
    {
        public int coins;
    }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        savePath = Application.isMobilePlatform 
            ? Path.Combine(Application.persistentDataPath, "coins.json")
            : Path.Combine(Directory.GetCurrentDirectory(), "coins.json");

        LoadCoins();
    }

    public void AddCoins(int amount)
    {
        if (amount <= 0) return;

        currentCoins += amount;
        ShowFloatingText("+" + amount + " coins");
        SaveCoins();
        
        OnCoinsChanged?.Invoke(currentCoins);
    }

    public bool SpendCoins(int amount)
    {
        if (currentCoins >= amount)
        {
            currentCoins -= amount;
            SaveCoins();

            OnCoinsChanged?.Invoke(currentCoins);
            return true;
        }
        return false;
    }

    private void ShowFloatingText(string text)
    {
        if (floatingTextPrefab == null || targetCanvas == null) return;

        float randomX = UnityEngine.Random.Range(Screen.width * screenPadding, Screen.width * (1f - screenPadding));
        float randomY = UnityEngine.Random.Range(Screen.height * screenPadding, Screen.height * (1f - screenPadding));
        Vector3 randomScreenPos = new Vector3(randomX, randomY, 0f);

        GameObject popup = Instantiate(floatingTextPrefab, targetCanvas.transform);
        popup.transform.position = randomScreenPos;

        if (popup.TryGetComponent<FloatingText>(out var floatScript))
        {
            floatScript.Setup(text);
        }
    }

    public void SaveCoins()
    {
        SaveData data = new SaveData { coins = currentCoins };
        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(savePath, json);
    }

    public void LoadCoins()
    {
        if (File.Exists(savePath))
        {
            string json = File.ReadAllText(savePath);
            SaveData data = JsonUtility.FromJson<SaveData>(json);
            currentCoins = data.coins;
            
            OnCoinsChanged?.Invoke(currentCoins);
        }
    }
}