using UnityEngine;
using System.IO;
using System.Collections.Generic;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [Header("Данные игрока")]
    public string chosenTeam = "";
    public string chosenClass = "none";
    public string chosenBattleTeam = "red"; // Новое поле для сохранения выбранной команды (red/blue/none)

    [Header("Система классов")]
    public List<string> unlockedClasses = new List<string>() { "none" };

    [Header("Система скинов")]
    public string selectedSkin = "default";
    public List<string> unlockedSkins = new List<string>() { "default" }; 

    private string savePath;

    [System.Serializable]
    private class GameSaveData
    {
        public string selectedSkin;
        public List<string> unlockedSkins;
        public List<string> unlockedClasses;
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

        if (Application.isMobilePlatform)
            savePath = Path.Combine(Application.persistentDataPath, "skins.json");
        else
            savePath = Path.Combine(Directory.GetCurrentDirectory(), "skins.json");

        LoadData();
    }

    public bool IsClassUnlocked(string classId)
    {
        return unlockedClasses.Contains(classId.ToLower());
    }

    public void UnlockClass(string classId)
    {
        string c = classId.ToLower();
        if (!unlockedClasses.Contains(c))
        {
            unlockedClasses.Add(c);
            SaveData();
        }
    }

    // Проверка: считаются ли два игрока союзниками (команда none никогда не союзник ничему)
    public bool ArePlayersAllies(string teamA, string teamB)
    {
        if (string.IsNullOrEmpty(teamA) || string.IsNullOrEmpty(teamB)) return false;
        if (teamA.ToLower() == "none" || teamB.ToLower() == "none") return false;
        return teamA.ToLower() == teamB.ToLower();
    }

    public int GetSkinCount(string skinId)
    {
        int count = 0;
        foreach (var s in unlockedSkins)
        {
            if (s == skinId) count++;
        }
        return count;
    }

    public void RemoveSkin(string skinId)
    {
        unlockedSkins.Remove(skinId);
        SaveData();
    }

    public void SaveData()
    {
        GameSaveData data = new GameSaveData();
        data.selectedSkin = selectedSkin;
        data.unlockedSkins = unlockedSkins;
        data.unlockedClasses = unlockedClasses;

        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(savePath, json);
    }

    public void LoadData()
    {
        if (File.Exists(savePath))
        {
            string json = File.ReadAllText(savePath);
            GameSaveData data = JsonUtility.FromJson<GameSaveData>(json);
            
            selectedSkin = data.selectedSkin;
            unlockedSkins = data.unlockedSkins ?? new List<string>() { "default" };
            
            unlockedClasses = data.unlockedClasses ?? new List<string>() { "none" };
            if (!unlockedClasses.Contains("none")) unlockedClasses.Add("none");
        }
        else
        {
            selectedSkin = "default";
            unlockedSkins = new List<string>() { "default" };
            unlockedClasses = new List<string>() { "none" };
            SaveData();
        }
    }

    public void SaveSkins()
    {
        SaveData();
    }
}