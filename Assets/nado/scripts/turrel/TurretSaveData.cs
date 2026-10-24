using UnityEngine;
using System.IO;

public class TurretSaveData : MonoBehaviour
{
    public static TurretSaveData Instance { get; private set; }

    public int currentTurretLevel = 1;
    private string savePath;

    [System.Serializable]
    public class TurretStats
    {
        public int level;
        public int upgradePrice;
        public float damage;
        public float fireRate;
        public float range;
    }

    [Header("Настройки Уровней Турели")]
    public TurretStats[] turretLevels = new TurretStats[]
    {
        new TurretStats { level = 1, upgradePrice = 0,   damage = 10f, fireRate = 1.5f, range = 15f },
        new TurretStats { level = 2, upgradePrice = 100, damage = 18f, fireRate = 2.5f, range = 20f },
        new TurretStats { level = 3, upgradePrice = 250, damage = 30f, fireRate = 4.0f, range = 25f }
    };

    [System.Serializable]
    private class SaveData
    {
        public int level;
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
            ? Path.Combine(Application.persistentDataPath, "turret.json")
            : Path.Combine(Directory.GetCurrentDirectory(), "turret.json");
            
        LoadData();
    }

    public int GetCurrentLevel()
    {
        return currentTurretLevel;
    }

    public void SetCurrentLevel(int lvl)
    {
        currentTurretLevel = lvl;
    }

    public TurretStats GetCurrentStats()
    {
        int lvl = GetCurrentLevel();
        int index = Mathf.Clamp(lvl - 1, 0, turretLevels.Length - 1);
        return turretLevels[index];
    }

    public void SaveDataFile()
    {
        SaveData data = new SaveData { level = GetCurrentLevel() };
        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(savePath, json);
    }

    public void LoadData()
    {
        if (File.Exists(savePath))
        {
            string json = File.ReadAllText(savePath);
            SaveData data = JsonUtility.FromJson<SaveData>(json);
            SetCurrentLevel(data.level);
        }
        else
        {
            SetCurrentLevel(1);
            SaveDataFile();
        }
    }
}