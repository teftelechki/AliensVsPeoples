using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement; // Обязательно для работы со сценами
using System.Collections.Generic;
using System.IO;
using System;

public class CheatManager : MonoBehaviour
{
    public static CheatManager Instance { get; private set; }

    [Header("Массив доступных чит-кодов")]
    [SerializeField] private string[] availableCheatCodes = { 
        "MyFirstCheatCode", 
        "7355608", 
        "GodMode", 
        "InfiniteAmmo",
        "rtyrtyImAContentMakerOOOlllLL!@#$%Gfgfgf;';'555ttyurtyrty" 
    };

    private TMP_InputField cheatInputField; 

    private Dictionary<string, bool> cheatStates = new Dictionary<string, bool>();
    private string savePath;
    private readonly string encryptionKey = "UnityCheatKey2026";

    public event Action<string, bool> OnCheatToggled;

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
            ? Path.Combine(Application.persistentDataPath, "cheats.txt")
            : Path.Combine(Directory.GetCurrentDirectory(), "cheats.txt");

        InitializeCheats();
        LoadCheats();
    }

    private void OnEnable()
    {
        // Подписываемся на событие загрузки сцены
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        // Обязательно отписываемся при уничтожении
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void Start()
    {
        FindInputField();
    }

    // Этот метод вызывается автоматически КАЖДЫЙ РАЗ при загрузке новой сцены
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        FindInputField();
    }

    private void FindInputField()
    {
        cheatInputField = null; // Сбрасываем старую ссылку, так как мы на другой сцене

        GameObject inputObj = GameObject.Find("CheatInputField");
        if (inputObj != null)
        {
            cheatInputField = inputObj.GetComponent<TMP_InputField>();
        }

        if (cheatInputField != null)
        {
            cheatInputField.onEndEdit.RemoveAllListeners();
            cheatInputField.onEndEdit.AddListener(OnInputEndEdit);
            Debug.Log("[CheatManager] Инпут-филд успешно найден на новой сцене!");
        }
        else
        {
            // Это нормально, если на текущей сцене вообще нет окна читов (например, в самом геймплее)
            // Инкрементируй поиск или не обращай внимания, если окна нет
        }
    }

    private void OnInputEndEdit(string text)
    {
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Application.isMobilePlatform)
        {
            ActivateEnteredCheat();
        }
    }

    private void InitializeCheats()
    {
        foreach (var cheat in availableCheatCodes)
        {
            if (!cheatStates.ContainsKey(cheat))
            {
                cheatStates[cheat] = false;
            }
        }
    }

    public void ActivateEnteredCheat()
    {
        if (cheatInputField == null)
        {
            FindInputField();
            if (cheatInputField == null) return;
        }

        string enteredCode = cheatInputField.text.Trim();
        if (string.IsNullOrEmpty(enteredCode)) return;

        ToggleCheat(enteredCode);
        cheatInputField.text = "";
    }

    public void ToggleCheat(string cheatName)
    {
        bool isValid = Array.Exists(availableCheatCodes, element => element == cheatName);
        if (!isValid) return;

        if (cheatStates.ContainsKey(cheatName))
        {
            cheatStates[cheatName] = !cheatStates[cheatName];
        }
        else
        {
            cheatStates[cheatName] = true;
        }

        bool currentState = cheatStates[cheatName];
        SaveCheats();
        OnCheatToggled?.Invoke(cheatName, currentState);
    }

    public bool IsCheatActive(string cheatName)
    {
        LoadCheats();
        if (cheatStates.TryGetValue(cheatName, out bool state))
        {
            return state;
        }
        return false;
    }

    private string EncryptDecrypt(string text)
    {
        string result = "";
        for (int i = 0; i < text.Length; i++)
        {
            result += (char)(text[i] ^ encryptionKey[i % encryptionKey.Length]);
        }
        return result;
    }

    public void SaveCheats()
    {
        try
        {
            string plainText = "";
            foreach (var pair in cheatStates)
            {
                plainText += $"Cheat \"{pair.Key}\" {pair.Value.ToString().ToLower()}\n";
            }
            File.WriteAllText(savePath, EncryptDecrypt(plainText));
        }
        catch (Exception e) { Debug.LogError(e.Message); }
    }

    public void LoadCheats()
    {
        if (!File.Exists(savePath))
        {
            SaveCheats(); 
            return;
        }

        try
        {
            string encryptedText = File.ReadAllText(savePath);
            string plainText = EncryptDecrypt(encryptedText);
            string[] lines = plainText.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            
            foreach (string line in lines)
            {
                if (line.StartsWith("Cheat"))
                {
                    int firstQuote = line.IndexOf('"');
                    int lastQuote = line.LastIndexOf('"');

                    if (firstQuote != -1 && lastQuote != -1 && lastQuote > firstQuote)
                    {
                        string cheatName = line.Substring(firstQuote + 1, lastQuote - firstQuote - 1);
                        string boolPart = line.Substring(lastQuote + 1).Trim();

                        if (bool.TryParse(boolPart, out bool isActive))
                        {
                            if (cheatStates.ContainsKey(cheatName))
                            {
                                cheatStates[cheatName] = isActive;
                            }
                        }
                    }
                }
            }
        }
        catch (Exception e) { Debug.LogError(e.Message); }
    }
}