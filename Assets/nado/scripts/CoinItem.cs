using UnityEngine;
using Unity.Netcode;

public class CoinItem : NetworkBehaviour
{
    public int Cost = 1;
    public int CoinSpawnChance = 50;

    public override void OnNetworkSpawn()
    {
        // Если это сеть и мы не сервер — выходим. В одиночке работаем всегда.
        if (!NetUtil.IsOffline && !IsServer) return;

        int chance = Random.Range(1, 101);
        if (chance > CoinSpawnChance)
        {
            DespawnCoin();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!NetUtil.IsOffline && !IsServer) return;

        if (other.CompareTag("people") || other.CompareTag("alien"))
        {
            if (CoinManager.Instance != null)
            {
                CoinManager.Instance.AddCoins(Cost);
            }

            DespawnCoin();
        }
    }

    private void DespawnCoin()
    {
        if (NetUtil.IsOffline)
        {
            Destroy(gameObject);
        }
        else
        {
            NetworkObject netObj = GetComponent<        NetworkObject        >();
            if (netObj != null) netObj.Despawn(true);
            else Destroy(gameObject);
        }
    }
}