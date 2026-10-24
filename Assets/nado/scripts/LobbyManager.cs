using UnityEngine;
using UnityEngine.UI;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine.SceneManagement;
using TMPro;
using System.Text;
using System.Collections.Generic;
using System.Collections;
using System.Net;
using System.Net.Sockets;
using System;

public class LobbyManager : NetworkBehaviour
{
    [System.Serializable]
    public struct MapOption
    {
        public string displayName; 
        public string sceneName;   
        public bool isBattleScene; // Галочка: является ли сцена боевой (с командами Red/Blue)
    }

    [Header("UI Controls")]
    public TMP_InputField ipInputField;         
    public TMP_InputField passwordInputField; 
    public TMP_InputField nicknameInputField;  
    public TMP_Dropdown sceneDropdown;         
    public TMP_Dropdown difficultyDropdown;   
    public TMP_Dropdown battleTeamDropdown;    // Дропдаун для выбора Red/Blue команд
    public TextMeshProUGUI statusText;         
    public TextMeshProUGUI playersListText;    
    public TextMeshProUGUI hostIpText; 

    [Header("Map Selection")]
    public List<MapOption> availableMaps = new List<MapOption>();

    [Header("Player Settings")]
    public GameObject playerPrefab;

    [Header("Class Selection")]
    public ClassSelector classSelector;      

    [Header("Buttons")]
    public Button hostButton;         
    public Button startServerButton;   
    public Button joinButton;         
    public Button startGameButton;    

    private string roomPassword = "";
    private bool isGameStarting = false;
    
    // Статический инстанс для удобной проверки сцены извне (например, TeamAssigner)
    private static LobbyManager instance;

    // Структура для хранения данных игрока в лобби
    public struct LobbyPlayerData
    {
        public string playerName;
        public string battleTeam;
    }

    private Dictionary<ulong, LobbyPlayerData> connectedPlayersData = new Dictionary<ulong, LobbyPlayerData>();
    private Dictionary<ulong, LobbyPlayerData> pendingPlayersData = new Dictionary<ulong, LobbyPlayerData>();

    // Синхронизированный индекс выбранной карты для всех клиентов
    private int currentSelectedMapIndex = 0;

    private void Awake()
    {
        instance = this;

        if (NetworkManager.Singleton != null && (NetworkManager.Singleton.IsClient || NetworkManager.Singleton.IsServer))
        {
            NetworkManager.Singleton.Shutdown();
        }
    }

    public static bool IsCurrentSceneBattleStatic()
    {
        if (instance == null) return false;
        return instance.IsCurrentSceneBattle();
    }

    private void Start()
    {
        Debug.LogError("[LobbyManager] СКРИПТ УСПЕШНО ЗАГРУЖЕН И РАБОТАЕТ!");

        AutoFindUIReferences();

        if (startServerButton != null) startServerButton.gameObject.SetActive(false);
        if (startGameButton != null) startGameButton.gameObject.SetActive(false);
        if (hostIpText != null) hostIpText.text = "";

        if (sceneDropdown != null) 
        {
            sceneDropdown.gameObject.SetActive(false);
            PopulateSceneDropdown();
            
            sceneDropdown.onValueChanged.RemoveAllListeners();
            sceneDropdown.onValueChanged.AddListener(OnSceneDropdownChanged);
        }

        if (difficultyDropdown != null)
        {
            difficultyDropdown.gameObject.SetActive(false);
            difficultyDropdown.onValueChanged.RemoveAllListeners();
            difficultyDropdown.onValueChanged.AddListener(OnDifficultyChanged);
        }

        if (battleTeamDropdown != null)
        {
            battleTeamDropdown.ClearOptions();
            battleTeamDropdown.AddOptions(new List<string> { "<color=#FF4D4D>Red Team</color>", "<color=#4D79FF>Blue Team</color>" });
            
            battleTeamDropdown.onValueChanged.RemoveAllListeners();
            battleTeamDropdown.onValueChanged.AddListener(OnBattleTeamDropdownChanged);
            
            OnBattleTeamDropdownChanged(battleTeamDropdown.value);
        }

        if (playersListText != null) playersListText.text = "";

        if (hostButton != null) hostButton.onClick.AddListener(OnClickPrepareHost);
        if (startServerButton != null) startServerButton.onClick.AddListener(OnClickStartServer);
        if (joinButton != null) joinButton.onClick.AddListener(OnClickJoinPlayer);
        if (startGameButton != null) startGameButton.onClick.AddListener(OnClickStartGame);

        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.ConnectionApprovalCallback = ApprovalCheck;
        }

        LoadSavedNickname();
        UpdateBattleTeamDropdownInteractable();
    }

    private void AutoFindUIReferences()
    {
        if (nicknameInputField == null)
        {
            nicknameInputField = GameObject.Find("NicknameInputField")?.GetComponent<TMP_InputField>();
        }
        if (ipInputField == null)
        {
            ipInputField = GameObject.Find("IPInputField")?.GetComponent<TMP_InputField>();
        }
        if (passwordInputField == null)
        {
            passwordInputField = GameObject.Find("PasswordInputField")?.GetComponent<TMP_InputField>();
        }
        if (battleTeamDropdown == null)
        {
            battleTeamDropdown = GameObject.Find("BattleTeamDropdown")?.GetComponent<TMP_Dropdown>();
        }
    }

    private void LoadSavedNickname()
    {
        if (nicknameInputField != null && PlayerPrefs.HasKey("SavedPlayerNickname"))
        {
            if (string.IsNullOrEmpty(nicknameInputField.text))
            {
                nicknameInputField.text = PlayerPrefs.GetString("SavedPlayerNickname");
            }
        }
    }

    private string GetValidNickname(bool isHost = false)
    {
        AutoFindUIReferences();

        string nick = "";
        if (nicknameInputField != null && !string.IsNullOrEmpty(nicknameInputField.text))
        {
            nick = nicknameInputField.text.Trim();
        }

        if (string.IsNullOrEmpty(nick))
        {
            nick = PlayerPrefs.GetString("SavedPlayerNickname", isHost ? "Host" : "Player");
        }

        PlayerPrefs.SetString("SavedPlayerNickname", nick);
        PlayerPrefs.Save();
        return nick;
    }

    private void PopulateSceneDropdown()
    {
        sceneDropdown.ClearOptions();
        List<string> options = new List<string>();
        foreach (var map in availableMaps)
        {
            options.Add(map.displayName);
        }
        sceneDropdown.AddOptions(options);
    }

    private void OnSceneDropdownChanged(int index)
    {
        currentSelectedMapIndex = index;

        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer)
        {
            SyncSelectedMapClientRpc(index);
        }

        UpdateBattleTeamDropdownInteractable();
        UpdatePlayersListUI(); 
    }

    [ClientRpc]
    private void SyncSelectedMapClientRpc(int mapIndex)
    {
        currentSelectedMapIndex = mapIndex;
        if (sceneDropdown != null && sceneDropdown.value != mapIndex)
        {
            sceneDropdown.value = mapIndex;
        }
        UpdateBattleTeamDropdownInteractable();
        UpdatePlayersListUI();
    }

    private void OnBattleTeamDropdownChanged(int index)
    {
        if (battleTeamDropdown != null)
        {
            Image dropdownBg = battleTeamDropdown.GetComponent<Image>();

            if (index == 0) // Red Team
            {
                if (dropdownBg != null) dropdownBg.color = new Color(0.5f, 0.1f, 0.1f); 
                if (battleTeamDropdown.captionText != null) battleTeamDropdown.captionText.color = Color.white;
            }
            else // Blue Team
            {
                if (dropdownBg != null) dropdownBg.color = new Color(0.1f, 0.2f, 0.5f); 
                if (battleTeamDropdown.captionText != null) battleTeamDropdown.captionText.color = Color.white;
            }
        }

        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsConnectedClient)
        {
            string newTeam = IsCurrentSceneBattle() ? ((index == 1) ? "blue" : "red") : "none";
            
            if (GameManager.Instance != null)
            {
                GameManager.Instance.chosenBattleTeam = newTeam;
            }

            if (NetworkManager.Singleton.IsServer)
            {
                ulong hostId = NetworkManager.Singleton.LocalClientId;
                if (connectedPlayersData.ContainsKey(hostId))
                {
                    var data = connectedPlayersData[hostId];
                    data.battleTeam = newTeam;
                    connectedPlayersData[hostId] = data;
                    BroadcastPlayerListToAll();
                }
            }
            else
            {
                UpdatePlayerTeamServerRpc(newTeam);
            }
        }
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    public virtual void UpdatePlayerTeamServerRpc(string newTeam, RpcParams rpcParams = default)
    {
        ulong clientId = rpcParams.Receive.SenderClientId;
        if (connectedPlayersData.ContainsKey(clientId))
        {
            var data = connectedPlayersData[clientId];
            data.battleTeam = IsCurrentSceneBattle() ? newTeam : "none";
            connectedPlayersData[clientId] = data;
            BroadcastPlayerListToAll();
        }
    }

    private void BroadcastPlayerListToAll()
    {
        if (!NetworkManager.Singleton.IsServer) return;

        StringBuilder sb = new StringBuilder();
        foreach (var kvp in connectedPlayersData)
        {
            sb.Append($"{kvp.Key}:{kvp.Value.playerName}:{kvp.Value.battleTeam}|");
        }

        string packedData = sb.ToString();
        SyncAllPlayersDataClientRpc(packedData);
        UpdatePlayersListUI();
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void SyncAllPlayersDataClientRpc(string packedData)
    {
        connectedPlayersData.Clear();

        if (string.IsNullOrEmpty(packedData)) return;

        string[] players = packedData.Split(new char[] { '|' }, StringSplitOptions.RemoveEmptyEntries);
        foreach (var playerStr in players)
        {
            string[] parts = playerStr.Split(':');
            if (parts.Length >= 3)
            {
                if (ulong.TryParse(parts[0], out ulong clientId))
                {
                    string pName = parts[1];
                    string pTeam = parts[2];
                    connectedPlayersData[clientId] = new LobbyPlayerData 
                    { 
                        playerName = pName, 
                        battleTeam = pTeam 
                    };
                }
            }
        }
        UpdatePlayersListUI();
    }

    private void UpdateBattleTeamDropdownInteractable()
    {
        if (battleTeamDropdown == null) return;

        int currentIndex = currentSelectedMapIndex;
        if (currentIndex >= 0 && currentIndex < availableMaps.Count)
        {
            bool isBattle = availableMaps[currentIndex].isBattleScene;
            battleTeamDropdown.interactable = isBattle;

            // ЕСЛИ КАРТА НЕ БОЕВАЯ — ПРИНУДИТЕЛЬНО СТАВИМ "none" И В ЛОББИ, И В GAMEMANAGER
            if (!isBattle)
            {
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.chosenBattleTeam = "none";
                }

                // Если хост меняет карту на не-боевую, обновляем его команду в списке игроков
                if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer)
                {
                    ulong hostId = NetworkManager.Singleton.LocalClientId;
                    if (connectedPlayersData.ContainsKey(hostId))
                    {
                        var data = connectedPlayersData[hostId];
                        data.battleTeam = "none";
                        connectedPlayersData[hostId] = data;
                        BroadcastPlayerListToAll();
                    }
                }
            }
            else
            {
                // Если карта боевая, возвращаем значение из дропдауна (Red или Blue)
                OnBattleTeamDropdownChanged(battleTeamDropdown.value);
            }
        }
        else
        {
            battleTeamDropdown.interactable = false;
        }
    }

    private bool IsCurrentSceneBattle()
    {
        int idx = currentSelectedMapIndex;
        if (idx >= 0 && idx < availableMaps.Count)
        {
            return availableMaps[idx].isBattleScene;
        }
        return false;
    }

    private void OnDifficultyChanged(int index)
    {
        if (DifficultyManager.Instance != null)
        {
            DifficultyManager.Instance.SetDifficulty(index);
        }
    }

    public void OnClickPrepareHost()
    {
        SetStatus("Configure room settings, then click Start Server.");

        if (startServerButton != null) startServerButton.gameObject.SetActive(true);
        if (sceneDropdown != null) sceneDropdown.gameObject.SetActive(true);
        if (difficultyDropdown != null) difficultyDropdown.gameObject.SetActive(true);

        UpdateBattleTeamDropdownInteractable();

        if (hostButton != null) hostButton.interactable = false;
        if (joinButton != null) joinButton.interactable = false;
    }

    public void OnClickStartServer()
    {
        if (startServerButton != null) startServerButton.interactable = false;
        StartCoroutine(StartServerRoutine());
    }

    private IEnumerator StartServerRoutine()
    {
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        roomPassword = passwordInputField != null ? passwordInputField.text : "";

        if (difficultyDropdown != null && DifficultyManager.Instance != null)
        {
            DifficultyManager.Instance.SetDifficulty(difficultyDropdown.value);
        }

        if (NetworkManager.Singleton.IsListening)
        {
            NetworkManager.Singleton.Shutdown();
            while (NetworkManager.Singleton.IsListening)
            {
                yield return null; 
            }
            yield return new WaitForSeconds(0.2f);
        }

        if (NetworkManager.Singleton.NetworkConfig.NetworkTransport is UnityTransport utp)
        {
            utp.SetConnectionData("0.0.0.0", 7777, "0.0.0.0");
        }

        bool success = NetworkManager.Singleton.StartHost();

        if (success)
        {
            SetStatus("Server started! Waiting for players...");

            if (hostIpText != null)
            {
                string ip = GetLocalIPAddress();
                hostIpText.text = $"IP to connect: {ip}";
            }

            string hostNickname = GetValidNickname(true);
            string hostBattleTeam = "none";
            
            if (IsCurrentSceneBattle() && battleTeamDropdown != null && battleTeamDropdown.interactable)
            {
                hostBattleTeam = (battleTeamDropdown.value == 1) ? "blue" : "red";
            }
            
            if (GameManager.Instance != null)
            {
                GameManager.Instance.chosenBattleTeam = hostBattleTeam;
            }

            ulong hostId = NetworkManager.Singleton.LocalClientId;
            connectedPlayersData[hostId] = new LobbyPlayerData { playerName = hostNickname + " (Host)", battleTeam = hostBattleTeam };
            UpdatePlayersListUI();

            NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
            NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnect;
            NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnect;

            if (startServerButton != null) startServerButton.gameObject.SetActive(false);
            if (startGameButton != null) startGameButton.gameObject.SetActive(true);
            if (passwordInputField != null) passwordInputField.interactable = false;
        }
        else
        {
            SetStatus("Failed to start server.");
            if (startServerButton != null) startServerButton.interactable = true;
        }
    }

    private string GetLocalIPAddress()
    {
        try
        {
            string hostName = Dns.GetHostName();
            IPHostEntry hostEntry = Dns.GetHostEntry(hostName);

            foreach (var ip in hostEntry.AddressList)
            {
                if (ip.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(ip))
                {
                    return ip.ToString();
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[Lobby] IP Error: {e.Message}");
        }

        return "127.0.0.1";
    }

    public void OnClickJoinPlayer()
    {
        StartCoroutine(JoinClientRoutine());
    }

    private IEnumerator JoinClientRoutine()
    {
        if (NetworkManager.Singleton.IsListening || NetworkManager.Singleton.IsConnectedClient)
        {
            NetworkManager.Singleton.Shutdown();
            while (NetworkManager.Singleton.IsListening)
            {
                yield return null;
            }
            yield return new WaitForSeconds(0.3f);
        }

        string rawIp = (ipInputField != null && !string.IsNullOrEmpty(ipInputField.text)) ? ipInputField.text.Trim() : "127.0.0.1";
        string clientPassword = passwordInputField != null ? passwordInputField.text : "";
        string clientNickname = GetValidNickname(false);

        string chosenClass = "soldier";
        if (GameManager.Instance != null && !string.IsNullOrEmpty(GameManager.Instance.chosenClass))
        {
            chosenClass = GameManager.Instance.chosenClass;
        }

        string chosenBattleTeam = "none";
        if (IsCurrentSceneBattle() && battleTeamDropdown != null && battleTeamDropdown.interactable)
        {
            chosenBattleTeam = (battleTeamDropdown.value == 1) ? "blue" : "red";
        }

        if (GameManager.Instance != null)
        {
            GameManager.Instance.chosenBattleTeam = chosenBattleTeam;
        }

        if (NetworkManager.Singleton.NetworkConfig.NetworkTransport is UnityTransport utp)
        {
            utp.SetConnectionData(rawIp, 7777);
        }

        string payloadString = $"{clientPassword}|{chosenClass}|{clientNickname}|{chosenBattleTeam}";
        byte[] payloadBytes = Encoding.UTF8.GetBytes(payloadString);
        NetworkManager.Singleton.NetworkConfig.ConnectionData = payloadBytes;

        NetworkManager.Singleton.OnClientDisconnectCallback -= OnLocalClientDisconnected;
        NetworkManager.Singleton.OnClientDisconnectCallback += OnLocalClientDisconnected;

        bool success = NetworkManager.Singleton.StartClient();

        if (success)
        {
            SetStatus($"Connecting to {rawIp}...");
            ResetUIInteractable(false);
        }
        else
        {
            SetStatus("Failed to initialize Client.");
            ResetUIInteractable(true);
        }
    }

    private void ApprovalCheck(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
    {
        try
        {
            if (request.ClientNetworkId == NetworkManager.Singleton.LocalClientId)
            {
                response.Approved = true;
                response.CreatePlayerObject = false; 
                return;
            }

            if (request.Payload == null || request.Payload.Length == 0)
            {
                response.Approved = false;
                response.Reason = "Empty payload!";
                return;
            }

            string rawPayload = Encoding.UTF8.GetString(request.Payload);
            string[] data = rawPayload.Split('|');

            string clientPassword = data.Length > 0 ? data[0] : "";
            string clientNickname = "Player";
            string clientBattleTeam = IsCurrentSceneBattle() ? "red" : "none";

            if (data.Length >= 4)
            {
                clientNickname = data[2].Trim();
                clientBattleTeam = IsCurrentSceneBattle() ? data[3].Trim() : "none";
            }
            else if (data.Length >= 3)
            {
                clientNickname = data[2].Trim();
            }

            if (clientPassword == roomPassword)
            {
                response.Approved = true;
                response.CreatePlayerObject = false; 
                pendingPlayersData[request.ClientNetworkId] = new LobbyPlayerData { playerName = clientNickname, battleTeam = clientBattleTeam };
            }
            else
            {
                response.Approved = false;
                response.Reason = "Wrong Password!";
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"[Server] Approval Error: {e.Message}");
            response.Approved = false;
            response.Reason = "Server Error";
        }
    }

    private void OnLocalClientDisconnected(ulong clientId)
    {
        if (NetworkManager.Singleton.IsServer) return;

        string disconnectReason = NetworkManager.Singleton.DisconnectReason;
        if (string.IsNullOrEmpty(disconnectReason))
        {
            disconnectReason = "Connection timed out / Refused";
        }

        SetStatus($"Disconnected: {disconnectReason}");
        ResetUIInteractable(true);
    }

    private void ResetUIInteractable(bool state)
    {
        if (hostButton != null) hostButton.interactable = state;
        if (joinButton != null) joinButton.interactable = state;
        if (passwordInputField != null) passwordInputField.interactable = state;
        if (nicknameInputField != null) nicknameInputField.interactable = state;
    }

    private void OnClientConnected(ulong clientId)
    {
        if (NetworkManager.Singleton.IsServer)
        {
            if (clientId == NetworkManager.Singleton.LocalClientId) return;

            LobbyPlayerData playerData = new LobbyPlayerData { playerName = "Player", battleTeam = IsCurrentSceneBattle() ? "red" : "none" };
            if (pendingPlayersData.ContainsKey(clientId))
            {
                playerData = pendingPlayersData[clientId];
                pendingPlayersData.Remove(clientId);
            }

            connectedPlayersData[clientId] = playerData;

            SyncSelectedMapClientRpc(currentSelectedMapIndex);
            BroadcastPlayerListToAll();
        }
    }

    private void OnClientDisconnect(ulong clientId)
    {
        if (connectedPlayersData.ContainsKey(clientId))
        {
            connectedPlayersData.Remove(clientId);
        }
        if (pendingPlayersData.ContainsKey(clientId))
        {
            pendingPlayersData.Remove(clientId);
        }
        
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer)
        {
            BroadcastPlayerListToAll();
        }
    }

    private void UpdatePlayersListUI()
    {
        if (playersListText == null) return;

        bool isBattle = IsCurrentSceneBattle();
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("Connected Players:");

        foreach (var kvp in connectedPlayersData)
        {
            string nameStr = kvp.Value.playerName;
            string teamStr = kvp.Value.battleTeam;

            if (isBattle)
            {
                string hexColor = (teamStr == "blue") ? "#4D79FF" : "#FF4D4D"; 
                sb.AppendLine($"<color={hexColor}>{nameStr} [{teamStr.ToUpper()}]</color>");
            }
            else
            {
                sb.AppendLine(nameStr);
            }
        }
        playersListText.text = sb.ToString();
    }

    public void OnClickStartGame()
    {
        if (!NetworkManager.Singleton.IsServer) return;
        if (isGameStarting) return;

        if (availableMaps.Count > 0)
        {
            int selectedIndex = currentSelectedMapIndex;
            if (selectedIndex >= 0 && selectedIndex < availableMaps.Count)
            {
                if (availableMaps[selectedIndex].isBattleScene)
                {
                    int redCount = 0;
                    int blueCount = 0;

                    foreach (var pData in connectedPlayersData.Values)
                    {
                        if (pData.battleTeam == "blue")
                            blueCount++;
                        else
                            redCount++;
                    }

                    if (redCount == 0)
                    {
                        SetStatus("There are no players in the red team");
                        return;
                    }

                    if (blueCount == 0)
                    {
                        SetStatus("There are no players in the blue team");
                        return;
                    }
                }

                isGameStarting = true;
                if (startGameButton != null) startGameButton.interactable = false;

                string realSceneName = availableMaps[selectedIndex].sceneName;
                
                NetworkManager.Singleton.SceneManager.OnLoadEventCompleted -= OnSceneLoadedEventCompleted;
                NetworkManager.Singleton.SceneManager.OnLoadEventCompleted += OnSceneLoadedEventCompleted;
                
                NetworkManager.Singleton.SceneManager.LoadScene(realSceneName, LoadSceneMode.Single);
            }
        }
    }

    private void OnSceneLoadedEventCompleted(string sceneName, LoadSceneMode loadSceneMode, List<ulong> clientsCompleted, List<ulong> clientsTimedOut)
    {
        NetworkManager.Singleton.SceneManager.OnLoadEventCompleted -= OnSceneLoadedEventCompleted;

        if (!NetworkManager.Singleton.IsServer) return;

        GameObject prefabToSpawn = playerPrefab != null ? playerPrefab : NetworkManager.Singleton.NetworkConfig.PlayerPrefab;
        if (prefabToSpawn == null) return;

        SingleplayerCharacterCleaner cleaner = UnityEngine.Object.FindAnyObjectByType<SingleplayerCharacterCleaner>();

        int selectedIndex = currentSelectedMapIndex;
        bool isBattle = (selectedIndex >= 0 && selectedIndex < availableMaps.Count) && availableMaps[selectedIndex].isBattleScene;

        if (cleaner != null)
        {
            cleaner.spawnMode = isBattle ? SingleplayerCharacterCleaner.SpawnMode.Battle : SingleplayerCharacterCleaner.SpawnMode.Default;
        }

        foreach (var kvp in connectedPlayersData)
        {
            ulong clientId = kvp.Key;
            
            // ЕСЛИ КАРТА НЕ БОЕВАЯ — ПРИНУДИТЕЛЬНО СТАВИМ "none"
            string playerTeam = isBattle ? kvp.Value.battleTeam : "none"; 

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
        // Внутри OnSceneLoadedEventCompleted в LobbyManager добавь:
        if (BattleManager.Instance != null)
        {
            BattleManager.Instance.playerPrefab = prefabToSpawn;
            foreach (var kvp in connectedPlayersData)
            {
                string pTeam = isBattle ? kvp.Value.battleTeam : "none";
                BattleManager.Instance.RegisterPlayerTeam(kvp.Key, pTeam);
            }
        }
    }

    private void SetStatus(string msg)
    {
        if (statusText != null) statusText.text = msg;
        Debug.Log("[Lobby] " + msg);
    }
}