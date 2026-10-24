using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Unity.Netcode;

public class EnemySpawner : NetworkBehaviour
{
    [Serializable]
    public struct DifficultyTierPrefabs
    {
        public GameObject tier1EnemyPrefab; // До Phase1Kills убийств
        public GameObject tier2EnemyPrefab; // От Phase1Kills до Phase2Kills убийств
        public GameObject tier3EnemyPrefab; // После Phase2Kills убийств
    }

    [Header("Префабы для сложностей")]
    public DifficultyTierPrefabs easyEnemies;
    public DifficultyTierPrefabs normalEnemies;
    public DifficultyTierPrefabs hardEnemies;
    public DifficultyTierPrefabs extremeEnemies;

    [Header("Префаб для Impossible")]
    public GameObject impossibleEnemyPrefab; 

    [Header("Настройки спавна")]
    public float spawnRadius = 40f;
    public float minSpawnRadius = 15f;
    public float spawnInterval = 10f;
    public int maxEnemies = 10;

    public int NeedKills = 100;

    public int Phase1Kills = 10;
    public int Phase2Kills = 80;

    [Header("Настройки сцены победы")]
    public string nextSceneName = "WinScene";

    private float countdown;
    
    [SerializeField] private List<Transform> activePlayers = new List<Transform>();

    private bool IsServerOrOffline()
    {
        // Если сеть не запущена или оффлайн — считаем себя хостом/сервером
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening)
            return true;

        return IsServer;
    }

    private void Start()
    {
        // Инициализация для оффлайн/синглплеер режима
        if (!IsServerOrOffline())
        {
            enabled = false;
            return;
        }

        countdown = spawnInterval;
        RefreshPlayerList();
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        if (!IsServer)
        {
            enabled = false;
            return;
        }

        countdown = spawnInterval;
        RefreshPlayerList();
    }

    void Update()
    {
        if (!IsServerOrOffline()) return;

        // Проверка условия победы
        if (Health.totalKills >= NeedKills)
        {
            LoadNextScene();
            enabled = false;
            return;
        }

        RefreshPlayerList();

        if (activePlayers.Count == 0) return;

        countdown -= Time.deltaTime;
        if (countdown <= 0f)
        {
            TrySpawnEnemy();
            countdown = spawnInterval;
        }
    }

    void RefreshPlayerList()
    {
        activePlayers.Clear();

        // 1. Поиск игроков по скрипту RigidbodyPlayer
        RigidbodyPlayer[] players = FindObjectsByType<RigidbodyPlayer>(FindObjectsSortMode.None);
        foreach (var player in players)
        {
            if (player != null && player.gameObject.activeInHierarchy)
            {
                // Проверяем, жив ли игрок (если есть компонент Health)
                Health hp = player.GetComponent<Health>();
                if (hp == null || hp.currentHealth > 0)
                {
                    if (!activePlayers.Contains(player.transform))
                    {
                        activePlayers.Add(player.transform);
                    }
                }
            }
        }

        // 2. Дополнительный поиск по тегам (для мультиплеера или специальных фракций)
        AddPlayersByTag("people", activePlayers);
        AddPlayersByTag("alien", activePlayers);
        AddPlayersByTag("Player", activePlayers);
    }

    void AddPlayersByTag(string tag, List<Transform> list)
    {
        try
        {
            GameObject[] foundObjects = GameObject.FindGameObjectsWithTag(tag);
            foreach (GameObject obj in foundObjects)
            {
                if (obj != null && obj.activeInHierarchy)
                {
                    Health hp = obj.GetComponent<Health>();
                    if (hp == null || hp.currentHealth > 0)
                    {
                        if (!list.Contains(obj.transform))
                        {
                            list.Add(obj.transform);
                        }
                    }
                }
            }
        }
        catch (Exception) { }
    }

    void TrySpawnEnemy()
    {
        if (!IsServerOrOffline()) return;

        // Проверка лимита врагов на сцене
        if (FindObjectsByType<EnemyAI>(FindObjectsSortMode.None).Length >= maxEnemies) return;

        RefreshPlayerList();
        if (activePlayers.Count == 0) return;

        // КАЖДЫЙ раз выбираем случайного игрока из списка активных
        Transform targetPlayer = activePlayers[UnityEngine.Random.Range(0, activePlayers.Count)];
        if (targetPlayer == null) return;

        GameObject selectedPrefab = GetEnemyPrefabByDifficultyAndKills(Health.totalKills);
        if (selectedPrefab == null) return;

        // Позиция для спавна относительно случайного выбранного игрока
        Vector2 randomCircle = UnityEngine.Random.insideUnitCircle.normalized * UnityEngine.Random.Range(minSpawnRadius, spawnRadius);
        Vector3 randomPos = new Vector3(
            targetPlayer.position.x + randomCircle.x,
            targetPlayer.position.y + 10f,
            targetPlayer.position.z + randomCircle.y
        );

        // Замени этот кусок в методе TrySpawnEnemy у себя в EnemySpawner:

        if (Physics.Raycast(randomPos, Vector3.down, out RaycastHit hit, 30f))
        {
            if (NavMesh.SamplePosition(hit.point, out NavMeshHit navHit, 5f, NavMesh.AllAreas))
            {
                GameObject enemy = Instantiate(selectedPrefab, navHit.position, Quaternion.identity);

                // Если играем по сети — спавним объект для всех клиентов
                if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening && IsServer)
                {
                    if (enemy.TryGetComponent<NetworkObject>(out var netObj))
                    {
                        netObj.Spawn(true);
                    }
                }

                // Настраиваем врага
                EnemyAI enemyAI = enemy.GetComponent<EnemyAI>();
                if (enemyAI != null)
                {
                    enemyAI.playerTransform = targetPlayer;
                    // 30% шанс стать экстравертом (не отталкиваться и не сдвигать других)
                    enemyAI.InitializeExtrovert(0.3f);
                }
            }
        }
    }

    GameObject GetEnemyPrefabByDifficultyAndKills(int kills)
    {
        GameDifficulty difficulty = GameDifficulty.Normal;

        if (DifficultyManager.Instance != null)
        {
            difficulty = DifficultyManager.Instance.currentDifficulty;
        }

        if (difficulty == GameDifficulty.Impossible)
        {
            return impossibleEnemyPrefab;
        }

        DifficultyTierPrefabs activeTier;
        switch (difficulty)
        {
            case GameDifficulty.Easy: activeTier = easyEnemies; break;
            case GameDifficulty.Normal: activeTier = normalEnemies; break;
            case GameDifficulty.Hard: activeTier = hardEnemies; break;
            case GameDifficulty.Extreme: activeTier = extremeEnemies; break;
            default: activeTier = normalEnemies; break;
        }

        if (kills < Phase1Kills) return activeTier.tier1EnemyPrefab;
        else if (kills < Phase2Kills) return activeTier.tier2EnemyPrefab;
        else return activeTier.tier3EnemyPrefab;
    }

    void LoadNextScene()
    {
        if (!IsServerOrOffline()) return;

        Debug.Log("Достигнуты победные убийства! Загрузка следующей сцены...");

        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
        {
            NetworkManager.Singleton.SceneManager.LoadScene(nextSceneName, LoadSceneMode.Single);
        }
        else
        {
            SceneManager.LoadScene(nextSceneName);
        }
    }
}