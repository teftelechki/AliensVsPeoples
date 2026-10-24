using UnityEngine;
using Unity.Netcode;

public class BuySummonOnRush : NetworkBehaviour
{
    [Header("Настройки спавна")]
    public GameObject Summon;
    public int SummonCost = 10000;

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("people") && !other.CompareTag("alien")) return;

        // Проверяем, принадлежит ли коллайдер локальному игроку
        NetworkObject playerNetObj = other.GetComponentInParent<NetworkObject>();
        bool isLocalPlayer = NetUtil.IsOffline || (playerNetObj != null && playerNetObj.IsOwner);

        if (!isLocalPlayer) return;

        // Проверяем и списываем монеты у ЛОКАЛЬНОГО игрока
        if (CoinManager.Instance != null && CoinManager.Instance.currentCoins >= SummonCost)
        {
            if (CoinManager.Instance.SpendCoins(SummonCost))
            {
                if (IsServer)
                {
                    SpawnSummonUnit();
                }
                else
                {
                    // Если мы клиент — просим сервер заспавнить юнита
                    RequestBuySummonServerRpc();
                }
                Debug.Log("Юнит куплен!");
            }
        }
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void RequestBuySummonServerRpc()
    {
        SpawnSummonUnit();
    }

    private void SpawnSummonUnit()
    {
        if (Summon == null) return;

        Vector3 spawnPosition = transform.position + new Vector3(0f, 2f, 0f);
        Quaternion spawnRotation = transform.rotation;

        GameObject spawnedUnit = Instantiate(Summon, spawnPosition, spawnRotation);

        // Синхронизируем спавн объекта по сети для всех игроков
        if (spawnedUnit.TryGetComponent<NetworkObject>(out var netObj))
        {
            netObj.Spawn();
        }

        Debug.Log("Юнит поставлен и синхронизирован по сети!");
    }
}