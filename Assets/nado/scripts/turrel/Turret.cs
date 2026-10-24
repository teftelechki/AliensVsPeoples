using UnityEngine;
using Unity.Netcode;
using Unity.Collections;

public class Turret : MonoBehaviour
{
    public enum TurretMode
    {
        Standart,
        BattleMode
    }

    [Header("Режим работы турели")]
    public TurretMode turretMode = TurretMode.Standart;

    [Header("Команда владельца")]
    public string singlePlayerTeam = "people"; // Для одиночного режима (если "none", то стреляет во всех в BattleMode)
    private NetworkVariable<FixedString32Bytes> ownerTeam = new NetworkVariable<FixedString32Bytes>(
        (FixedString32Bytes)"people", 
        NetworkVariableReadPermission.Everyone, 
        NetworkVariableWritePermission.Server
    );

    [Header("Части турели")]
    public Transform turretHead;      
    public Transform firePoint;       
    public GameObject impactEffect;   

    [Header("Текущие Характеристики")]
    public float damage = 1f;
    public float fireRate = 0.25f; 
    public float range = 10f;

    [Header("Слои видимости")]
    public LayerMask lineOfSightLayers; 

    private Transform targetEnemy;
    private Collider targetCollider;
    private float fireTimer = 0f;

    private bool IsServer()
    {
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening)
            return true;
        return NetworkManager.Singleton.IsServer;
    }

    void Start()
    {
        if (TurretSaveData.Instance != null)
        {
            var stats = TurretSaveData.Instance.GetCurrentStats();
            damage = stats.damage;
            fireRate = stats.fireRate;
            range = stats.range;
        }

        if (IsServer())
        {
            InvokeRepeating(nameof(UpdateTarget), 0f, 0.2f);
        }
    }

    public void SetOwnerTeam(string team)
    {
        if (IsServer())
        {
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
            {
                ownerTeam.Value = (FixedString32Bytes)team;
            }
            else
            {
                singlePlayerTeam = team;
            }
        }
    }

    string GetCurrentTeamString()
    {
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
        {
            return ownerTeam.Value.ToString();
        }
        return singlePlayerTeam;
    }

    void UpdateTarget()
    {
        if (!IsServer()) return;

        Collider[] collidersInArea = Physics.OverlapSphere(transform.position, range);
        float shortestDistance = Mathf.Infinity;
        GameObject nearestEnemy = null;

        foreach (Collider col in collidersInArea)
        {
            GameObject obj = col.gameObject;

            if (IsTargetEnemy(obj))
            {
                float distanceToEnemy = Vector3.Distance(transform.position, obj.transform.position);
                if (distanceToEnemy < shortestDistance)
                {
                    shortestDistance = distanceToEnemy;
                    nearestEnemy = obj;
                }
            }
        }

        if (nearestEnemy != null)
        {
            targetEnemy = nearestEnemy.transform;
            targetCollider = targetEnemy.GetComponent(typeof(Collider)) as Collider;
        }
        else
        {
            targetEnemy = null;
            targetCollider = null;
        }
    }

    bool IsTargetEnemy(GameObject obj)
    {
        if (obj.CompareTag("Enemy"))
            return true;

        string currentTeam = GetCurrentTeamString();

        // Логика зависит от выбранного режима турели
        if (turretMode == TurretMode.BattleMode)
        {
            // Если команда турели "none", она атакует абсолютно всех игроков в боевом режиме
            if (currentTeam == "none")
            {
                TeamAssigner anyTargetTeam = obj.GetComponentInParent<TeamAssigner>();
                if (anyTargetTeam != null)
                {
                    return true; // Стреляет и по red, и по blue
                }
            }

            // Ищем TeamAssigner на объекте или его родителях, чтобы узнать его боевую команду (red/blue)
            TeamAssigner targetTeamAssigner = obj.GetComponentInParent<TeamAssigner>();
            if (targetTeamAssigner != null)
            {
                string enemyBattleTeam = targetTeamAssigner.currentBattleTeam.Value.ToString();
                
                // Если турель Red, то атакует Blue. Если турель Blue, то атакует Red.
                if (currentTeam == "red" && enemyBattleTeam == "blue") return true;
                if (currentTeam == "blue" && enemyBattleTeam == "red") return true;
            }
            return false;
        }
        else
        {
            // Стандартный режим (по расам people / alien) — работает как раньше
            if (currentTeam == "none")
            {
                if (obj.CompareTag("people") || obj.CompareTag("alien"))
                    return true;
            }
            else if (currentTeam == "people")
            {
                if (obj.CompareTag("alien"))
                    return true;
            }
            else if (currentTeam == "alien")
            {
                if (obj.CompareTag("people"))
                    return true;
            }
        }

        return false;
    }

    void Update()
    {
        if (!IsServer() || targetEnemy == null || !targetEnemy.gameObject.activeInHierarchy) return;

        Vector3 dir = targetEnemy.position - transform.position;
        dir.y = 0;
        if (turretHead != null && dir != Vector3.zero)
        {
            Quaternion lookRotation = Quaternion.LookRotation(dir);
            turretHead.rotation = Quaternion.Slerp(turretHead.rotation, lookRotation, Time.deltaTime * 15f);
        }

        fireTimer += Time.deltaTime;
        if (fireTimer >= 1f / fireRate)
        {
            if (CanSeeTarget())
            {
                Shoot();
                fireTimer = 0f;
            }
        }
    }

    bool CanSeeTarget()
    {
        Vector3 origin = firePoint != null ? firePoint.position : transform.position + Vector3.up * 1f;
        Vector3 targetPoint = targetCollider != null ? targetCollider.bounds.center : targetEnemy.position + Vector3.up * 1f;
        Vector3 dirToTarget = (targetPoint - origin).normalized;
        float dist = Vector3.Distance(origin, targetPoint);

        if (Physics.Raycast(origin, dirToTarget, out RaycastHit hit, dist, lineOfSightLayers))
        {
            if (hit.transform == targetEnemy || IsTargetEnemy(hit.transform.gameObject))
            {
                return true;
            }
        }
        return false;
    }

    void Shoot()
    {
        Vector3 origin = firePoint != null ? firePoint.position : transform.position + Vector3.up * 1f;
        Vector3 targetPoint = targetCollider != null ? targetCollider.bounds.center : targetEnemy.position + Vector3.up * 1f;
        Vector3 shootDir = (targetPoint - origin).normalized;

        if (Physics.Raycast(origin, shootDir, out RaycastHit hit, range))
        {
            Health targetHealth = hit.transform.GetComponentInParent(typeof(Health)) as Health;
            if (targetHealth != null)
            {
                targetHealth.TakeDamage(damage);
            }

            if (impactEffect != null)
            {
                Destroy(Instantiate(impactEffect, hit.point, Quaternion.LookRotation(hit.normal)), 2f);
            }
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, range);
    }
}