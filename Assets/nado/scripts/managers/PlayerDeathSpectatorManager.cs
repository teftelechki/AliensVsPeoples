using UnityEngine;
using Unity.Netcode;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.SceneManagement;

public class PlayerDeathSpectatorManager : NetworkBehaviour
{
    public static PlayerDeathSpectatorManager Instance;

    [Header("Settings")]
    public float respawnTime = 20f;
    public string lobbySceneName = "LobbyScene"; // Сцена лобби мультиплеера

    private bool isDead = false;
    private float currentRespawnTimer = 0f;
    
    private List<Transform> availableSpectateTargets = new List<Transform>();
    private int currentTargetIndex = 0;
    
    private Camera localSpectatorCamera;
    private GameObject myPlayerInstance;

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

    private void Update()
    {
        if (!isDead) return;

        // Таймер 20 секунд до возрождения
        if (currentRespawnTimer > 0)
        {
            currentRespawnTimer -= Time.deltaTime;
            if (currentRespawnTimer <= 0)
            {
                RequestRespawnServerRpc();
            }
        }

        // Переключение камер по ЛКМ и ПКМ
        HandleSpectatorInput();
        UpdateCameraTargetPosition();
    }

    private void HandleSpectatorInput()
    {
        RefreshSpectateTargets();

        if (availableSpectateTargets.Count == 0) return;

        // ЛКМ (Mouse 0) — следующий игрок
        if (Input.GetMouseButtonDown(0))
        {
            currentTargetIndex = (currentTargetIndex + 1) % availableSpectateTargets.Count;
        }
        // ПКМ (Mouse 1) — предыдущий игрок
        else if (Input.GetMouseButtonDown(1))
        {
            currentTargetIndex = (currentTargetIndex - 1 + availableSpectateTargets.Count) % availableSpectateTargets.Count;
        }
    }

    private void UpdateCameraTargetPosition()
    {
        RefreshSpectateTargets();

        if (availableSpectateTargets.Count > 0)
        {
            if (currentTargetIndex >= availableSpectateTargets.Count)
                currentTargetIndex = 0;

            Transform target = availableSpectateTargets[currentTargetIndex];
            if (target != null && localSpectatorCamera != null)
            {
                localSpectatorCamera.transform.position = target.position + Vector3.up * 1.6f;
                localSpectatorCamera.transform.rotation = target.rotation;
            }
        }
    }

    private void RefreshSpectateTargets()
    {
        availableSpectateTargets.Clear();
        Health[] allHealths = FindObjectsByType<Health>(FindObjectsSortMode.None);

        bool isBattle = LobbyManager.IsCurrentSceneBattleStatic();
        string myTeam = GameManager.Instance != null ? GameManager.Instance.chosenBattleTeam : "none";

        foreach (var h in allHealths)
        {
            if (h.isPlayer && h.currentHealth > 0)
            {
                // Фильтрация по командам для режима Battle (красные видят красных, синие — синих)
                if (isBattle)
                {
                    string targetTeam = "none";
                    TeamAssigner tAssigner = h.GetComponent<TeamAssigner>();
                    if (tAssigner != null && tAssigner.currentBattleTeam.Value != default)
                    {
                        targetTeam = tAssigner.currentBattleTeam.Value.ToString().ToLower().Trim();
                    }

                    if (targetTeam != myTeam) continue;
                }

                availableSpectateTargets.Add(h.transform);
            }
        }
    }

    // Вызывается из Health.cs при гибели локального игрока
    public void OnLocalPlayerDeath(GameObject playerObj, Camera playerCam)
    {
        isDead = true;
        currentRespawnTimer = respawnTime;
        myPlayerInstance = playerObj;
        localSpectatorCamera = playerCam;

        // Отключаем управление и компоненты персонажа, оставляя камеру
        if (myPlayerInstance != null)
        {
            var comps = myPlayerInstance.GetComponentsInChildren<MonoBehaviour>();
            foreach (var comp in comps)
            {
                if (comp != this && comp != localSpectatorCamera)
                {
                    comp.enabled = false;
                }
            }
        }
    }

    [ServerRpc(RequireOwnership = false)]
    private void RequestRespawnServerRpc(ServerRpcParams rpcParams = default)
    {
        ulong clientId = rpcParams.Receive.SenderClientId;
        RespawnClientRpc(clientId);
    }

    [ClientRpc]
    private void RespawnClientRpc(ulong clientId)
    {
        if (NetworkManager.Singleton.LocalClientId == clientId)
        {
            StartCoroutine(RespawnRoutine());
        }
    }

    private IEnumerator RespawnRoutine()
    {
        isDead = false;
        currentRespawnTimer = 0f;

        SingleplayerCharacterCleaner cleaner = FindFirstObjectByType<SingleplayerCharacterCleaner>();
        Vector3 spawnPos = Vector3.zero;
        Quaternion spawnRot = Quaternion.identity;

        string myTeam = GameManager.Instance != null ? GameManager.Instance.chosenBattleTeam : "red";
        if (cleaner != null)
        {
            SingleplayerCharacterCleaner.GetNextSpawnPose(cleaner, myTeam, out spawnPos, out spawnRot);
        }

        if (myPlayerInstance != null)
        {
            myPlayerInstance.transform.position = spawnPos;
            myPlayerInstance.transform.rotation = spawnRot;

            // Включаем компоненты обратно
            var comps = myPlayerInstance.GetComponentsInChildren<MonoBehaviour>(true);
            foreach (var comp in comps)
            {
                comp.enabled = true;
            }

            // Восстанавливаем здоровье через сетевой метод или сервер
            Health hComp = myPlayerInstance.GetComponent<Health>();
            if (hComp != null)
            {
                hComp.currentHealth = hComp.maxHealth;
                hComp.UpdateHealthUI();
            }
        }

        yield return null;
    }

    public void ReturnToLobby()
    {
        // Переход в лобби меню мультиплеера без отключения от NetworkManager
        SceneManager.LoadScene(lobbySceneName);
    }
}