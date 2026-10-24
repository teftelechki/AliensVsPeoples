using UnityEngine;
using UnityEngine.AI; // Не забудь подключить пространство имен для NavMesh
using System.Collections;
using System.Collections.Generic;

[RequireComponent(typeof(Health))]
[RequireComponent(typeof(NavMeshAgent))] // Требуем НавМеш Агент
[RequireComponent(typeof(Rigidbody))]
public class BossAI : MonoBehaviour
{
    [Header("Ссылки")]
    public Transform player;
    private Health bossHealth;
    private NavMeshAgent agent; // Ссылка на компонент
    private Rigidbody bossRb; // Ссылка на наш ригидбади

    [Header("Настройки Префабов")]
    public GameObject weakEnemyPrefab;     // Слабый враг
    public GameObject strongEnemyPrefab;   // Сильный враг
    public GameObject healPrefab;          // Аптечка (для подбора игроком)
    public GameObject grenadePickupPrefab; // Граната (предмет для подбора)
    public GameObject bossGrenadePrefab;   // Взрывающаяся граната босса (ThrownGrenade)

    [Header("Скорость движения")]
    public float moveSpeed = 3.5f;

    private bool isExecutingAction = false;
    private bool isDead = false;

    // Список всех заспавненных боссом врагов
    private List<GameObject> activeSummonedEnemies = new List<GameObject>();

    void Awake()
    {
        bossHealth = GetComponent<Health>();
        agent = GetComponent<NavMeshAgent>();
        bossRb = GetComponent<Rigidbody>();

        // Настраиваем стартовые параметры физики, чтобы босс не падал сам по себе до боя
        if (bossRb != null)
        {
            bossRb.isKinematic = false; // Пока живой — управляется навмешем/скриптом, но гравитация может работать или нет, в зависимости от твоих прыжков
            bossRb.useGravity = true;   // Если надо, чтобы стоял на полу
        }
    }

    void Start()
    {
        // Настраиваем скорость агента из переменной
        agent.speed = moveSpeed;

        if (player == null)
        {
            Health[] all = FindObjectsByType<Health>(FindObjectsSortMode.None);
            foreach (var h in all)
            {
                if (h.isPlayer)
                {
                    player = h.transform;
                    break;
                }
            }
        }

        StartCoroutine(BossLogicRoutine());
    }

    IEnumerator BossLogicRoutine()
    {
        while (!isDead)
        {
            // Перерыв между атаками (2-5 секунд): следуем за игроком
            float pauseDuration = Random.Range(2f, 5f);
            float timer = 0f;

            while (timer < pauseDuration && !isExecutingAction && !isDead)
            {
                FollowPlayer();
                timer += Time.deltaTime;
                yield return null;
            }

            // ЖДЕМ: либо пока игрок убьет ВСЕХ врагов, ЛИБО пока не пройдет 10 секунд
            if (HasActiveSummonedEnemies() && !isDead)
            {
                float summonWaitTimer = 0f;
                float maxWaitTime = 10f;

                while (HasActiveSummonedEnemies() && summonWaitTimer < maxWaitTime && !isDead)
                {
                    FollowPlayer();
                    summonWaitTimer += Time.deltaTime;
                    yield return null;
                }
            }

            if (isDead) yield break;

            // Выбор фазы в зависимости от здоровья
            isExecutingAction = true;

            if (bossHealth.currentHealth > 50f)
            {
                yield return StartCoroutine(ExecutePhase1Attack());
            }
            else
            {
                yield return StartCoroutine(ExecutePhase2Attack()); 
            }

            isExecutingAction = false;
        }
    }

    void FollowPlayer()
    {
        if (player == null || agent == null || !agent.enabled) return;

        // Используем NavMesh вместо прямого изменения transform.position
        agent.SetDestination(player.position);
    }

    bool HasActiveSummonedEnemies()
    {
        activeSummonedEnemies.RemoveAll(enemy => enemy == null);
        return activeSummonedEnemies.Count > 0;
    }

    // --- Фаза 1 (100 - 30 ХП) ---
    IEnumerator ExecutePhase1Attack()
    {
        int attackChoice = Random.Range(0, 7);

        switch (attackChoice)
        {
            case 0:
                yield return StartCoroutine(DashAttack());
                break;
            case 1:
                SpawnWeakEnemies();
                break;
            case 2:
                SpawnHealItem();
                break;
            case 3:
                yield return StartCoroutine(JumpAttack());
                break;
            case 4:
                SpawnStrongEnemies();
                break;
            case 5:
                SpawnGrenadePickupItem();
                break;
            case 6:
                SpawnBossThrownGrenades();
                break;
        }

        HealBoss(10f);
        yield return new WaitForSeconds(0.5f);
    }

    // --- Фаза 2 (Меньше 30 ХП) ---
    IEnumerator ExecutePhase2Attack()
    {
        int attackChoice = Random.Range(0, 3);

        if (attackChoice == 0)
        {
            yield return StartCoroutine(JumpAttack());
            HealBoss(10f);
        }
        else if (attackChoice == 1)
        {
            SpawnStrongEnemies();
            HealBoss(10f);
        }
        else
        {
            yield return StartCoroutine(BurrowUnderground());
        }

        yield return new WaitForSeconds(0.5f);
    }

    // --- Реализация Атак ---

    // 1. Рывок на игрока (5 урона)
    IEnumerator DashAttack()
    {
        if (player == null) yield break;

        // Отключаем агент на время рывка, чтобы он не конфликтовал с телепортацией/движением
        if (agent != null) agent.enabled = false;

        Vector3 dashTarget = player.position;
        float dashSpeed = 25f;

        while (Vector3.Distance(transform.position, dashTarget) > 0.5f)
        {
            transform.position = Vector3.MoveTowards(transform.position, dashTarget, dashSpeed * Time.deltaTime);
            yield return null;
        }

        if (player != null && Vector3.Distance(transform.position, player.position) <= 2f)
        {
            Health playerH = player.GetComponent<Health>();
            if (playerH != null) playerH.TakeDamage(5f);
        }

        // Включаем агент обратно
        if (agent != null) agent.enabled = true;
    }

    // 2. Спавн 5-10 слабых врагов
    void SpawnWeakEnemies()
    {
        if (weakEnemyPrefab == null) return;

        int count = Random.Range(5, 11);
        for (int i = 0; i < count; i++)
        {
            Vector3 spawnPos = GetRandomPointInRadius(5f, 15f);
            GameObject enemy = Instantiate(weakEnemyPrefab, spawnPos, Quaternion.identity);

            Health enemyHealth = enemy.GetComponent<Health>();
            if (enemyHealth != null) enemyHealth.isBossEnemy = true;

            activeSummonedEnemies.Add(enemy);
        }
    }

    // 3. Спавн аптечки
    void SpawnHealItem()
    {
        if (healPrefab == null) return;

        Vector3 spawnPos = GetRandomPointInRadius(10f, 20f);
        spawnPos.y -= 3f;
        Instantiate(healPrefab, spawnPos, Quaternion.identity);
    }

    // 4. Спавн предмета-гранаты
    void SpawnGrenadePickupItem()
    {
        if (grenadePickupPrefab == null) return;

        Vector3 spawnPos = GetRandomPointInRadius(10f, 20f);
        spawnPos.y -= 3f;
        Instantiate(grenadePickupPrefab, spawnPos, Quaternion.identity);
    }

    // 5. Босс раскидывает гранаты
    void SpawnBossThrownGrenades()
    {
        if (bossGrenadePrefab == null) return;

        int grenadeCount = Random.Range(3, 7);
        for (int i = 0; i < grenadeCount; i++)
        {
            Vector3 spawnPos = transform.position + Vector3.up * 1.5f;
            GameObject grenade = Instantiate(bossGrenadePrefab, spawnPos, Quaternion.identity);

            Vector3 throwDirection = GetRandomPointInRadius(4f, 10f) - transform.position;
            throwDirection.y = Random.Range(3f, 6f);

            if (grenade.TryGetComponent<Rigidbody>(out var rb))
            {
                rb.AddForce(throwDirection, ForceMode.Impulse);
            }
        }
    }

    // 6. Прыжок (отключаем NavMeshAgent, чтобы босс мог взлететь в воздух)
    IEnumerator JumpAttack()
    {
        if (agent != null) agent.enabled = false;

        Vector3 startPos = transform.position;
        Vector3 peakPos = startPos + Vector3.up * 100f;

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime * 2f;
            transform.position = Vector3.Lerp(startPos, peakPos, t);
            yield return null;
        }

        if (player != null)
        {
            peakPos = new Vector3(player.position.x, peakPos.y, player.position.z);
            transform.position = peakPos;
        }

        Vector3 landPos = new Vector3(peakPos.x, startPos.y, peakPos.z);
        t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime * 3f;
            transform.position = Vector3.Lerp(peakPos, landPos, t);
            yield return null;
        }

        if (agent != null) agent.enabled = true;

        if (player != null && Vector3.Distance(transform.position, player.position) <= 5f)
        {
            Health playerH = player.GetComponent<Health>();
            if (playerH != null) playerH.TakeDamage(10f);
        }
    }

    // 7. Спавн сильных врагов
    void SpawnStrongEnemies()
    {
        if (strongEnemyPrefab == null) return;

        int count = Random.Range(2, 5);
        for (int i = 0; i < count; i++)
        {
            Vector3 spawnPos = GetRandomPointInRadius(5f, 12f);
            GameObject enemy = Instantiate(strongEnemyPrefab, spawnPos, Quaternion.identity);

            Health enemyHealth = enemy.GetComponent<Health>();
            if (enemyHealth != null) enemyHealth.isBossEnemy = true;

            activeSummonedEnemies.Add(enemy);
        }
    }

    // 8. Уход под землю (также отключаем агент)
    IEnumerator BurrowUnderground()
    {
        if (agent != null) agent.enabled = false;

        Vector3 surfacePos = transform.position;
        Vector3 undergroundPos = surfacePos + Vector3.down * 20f;

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime * 2f;
            transform.position = Vector3.Lerp(surfacePos, undergroundPos, t);
            yield return null;
        }

        yield return new WaitForSeconds(5f);
        HealBoss(20f);

        if (player != null)
        {
            undergroundPos = new Vector3(player.position.x, undergroundPos.y, player.position.z);
            surfacePos = new Vector3(player.position.x, surfacePos.y, player.position.z);
        }

        t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime * 2f;
            transform.position = Vector3.Lerp(undergroundPos, surfacePos, t);
            yield return null;
        }

        if (agent != null) agent.enabled = true;

        if (player != null && Vector3.Distance(transform.position, player.position) <= 4f)
        {
            Health playerH = player.GetComponent<Health>();
            if (playerH != null) playerH.TakeDamage(1f);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        CheckContactDamage(collision.gameObject);
    }

    private void OnTriggerEnter(Collider other)
    {
        CheckContactDamage(other.gameObject);
    }

    void CheckContactDamage(GameObject target)
    {
        if (isDead || isExecutingAction) return;

        Health targetHealth = target.GetComponent<Health>();
        if (targetHealth != null && targetHealth.isPlayer)
        {
            targetHealth.TakeDamage(7f);
        }
    }

    void HealBoss(float amount)
    {
        if (bossHealth != null)
        {
            bossHealth.Heal(amount);
        }
    }

    Vector3 GetRandomPointInRadius(float minRadius, float maxRadius)
    {
        float angle = Random.Range(0f, Mathf.PI * 2f);
        float distance = Random.Range(minRadius, maxRadius);

        Vector3 offset = new Vector3(Mathf.Cos(angle) * distance, 0f, Mathf.Sin(angle) * distance);
        return transform.position + offset;
    }

    public void DisableBoss()
    {
        isDead = true;
        StopAllCoroutines();

        if (agent != null) agent.enabled = false;

        // Фиксируем самого босса, чтобы не падал и не проваливался
        if (TryGetComponent<Rigidbody>(out var bossRb))
        {
            bossRb.linearVelocity = Vector3.zero;
            bossRb.angularVelocity = Vector3.zero;
            bossRb.isKinematic = true; // Замораживаем физику, чтобы не падал
            bossRb.useGravity = false;
        }

        // Коллайдер НЕ трогаем (не выключаем), чтобы он продолжал работать

        Health[] allHealthComponents = FindObjectsByType<Health>(FindObjectsSortMode.None);
        foreach (var h in allHealthComponents)
        {
            if (h != null && h.isBossEnemy)
            {
                MonoBehaviour[] scripts = h.GetComponents<MonoBehaviour>();
                foreach (var script in scripts)
                {
                    if (script != h)
                    {
                        script.enabled = false;
                    }
                }

                if (h.TryGetComponent<Rigidbody>(out var rb))
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.isKinematic = true;
                }
            }
        }

        this.enabled = false;
    }
}