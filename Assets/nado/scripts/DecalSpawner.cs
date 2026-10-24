using UnityEngine;
using Unity.Netcode;

public class DecalSpawner : NetworkBehaviour
{
    public static DecalSpawner Instance;

    [Header("Allowed Layers")]
    [Tooltip("Отметь галочками все слои, на которых ДОЛЖНЫ спавниться дырки")]
    public LayerMask validLayers;

    [Header("Decal Prefabs")]
    [Tooltip("Помести сюда префайбы с текстурами следов выстрела")]
    public GameObject[] bulletDecalPrefabs;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
            
        else
            Destroy(gameObject);
    }

    public void SpawnDecal(RaycastHit hit)
    {
        if (!IsValidHit(hit, out int prefabIndex, out Quaternion decalRotation, out Vector3 spawnPosition, out Transform hitTransform))
            return;

        // Если запущен мультиплеер, отправляем запрос серверу
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
        {
            NetworkObject hitNetObj = hitTransform.GetComponentInParent<NetworkObject>();
            NetworkObjectReference netObjRef = hitNetObj != null ? new NetworkObjectReference(hitNetObj) : default;
            
            SpawnDecalServerRpc(prefabIndex, spawnPosition, decalRotation, netObjRef);
        }
        else
        {
            // Одиночный режим
            GameObject decalInstance = Instantiate(bulletDecalPrefabs[prefabIndex], spawnPosition, decalRotation);
            
            BulletDecal decalScript = decalInstance.GetComponent<BulletDecal>();
            if (decalScript != null)
            {
                decalScript.Initialize(hitTransform);
            }
        }
    }

    private bool IsValidHit(RaycastHit hit, out int prefabIndex, out Quaternion decalRotation, out Vector3 spawnPosition, out Transform hitTransform)
    {
        prefabIndex = 0;
        decalRotation = Quaternion.identity;
        spawnPosition = Vector3.zero;
        hitTransform = hit.transform;

        if (hitTransform.CompareTag("Grass") || hitTransform.CompareTag("Enemy"))
            return false;

        Transform rootTransform = hitTransform.root;
        if (rootTransform != null && (rootTransform.CompareTag("Grass") || rootTransform.CompareTag("Enemy")))
            return false;

        if ((validLayers.value & (1 << hitTransform.gameObject.layer)) == 0)
            return false;

        if (bulletDecalPrefabs == null || bulletDecalPrefabs.Length == 0)
            return false;

        prefabIndex = Random.Range(0, bulletDecalPrefabs.Length);
        if (bulletDecalPrefabs[prefabIndex] == null) return false;

        decalRotation = Quaternion.LookRotation(hit.normal);
        spawnPosition = hit.point + hit.normal * 0.003f;
        return true;
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void SpawnDecalServerRpc(int prefabIndex, Vector3 pos, Quaternion rot, NetworkObjectReference hitObjectRef)
    {
        SpawnDecalClientRpc(prefabIndex, pos, rot, hitObjectRef);
    }

    [ClientRpc]
    private void SpawnDecalClientRpc(int prefabIndex, Vector3 pos, Quaternion rot, NetworkObjectReference hitObjectRef)
    {
        if (bulletDecalPrefabs == null || prefabIndex >= bulletDecalPrefabs.Length || bulletDecalPrefabs[prefabIndex] == null)
            return;

        // Создаем декаль в точке попадания
        GameObject decalInstance = Instantiate(bulletDecalPrefabs[prefabIndex], pos, rot);

        // Если объект сетевой, инициализируем следование через BulletDecal
        if (hitObjectRef.TryGet(out NetworkObject netObj))
        {
            BulletDecal decalScript = decalInstance.GetComponent<BulletDecal>();
            if (decalScript != null)
            {
                decalScript.Initialize(netObj.transform);
            }
        }
    }
}