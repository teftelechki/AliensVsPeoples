using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;
using Unity.Netcode;
using System.Collections;
using System.Collections.Generic;

public class BattleManager : NetworkBehaviour
{
    public static BattleManager Instance;

    [Header("UI Счета (находится автоматически по именам)")]
    public TextMeshProUGUI blueTeamScoreText;
    public TextMeshProUGUI redTeamScoreText;

    [Header("Массив карт для раундов")]
    public List<string> roundSceneNames = new List<string>();

    [Header("Экран победы матча")]
    public string finalWinSceneName = "FinalWinScene";

    [Header("Префаб игрока для респавна в раундах")]
    public GameObject playerPrefab;

    // Сетевые переменные счета раундов
    public NetworkVariable<int> blueScore = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public NetworkVariable<int> redScore = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    // Сохранение данных игроков для респавна между раундами (clientId -> team)
    private Dictionary<ulong, string> activePlayersTeams = new Dictionary<ulong, string>();

    // Состояние овертайма (когда счет 12:12)
    private bool isOvertime = false;
    private int overtimeRoundsPlayed = 0;
    private bool roundEnded = false;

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
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        FindScoreUIReferences();
        UpdateScoreUI();
    }

    private void FindScoreUIReferences()
    {
        if (blueTeamScoreText == null)
        {
            GameObject blueObj = GameObject.Find("BlueTeamScoreText");
            if (blueObj != null) blueTeamScoreText = blueObj.GetComponent<TextMeshProUGUI>();
        }

        if (redTeamScoreText == null)
        {
            GameObject redObj = GameObject.Find("RedTeamScoreText");
            if (redObj != null) redTeamScoreText = redObj.GetComponent<TextMeshProUGUI>();
        }
    }

    public override void OnNetworkSpawn()
    {
        blueScore.OnValueChanged += OnScoreChanged;
        redScore.OnValueChanged += OnScoreChanged;
        FindScoreUIReferences();
        UpdateScoreUI();

        if (IsServer)
        {
            // Подписываемся на завершение загрузки сцен сетевым менеджером Netcode
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.SceneManager != null)
            {
                NetworkManager.Singleton.SceneManager.OnLoadEventCompleted += OnSceneLoadedEventCompleted;
            }
        }
    }

    public override void OnNetworkDespawn()
    {
        blueScore.OnValueChanged -= OnScoreChanged;
        redScore.OnValueChanged -= OnScoreChanged;

        if (NetworkManager.Singleton != null && NetworkManager.Singleton.SceneManager != null)
        {
            NetworkManager.Singleton.SceneManager.OnLoadEventCompleted -= OnSceneLoadedEventCompleted;
        }
    }

    private void OnScoreChanged(int oldValue, int newValue)
    {
        UpdateScoreUI();
    }

    private void UpdateScoreUI()
    {
        if (blueTeamScoreText != null) blueTeamScoreText.text = blueScore.Value.ToString();
        if (redTeamScoreText != null) redTeamScoreText.text = redScore.Value.ToString();
    }

    // Метод для регистрации команд игроков (вызывается из LobbyManager при старте игры)
    public void RegisterPlayerTeam(ulong clientId, string team)
    {
        if (!IsServer) return;
        activePlayersTeams[clientId] = team.ToLower().Trim();
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    public void NotifyTeamWipedServerRpc(string deadTeam)
    {
        NotifyTeamWiped(deadTeam);
    }

    public void NotifyTeamWiped(string deadTeam)
    {
        if (!IsServer) return;
        if (roundEnded) return;

        roundEnded = true;
        deadTeam = deadTeam.ToLower().Trim();

        Debug.Log($"[BattleManager] Раунд окончен. Команда {deadTeam} проиграла. Начисляем очко противнику.");

        if (deadTeam == "red")
        {
            blueScore.Value++;
        }
        else if (deadTeam == "blue")
        {
            redScore.Value++;
        }

        CheckMatchEndConditions();
    }

    private void CheckMatchEndConditions()
    {
        int bScore = blueScore.Value;
        int rScore = redScore.Value;

        if (!isOvertime)
        {
            if (bScore == 12 && rScore == 12)
            {
                isOvertime = true;
                overtimeRoundsPlayed = 0;
                StartCoroutine(LoadNextRoundRoutine());
                return;
            }

            if (bScore >= 13 || rScore >= 13)
            {
                EndMatch(bScore > rScore ? "Blue" : "Red");
                return;
            }
        }
        else
        {
            overtimeRoundsPlayed++;
            if (overtimeRoundsPlayed >= 2)
            {
                if (bScore != rScore)
                {
                    EndMatch(bScore > rScore ? "Blue" : "Red");
                    return;
                }
                else
                {
                    overtimeRoundsPlayed = 0;
                }
            }
            
            if (bScore >= 15 || rScore >= 15 || (Mathf.Abs(bScore - rScore) >= 2 && (bScore > 13 || rScore > 13)))
            {
                EndMatch(bScore > rScore ? "Blue" : "Red");
                return;
            }
        }

        StartCoroutine(LoadNextRoundRoutine());
    }

    private IEnumerator LoadNextRoundRoutine()
    {
        yield return new WaitForSeconds(3f);

        if (roundSceneNames == null || roundSceneNames.Count == 0)
        {
            Debug.LogError("[BattleManager] Список сцен (roundSceneNames) пуст!");
            yield break;
        }

        string randomMap = roundSceneNames[Random.Range(0, roundSceneNames.Count)];
        roundEnded = false;

        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer)
        {
            NetworkManager.Singleton.SceneManager.LoadScene(randomMap, LoadSceneMode.Single);
        }
    }

    // Перехват спавна игроков BattleManager'ом на каждой новой загруженной сцене раунда
    private void OnSceneLoadedEventCompleted(string sceneName, LoadSceneMode loadSceneMode, List<ulong> clientsCompleted, List<ulong> clientsTimedOut)
    {
        if (!IsServer) return;

        // Проверяем, является ли загруженная сцена одной из боевых сцен раундов
        if (!roundSceneNames.Contains(sceneName)) return;

        GameObject prefabToSpawn = playerPrefab != null ? playerPrefab : NetworkManager.Singleton.NetworkConfig.PlayerPrefab;
        if (prefabToSpawn == null) return;

        SingleplayerCharacterCleaner cleaner = FindAnyObjectByType<SingleplayerCharacterCleaner>();
        if (cleaner != null)
        {
            cleaner.spawnMode = SingleplayerCharacterCleaner.SpawnMode.Battle;
        }

        // Спавним каждого подключенного игрока на его командную точку
        foreach (var kvp in activePlayersTeams)
        {
            ulong clientId = kvp.Key;
            string playerTeam = kvp.Value;

            Vector3 spawnPos = Vector3.zero;
            Quaternion spawnRot = Quaternion.identity;

            if (cleaner != null)
            {
                SingleplayerCharacterCleaner.GetNextSpawnPose(cleaner, playerTeam, out spawnPos, out spawnRot);
            }

            GameObject playerInstance = Instantiate(prefabToSpawn, spawnPos, spawnRot);
            NetworkObject netObj = playerInstance.GetComponent<NetworkObject>();
            if (netObj != null)
            {
                netObj.SpawnAsPlayerObject(clientId, true);
            }
        }
    }

    private void EndMatch(string winningTeamName)
    {
        StartCoroutine(EndMatchRoutine(winningTeamName));
    }

    private IEnumerator EndMatchRoutine(string winningTeamName)
    {
        yield return new WaitForSeconds(2f);

        if (GameManager.Instance != null)
        {
            GameManager.Instance.chosenTeam = winningTeamName + " win the match";
        }

        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer)
        {
            NetworkManager.Singleton.SceneManager.LoadScene(finalWinSceneName, LoadSceneMode.Single);
        }
    }
}