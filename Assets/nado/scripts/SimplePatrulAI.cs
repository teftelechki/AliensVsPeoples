using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class SimplePatrolAI : MonoBehaviour
{
    [Header("Speed Settings")]
    [Tooltip("Минимальная скорость передвижения")]
    public float minSpeed = 2f;

    [Tooltip("Максимальная скорость передвижения")]
    public float maxSpeed = 5f;

    [Header("Patrol Area")]
    [Tooltip("Радиус выбора случайной точки для патрулирования")]
    public float patrolRadius = 15f;

    [Header("Pause / Wait Settings")]
    [Tooltip("Шанс сделать остановку (в процентах от 0 до 100)")]
    [Range(0, 100)]
    public float stopChance = 40f;

    [Tooltip("Минимальное время паузы при остановке")]
    public float minWaitTime = 1f;

    [Tooltip("Максимальное время паузы при остановке")]
    public float maxWaitTime = 4f;

    private NavMeshAgent agent;
    private float waitTimer;
    private bool isWaiting;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.updateRotation = false; // Сами контролируем плавный поворот

        SetNewDestinationAndSpeed();
    }

    void Update()
    {
        // Проверяем, дошел ли моб до текущей точки
        if (!agent.pathPending && agent.remainingDistance <= 1f)
        {
            if (isWaiting)
            {
                // Если сейчас стоит на паузе — отсчитываем время
                waitTimer -= Time.deltaTime;
                if (waitTimer <= 0f)
                {
                    isWaiting = false;
                    SetNewDestinationAndSpeed();
                }
            }
            else
            {
                // Пришел в точку — с вероятностью stopChance решает постоять или сразу идти дальше
                if (Random.Range(0f, 100f) <= stopChance)
                {
                    StartWaiting();
                }
                else
                {
                    SetNewDestinationAndSpeed();
                }
            }
        }

        // Плавный поворот персонажа по направлению движения (если движется)
        if (!isWaiting && agent.velocity.sqrMagnitude > 0.1f)
        {
            RotateTowards(agent.velocity);
        }
    }

    void SetNewDestinationAndSpeed()
    {
        Vector2 randomCircle = Random.insideUnitCircle * patrolRadius;
        Vector3 targetPos = new Vector3(
            transform.position.x + randomCircle.x,
            transform.position.y,
            transform.position.z + randomCircle.y
        );

        if (NavMesh.SamplePosition(targetPos, out NavMeshHit hit, patrolRadius, NavMesh.AllAreas))
        {
            // Назначаем случайную скорость в выбранных диапазонах
            agent.speed = Random.Range(minSpeed, maxSpeed);
            agent.isStopped = false;
            agent.SetDestination(hit.position);
        }
    }

    void StartWaiting()
    {
        isWaiting = true;
        agent.isStopped = true; // Останавливаем NavMeshAgent
        waitTimer = Random.Range(minWaitTime, maxWaitTime); // Случайная длительность паузы
    }

    void RotateTowards(Vector3 direction)
    {
        direction.y = 0; // Игнорируем наклон по оси Y
        if (direction != Vector3.zero)
        {
            Quaternion lookRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, lookRotation, Time.deltaTime * 8f);
        }
    }
}