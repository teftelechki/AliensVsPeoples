using UnityEngine;
using UnityEngine.AI;
using System.Collections;

[RequireComponent(typeof(NavMeshAgent))]
public class EnemyAI : MonoBehaviour
{
    public enum State { Patrol, Chase, Attack }
    [Header("Current State")]
    public State currentState = State.Patrol;

    [Header("Target & Detection")]
    public Transform targetTransform; 
    public Transform playerTransform { get => targetTransform; set => targetTransform = value; }
    public LayerMask lineOfSightLayers; 
    
    [Tooltip("Радиус ЗРЕНИЯ: с какого расстояния замечает цель")]
    public float sightRange = 40f; 
    
    [Tooltip("Радиус СТРЕЛЬБЫ: дистанция, с которой открывает огонь")]
    public float shootRange = 20f;

    [Tooltip("Дистанция ОСТАНОВКИ при стрельбе")]
    public float stopDistance = 8f;

    [Header("Summoner Settings")]
    public bool isSummon = false; 
    public GameObject summonPrefab; 
    public float summonLifetime = 10f; 

    [Header("Patrol / Search Settings")]
    public float patrolRadius = 15f; 
    public float searchWaitTime = 3f; 
    private float searchTimer;
    private Vector3 lastKnownTargetPos;

    [Header("Flocking / Spacing Settings")]
    [Tooltip("Радиус, на котором враги чувствуют друг друга (10-20)")]
    public float separationRadius = 15f;
    [Tooltip("Сила отталкивания от других врагов")]
    public float separationWeight = 4f;

    [Header("Extrovert Settings")]
    [Tooltip("Если true, враг игнорирует отталкивание")]
    public bool isExtrovert = false;
    [Range(0f, 1f)]
    public float extrovertChance = 0.3f; // 30% шанс

    [Header("Shooting Settings")]
    public float damage = 2f;
    public float fireRate = 1.5f; 
    
    [Tooltip("Задержка перед первым выстрелом после спавна (в секундах)")]
    public float initialFireDelay = 0.9f;

    [Range(0f, 0.1f)]
    public float spread = 0.015f; 

    public Transform firePoint;
    public GameObject impactEffect;

    private NavMeshAgent agent;
    private float nextFireTime;
    private Collider targetCollider;
    private Health healthScript;

    public float SpawnChance = 0.35f;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.updateRotation = false; 
        healthScript = GetComponent<Health>();

        // Перший постріл буде доступний тільки через 0.9 сек після спавну
        nextFireTime = Time.time + initialFireDelay;

        if (isSummon)
        {
            StartCoroutine(SummonLifetimeRoutine());
            FindNearestEnemyTarget();
        }
        else
        {
            FindNearestPlayerTarget();
        }

        SetRandomPatrolDestination();
    }

    public void InitializeExtrovert(float chance)
    {
        isExtrovert = Random.value <= chance;
    }

    void FindNearestPlayerTarget()
    {
        if (isSummon) return;

        RigidbodyPlayer[] players = FindObjectsByType<RigidbodyPlayer>(FindObjectsSortMode.None);
        if (players.Length == 0) return;

        float shortestDistance = Mathf.Infinity;
        Transform nearestPlayer = null;

        foreach (var player in players)
        {
            if (player == null || !player.gameObject.activeInHierarchy) continue;

            float distanceToPlayer = Vector3.Distance(transform.position, player.transform.position);
            if (distanceToPlayer < shortestDistance)
            {
                shortestDistance = distanceToPlayer;
                nearestPlayer = player.transform;
            }
        }

        if (nearestPlayer != null)
        {
            targetTransform = nearestPlayer;
            targetCollider = targetTransform.GetComponent<Collider>();
        }
    }

    void FindNearestEnemyTarget()
    {
        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");
        float shortestDistance = Mathf.Infinity;
        Transform nearestEnemy = null;

        foreach (GameObject enemy in enemies)
        {
            if (enemy == gameObject) continue; 

            float distanceToEnemy = Vector3.Distance(transform.position, enemy.transform.position);
            if (distanceToEnemy < shortestDistance)
            {
                shortestDistance = distanceToEnemy;
                nearestEnemy = enemy.transform;
            }
        }

        if (nearestEnemy != null)
        {
            targetTransform = nearestEnemy;
            targetCollider = targetTransform.GetComponent<Collider>();
        }
    }

    IEnumerator SummonLifetimeRoutine()
    {
        yield return new WaitForSeconds(summonLifetime);
        
        if (healthScript != null)
        {
            healthScript.TakeDamage(9999f); 
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Update()
    {
        if (isSummon)
        {
            if (targetTransform == null || !targetTransform.gameObject.activeInHierarchy)
            {
                FindNearestEnemyTarget();
            }
        }
        else
        {
            if (currentState == State.Patrol)
            {
                FindNearestPlayerTarget();
            }
        }

        if (targetTransform == null) return;

        float distanceToTarget = Vector3.Distance(transform.position, targetTransform.position);
        bool canSee = CanSeeTarget();

        if (distanceToTarget <= sightRange && canSee)
        {
            lastKnownTargetPos = targetTransform.position;

            if (distanceToTarget <= shootRange)
            {
                currentState = State.Attack;
            }
            else
            {
                currentState = State.Chase;
            }
        }
        else if (currentState == State.Attack || currentState == State.Chase)
        {
            currentState = State.Chase;
            
            if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance)
            {
                searchTimer += Time.deltaTime;
                if (searchTimer >= searchWaitTime)
                {
                    searchTimer = 0f;
                    currentState = State.Patrol;
                    SetRandomPatrolDestination();
                }
            }
        }

        switch (currentState)
        {
            case State.Patrol:
                PatrolBehavior();
                break;
            case State.Chase:
                ChaseBehavior();
                break;
            case State.Attack:
                AttackBehavior();
                break;
        }
    }

    void PatrolBehavior()
    {
        agent.isStopped = false;
        agent.speed = 3.5f; 

        if (!agent.pathPending && agent.remainingDistance <= 1f)
        {
            SetRandomPatrolDestination();
        }

        if (agent.velocity.sqrMagnitude > 0.1f)
        {
            RotateTowards(agent.velocity);
        }
    }

    void ChaseBehavior()
    {
        agent.isStopped = false;
        agent.speed = 6f; 

        Vector3 modifiedDestination = GetFlockedDestination(lastKnownTargetPos);
        agent.SetDestination(modifiedDestination);

        if (agent.velocity.sqrMagnitude > 0.1f)
        {
            RotateTowards(agent.velocity);
        }
    }

    void AttackBehavior()
    {
        float dist = Vector3.Distance(transform.position, targetTransform.position);

        Vector3 targetDestination = GetFlockedDestination(targetTransform.position);
        float distToDestination = Vector3.Distance(transform.position, targetDestination);

        if (dist <= stopDistance && distToDestination < 1.5f)
        {
            agent.isStopped = true;
        }
        else
        {
            agent.isStopped = false;
            agent.speed = 4.5f; 
            agent.SetDestination(targetDestination);
        }

        LookAtTarget();

        if (Time.time >= nextFireTime)
        {
            nextFireTime = Time.time + (1f / fireRate);
            Shoot();
        }
    }

    Vector3 GetFlockedDestination(Vector3 baseTargetPos)
    {
        if (isExtrovert) return baseTargetPos;

        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");
        Vector3 separationSum = Vector3.zero;
        int neighborCount = 0;

        foreach (var enemy in enemies)
        {
            if (enemy == gameObject) continue;

            EnemyAI otherAi = enemy.GetComponent<EnemyAI>();
            if (otherAi != null && otherAi.isExtrovert) continue;

            float dist = Vector3.Distance(transform.position, enemy.transform.position);

            if (dist < separationRadius && dist > 0.01f)
            {
                Vector3 awayDir = (transform.position - enemy.transform.position).normalized;

                // М'який спад сили за квадратичною кривою
                float normalizedDist = dist / separationRadius;
                float strength = Mathf.Pow(1f - normalizedDist, 2f);

                // Закручування вектора по дузі (касательна)
                Vector3 tangentDir = Vector3.Cross(awayDir, Vector3.up);
                float sideSign = (GetInstanceID() % 2 == 0) ? 1f : -1f;

                Vector3 curvedAwayDir = Vector3.Lerp(awayDir, tangentDir * sideSign, 0.35f).normalized;

                separationSum += curvedAwayDir * strength;
                neighborCount++;
            }
        }

        if (neighborCount > 0)
        {
            Vector3 avgSeparation = separationSum / neighborCount;
            avgSeparation.y = 0;

            Vector3 offset = avgSeparation * separationWeight * 2.5f;
            Vector3 finalPoint = Vector3.Lerp(baseTargetPos, transform.position + offset, 0.4f);

            if (NavMesh.SamplePosition(finalPoint, out NavMeshHit hit, separationRadius, NavMesh.AllAreas))
            {
                return hit.position;
            }
        }

        return baseTargetPos;
    }

    void SetRandomPatrolDestination()
    {
        Vector2 randomCircle = Random.insideUnitCircle * patrolRadius;
        Vector3 targetPos = new Vector3(transform.position.x + randomCircle.x, transform.position.y, transform.position.z + randomCircle.y);

        if (NavMesh.SamplePosition(targetPos, out NavMeshHit hit, patrolRadius, NavMesh.AllAreas))
        {
            agent.SetDestination(hit.position);
        }
    }

    bool CanSeeTarget()
    {
        Vector3 origin = firePoint != null ? firePoint.position : transform.position + Vector3.up * 1.5f;
        Vector3 targetPoint = GetTargetAimPoint();
        Vector3 dirToTarget = (targetPoint - origin).normalized;

        float dist = Vector3.Distance(origin, targetPoint);

        if (Physics.Raycast(origin, dirToTarget, out RaycastHit hit, dist, lineOfSightLayers))
        {
            if (hit.transform == targetTransform || hit.transform.GetComponentInParent<RigidbodyPlayer>() != null || hit.transform.CompareTag("Enemy"))
            {
                return true;
            }
        }
        return false;
    }

    void LookAtTarget()
    {
        if (targetTransform == null) return;
        Vector3 direction = (targetTransform.position - transform.position).normalized;
        direction.y = 0; 
        if (direction != Vector3.zero)
        {
            Quaternion lookRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, lookRotation, Time.deltaTime * 15f);
        }
    }

    void RotateTowards(Vector3 direction)
    {
        direction.y = 0;
        if (direction != Vector3.zero)
        {
            Quaternion lookRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, lookRotation, Time.deltaTime * 10f);
        }
    }

    Vector3 GetTargetAimPoint()
    {
        if (targetCollider != null)
        {
            return targetCollider.bounds.center;
        }
        return targetTransform.position + Vector3.up * 1f;
    }

    void Shoot()
    {
        if (targetTransform == null) return;

        Vector3 origin = firePoint != null ? firePoint.position : transform.position + Vector3.up * 1.5f;
        Vector3 targetPoint = GetTargetAimPoint();
        
        Vector3 shootDir = (targetPoint - origin).normalized;
        shootDir += Random.insideUnitSphere * spread;
        shootDir.Normalize();

        if (Physics.Raycast(origin, shootDir, out RaycastHit hit, shootRange * 1.5f))
        {
            Health targetHealth = hit.transform.GetComponentInParent<Health>();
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

    public void OnEnemyDeath()
    {
        if (GameManager.Instance != null && GameManager.Instance.chosenClass == "summoner")
        {
            if (Random.value <= SpawnChance)
            {
                if (summonPrefab != null)
                {
                    GameObject spawnedMinion = Instantiate(summonPrefab, transform.position, transform.rotation);
                    EnemyAI minionAi = spawnedMinion.GetComponent<EnemyAI>();
                    if (minionAi != null)
                    {
                        minionAi.isSummon = true;
                        minionAi.InitializeExtrovert(0.3f);
                    }
                }
            }
        }
    }
}