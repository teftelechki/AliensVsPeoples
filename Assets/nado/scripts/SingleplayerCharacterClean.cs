using UnityEngine;
using System.Collections.Generic;
using Unity.Netcode;

public class SingleplayerCharacterCleaner : MonoBehaviour
{
    public enum SpawnMode
    {
        Default,
        Battle
    }

    [Header("Spawn Mode")]
    [Tooltip("Default — обычный режим (общие спавны). Battle — командный режим (Red/Blue спавны).")]
    public SpawnMode spawnMode = SpawnMode.Default;

    [Header("Singleplayer Settings")]
    [Tooltip("Перетащи сюда объект самого первого игрока для одиночного режима (оставляем жить в сингле, удаляем в мультиплеере)")]
    public GameObject singleplayerDummyCharacter;

    [Header("Multiplayer Spawn Settings (Default Mode)")]
    [Tooltip("Общий массив спавнпоинтов для режима Default")]
    public Transform[] multiplayerSpawnPoints;

    [Header("Team Spawn Settings (Battle Mode)")]
    [Tooltip("Массив спавнпоинтов для Red команды")]
    public Transform[] redSpawnPoints;
    [Tooltip("Массив спавнпоинтов для Blue команды")]
    public Transform[] blueSpawnPoints;

    [Tooltip("Как выбирать спавнпоинт: по порядку (индекс) или случайно")]
    public bool randomSpawnPoint = false;

    private static HashSet<Transform> usedDefaultSpawns = new HashSet<Transform>();
    private static HashSet<Transform> usedRedSpawns = new HashSet<Transform>();
    private static HashSet<Transform> usedBlueSpawns = new HashSet<Transform>();

    private void Awake()
    {
        if (NetworkManager.Singleton != null && (NetworkManager.Singleton.IsServer || NetworkManager.Singleton.IsClient))
        {
            Debug.Log("[Cleaner] Multiplayer detected. Destroying local singleplayer dummy.");
            
            if (singleplayerDummyCharacter != null)
            {
                Destroy(singleplayerDummyCharacter);
            }
            else
            {
                Destroy(gameObject);
            }
        }
        else
        {
            Debug.Log("[Cleaner] Singleplayer mode. Keeping local dummy character.");
        }
    }

    public static bool GetNextSpawnPose(SingleplayerCharacterCleaner cleanerInstance, string playerTeam, out Vector3 position, out Quaternion rotation)
    {
        position = Vector3.zero;
        rotation = Quaternion.identity;

        if (cleanerInstance == null) return false;

        playerTeam = string.IsNullOrEmpty(playerTeam) ? "red" : playerTeam.ToLower().Trim();

        if (cleanerInstance.spawnMode == SingleplayerCharacterCleaner.SpawnMode.Battle)
        {
            Transform[] targetPool = (playerTeam == "blue") ? cleanerInstance.blueSpawnPoints : cleanerInstance.redSpawnPoints;
            HashSet<Transform> usedPool = (playerTeam == "blue") ? usedBlueSpawns : usedRedSpawns;

            if (targetPool == null || targetPool.Length == 0)
            {
                return GetDefaultSpawnPose(cleanerInstance, out position, out rotation);
            }

            if (usedPool.Count >= targetPool.Length)
            {
                usedPool.Clear();
            }

            List<Transform> availableSpawns = new List<Transform>();
            foreach (var t in targetPool)
            {
                if (t != null && !usedPool.Contains(t))
                {
                    availableSpawns.Add(t);
                }
            }

            if (availableSpawns.Count == 0)
            {
                foreach (var t in targetPool) if (t != null) availableSpawns.Add(t);
            }

            Transform chosenSpawn = availableSpawns[Random.Range(0, availableSpawns.Count)];
            usedPool.Add(chosenSpawn);

            position = chosenSpawn.position;
            rotation = chosenSpawn.rotation;
            return true;
        }
        else
        {
            return GetDefaultSpawnPose(cleanerInstance, out position, out rotation);
        }
    }

    private static bool GetDefaultSpawnPose(SingleplayerCharacterCleaner cleanerInstance, out Vector3 position, out Quaternion rotation)
    {
        position = Vector3.zero;
        rotation = Quaternion.identity;

        Transform[] spawnPoints = cleanerInstance.multiplayerSpawnPoints;
        if (spawnPoints == null || spawnPoints.Length == 0) return false;

        if (usedDefaultSpawns.Count >= spawnPoints.Length)
        {
            usedDefaultSpawns.Clear();
        }

        List<Transform> availableSpawns = new List<Transform>();
        foreach (var t in spawnPoints)
        {
            if (t != null && !usedDefaultSpawns.Contains(t))
            {
                availableSpawns.Add(t);
            }
        }

        if (availableSpawns.Count == 0)
        {
            foreach (var t in spawnPoints) if (t != null) availableSpawns.Add(t);
        }

        Transform chosenSpawn = availableSpawns[Random.Range(0, availableSpawns.Count)];
        usedDefaultSpawns.Add(chosenSpawn);

        position = chosenSpawn.position;
        rotation = chosenSpawn.rotation;
        return true;
    }
}