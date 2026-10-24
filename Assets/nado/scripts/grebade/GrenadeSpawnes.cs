using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

public class GrenadeSpawner : MonoBehaviour
{
    [Header("Prefabs")]
    public GameObject grenadePrefab; 
    public GameObject medkitPrefab;  
    public GameObject wingPrefab;    

    [Header("Settings")]
    public float spawnRadius = 100f;
    public float minSpawnRadius = 15f;

    private float countdown;
    
    // Список всех активных игроков на карте
    [SerializeField]private List<Transform> activePlayers = new List<Transform>();

    void Start()
    {
        // В мультипредере спавном предметов должен управлять исключительно сервер
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening && !NetworkManager.Singleton.IsServer)
        {
            enabled = false;
            return;
        }

        SetRandomCountdown();
        RefreshPlayerList();
    }

    void Update()
    {
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening && !NetworkManager.Singleton.IsServer) 
            return;

        RefreshPlayerList();
        if (activePlayers.Count == 0) return;

        countdown -= Time.deltaTime;
        if (countdown <= 0f)
        {
            SpawnRandomItem();
            SetRandomCountdown();
        }
    }

    void RefreshPlayerList()
    {
        activePlayers.Clear();

        bool isMultiplayer = NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening;

        if (isMultiplayer)
        {
            // Собираем всех игроков по сетевым тегам
            AddPlayersByTag("people", activePlayers);
            AddPlayersByTag("alien", activePlayers);
        }
        else
        {
            // Режим одиночной игры
            RigidbodyPlayer player = FindFirstObjectByType<RigidbodyPlayer>();
            if (player != null && player.gameObject.activeInHierarchy)
            {
                activePlayers.Add(player.transform);
            }
        }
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
                    if (!list.Contains(obj.transform))
                    {
                        list.Add(obj.transform);
                    }
                }
            }
        }
        catch (System.Exception) { }
    }

    void SetRandomCountdown()
    {
        countdown = Random.Range(15f, 45f);
    }

    void SpawnRandomItem()
    {
        RefreshPlayerList();
        if (activePlayers.Count == 0) return;

        // Выбираем случайного игрока из актуального списка
        Transform targetPlayer = activePlayers[Random.Range(0, activePlayers.Count)];
        if (targetPlayer == null) return;

        float randomValue = Random.Range(0f, 100f);
        GameObject selectedPrefab = null;

        if (randomValue <= 30f)
        {
            selectedPrefab = grenadePrefab;
        }
        else if (randomValue <= 70f)
        {
            selectedPrefab = medkitPrefab;
        }
        else
        {
            selectedPrefab = wingPrefab;
        }

        if (selectedPrefab == null) return;

        // Рассчитываем позицию спавна относительно выбранного игрока
        Vector2 randomCircle = Random.insideUnitCircle.normalized * Random.Range(minSpawnRadius, spawnRadius);
        Vector3 spawnPos = new Vector3(
            targetPlayer.position.x + randomCircle.x,
            targetPlayer.position.y + 10f,
            targetPlayer.position.z + randomCircle.y
        );

        if (Physics.Raycast(spawnPos, Vector3.down, out RaycastHit hit, 30f))
        {
            spawnPos = hit.point + Vector3.up * 0.5f;
        }

        GameObject spawnedItem = Instantiate(selectedPrefab, spawnPos, Quaternion.identity);

        // Синхронизируем появление предмета по сети для всех игроков
        bool isMultiplayer = NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening;
        if (isMultiplayer && NetworkManager.Singleton.IsServer)
        {
            NetworkObject netObj = spawnedItem.GetComponent<NetworkObject>();
            if (netObj != null)
            {
                netObj.Spawn(true);
            }
        }
    }
}