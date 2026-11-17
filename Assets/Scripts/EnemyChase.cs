//using System.Diagnostics;
//using System;
using UnityEngine;
using UnityEngine.AI;

public class EnemyChase : MonoBehaviour
{
    [Header("Ссылки")]
    public Transform player;

    [Header("Настройки патруля")]
    public float patrolRadius = 10f;       // Радиус патрулирования вокруг стартовой точки
    public float waitTimeAtPoint = 2f;     // Время ожидания на точке патруля (в секундах)

    [Header("Настройки зрения и погони")]
    public float sightRange = 15f;         // Максимальная дистанция, на которой враг замечает игрока
    public float loseRange = 20f;          // Дистанция, на которой враг теряет игрока (должна быть > sightRange)
    public LayerMask obstacleMask;         // Слои, которые блокируют обзор (Стены, Двери)

    private NavMeshAgent agent;
    private Animator animator;

    // Внутренние переменные
    private Vector3 startPosition;
    private bool isChasing = false;
    private float waitTimer = 0f;

    // Состояния врага
    private enum EnemyState { Patrolling, Waiting, Chasing }
    private EnemyState currentState = EnemyState.Patrolling;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();

        // Запоминаем точку, где враг появился (центр патруля)
        startPosition = transform.position;
    }

    void Update()
    {
        // 1. Проверяем, видим ли мы игрока
        bool canSeePlayer = CanSeePlayer();

        // 2. Логика переключения состояний
        if (canSeePlayer && !isChasing)
        {
            // Заметили игрока!
            isChasing = true;
            currentState = EnemyState.Chasing;
            Debug.Log("Враг заметил игрока!");
        }
        else if (isChasing && !canSeePlayer && Vector3.Distance(transform.position, player.position) > loseRange)
        {
            // Потеряли игрока из виду и он убежал далеко
            isChasing = false;
            currentState = EnemyState.Patrolling;
            Debug.Log("Враг потерял игрока.");
            // Возвращаемся к точке старта для дальнейшего патруля
            startPosition = transform.position;
        }

        // 3. Выполнение действий в зависимости от состояния
        switch (currentState)
        {
            case EnemyState.Chasing:
                ChasePlayer();
                break;
            case EnemyState.Patrolling:
                Patrol();
                break;
            case EnemyState.Waiting:
                WaitAtPoint();
                break;
        }

        // 4. Управление анимацией
        UpdateAnimation();
    }

    // --- ЛОГИКА ПАТРУЛИРОВАНИЯ ---
    void Patrol()
    {
        // Если враг достиг точки назначения
        if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance)
        {
            currentState = EnemyState.Waiting;
            waitTimer = waitTimeAtPoint;
        }
    }

    void WaitAtPoint()
    {
        waitTimer -= Time.deltaTime;
        if (waitTimer <= 0f)
        {
            // Выбираем новую случайную точку в радиусе
            Vector3 randomDirection = Random.insideUnitSphere * patrolRadius;
            randomDirection += startPosition;

            NavMeshHit hit;
            // Проверяем, что точка находится на NavMesh (чтобы враг не пытался идти сквозь стены)
            if (NavMesh.SamplePosition(randomDirection, out hit, patrolRadius, 1))
            {
                agent.SetDestination(hit.position);
            }

            currentState = EnemyState.Patrolling;
        }
    }

    // --- ЛОГИКА ПОГОНИ ---
    void ChasePlayer()
    {
        if (player != null)
        {
            agent.SetDestination(player.position);
        }
    }

    // --- ПРОВЕРКА ЗРЕНИЯ ---
    bool CanSeePlayer()
    {
        if (player == null) return false;

        // 1. Проверяем дистанцию
        float distanceToPlayer = Vector3.Distance(transform.position, player.position);
        if (distanceToPlayer > sightRange)
        {
            return false; // Слишком далеко
        }

        // 2. Проверяем угол обзора (чтобы враг не видел затылком)
        Vector3 directionToPlayer = (player.position - transform.position).normalized;
        float angle = Vector3.Angle(transform.forward, directionToPlayer);
        if (angle > 60f) // Например, угол обзора 120 градусов (60 в каждую сторону)
        {
            return false;
        }

        // 3. Проверяем препятствия (Raycast)
        // Если луч долетает до игрока и не врезается в стену - видим
        if (Physics.Raycast(transform.position + Vector3.up * 1.5f, directionToPlayer, out RaycastHit hit, sightRange, obstacleMask))
        {
            // Если попали в игрока (или его дочерние объекты)
            if (hit.collider.CompareTag("Player") || hit.collider.transform.IsChildOf(player))
            {
                return true;
            }
            return false; // Попали в стену - не видим
        }

        // Если луч не попал ни в стену, ни в игрока (например, игрок в другой коллизии), 
        // но дистанция и угол соблюдены - считаем, что видим (для простоты)
        return true;
    }

    // --- АНИМАЦИЯ ---
    void UpdateAnimation()
    {
        if (animator != null && agent != null)
        {
            // Если враг движется (скорость больше нуля)
            if (agent.velocity.magnitude > 0.1f)
            {
                animator.SetBool("isWalking", true);
            }
            else
            {
                animator.SetBool("isWalking", false);
            }

            // Опционально: можно добавить bool "isChasing" для анимации бега/атаки
            // animator.SetBool("isChasing", isChasing);
        }
    }
}