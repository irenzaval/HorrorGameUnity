
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class EnemyChase : MonoBehaviour
{
    [Header("References")]
    public Transform player;
    public Transform eyes;

    [Header("Patrol")]
    public float patrolRadius = 10f;
    public float waitTimeAtPoint = 2f;
    public float patrolSpeed = 1.8f;

    [Header("Vision")]
    public float sightRange = 15f;
    public float fieldOfView = 120f;
    public float eyeHeight = 1.5f;
    public float playerTargetHeight = 1f;
    public LayerMask obstacleMask;

    [Header("Chase")]
    public float chaseSpeed = 4.5f;

    [Header("Search")]
    public float searchTime = 6f;
    public float searchSpeed = 2.5f;
    public float searchTurnSpeed = 90f;

    [Header("Survival")]
    public float hearingRange = 7f;
    public float catchRange = 1.25f;
    PlayerMovement playerMovement;
    HideSpot observedHideSpot;
    bool sawPlayerLastFrame;
    private NavMeshAgent agent;
    private Animator animator;

    private Vector3 startPosition;
    private Vector3 lastKnownPosition;

    private float waitTimer;
    private float searchTimer;
    private bool hasWalkingParameter;

    private enum EnemyState
    {
        Patrolling,
        Waiting,
        Chasing,
        Searching
    }

    [SerializeField]
    private EnemyState currentState;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();

        startPosition = transform.position;

        if (animator != null)
        {
            foreach (var parameter in animator.parameters)
            {
                if (parameter.name == "isWalking" &&
                    parameter.type == AnimatorControllerParameterType.Bool)
                {
                    hasWalkingParameter = true;
                    break;
                }
            }
        }

        if (!agent.isOnNavMesh)
        {
            Debug.LogError("Enemy is not on NavMesh.", this);
            enabled = false;
            return;
        }

        if (player == null)
        {
            Debug.LogError("Player is not assigned.", this);
            enabled = false;
            return;
        }

        playerMovement = player.GetComponentInParent<PlayerMovement>();
        StartPatrol();
    }

    void Update()
    {
        if (player == null || !agent.isOnNavMesh || GameplayUI.IsModal || Time.timeScale <= 0f)
            return;

        bool hidden = playerMovement != null && playerMovement.IsHidden;
        if (hidden && sawPlayerLastFrame) observedHideSpot = playerMovement.CurrentHideSpot;
        if (!hidden) observedHideSpot = null;
        bool canSeePlayer = !hidden && CanSeePlayer();
        bool heardPlayer = !hidden && playerMovement != null && playerMovement.IsSprinting &&
            Vector3.Distance(transform.position, player.position) <= hearingRange;
        bool observedHidden = hidden && observedHideSpot == playerMovement.CurrentHideSpot;
        bool close = Vector3.Distance(transform.position, player.position) <= catchRange;
        if (close && (!hidden || observedHidden) && HasClearLine() && GameplayUI.Instance != null)
        {
            agent.isStopped = true;
            GameplayUI.Instance.GameOver();
            return;
        }
        sawPlayerLastFrame = canSeePlayer;

        if (canSeePlayer)
        {
            lastKnownPosition = player.position;

            currentState = EnemyState.Chasing;
            agent.speed = chaseSpeed;
            agent.updateRotation = true;
            agent.isStopped = false;

            agent.SetDestination(lastKnownPosition);
        }
        else if (heardPlayer || observedHidden)
        {
            // Sound leads to an investigation, not continuous vision.
            Vector3 newTarget = player.position;
            if (observedHidden) newTarget = observedHideSpot.exitPoint != null ? observedHideSpot.exitPoint.position : player.position;
            if (currentState != EnemyState.Searching || (newTarget-lastKnownPosition).sqrMagnitude > 1f)
            {
                lastKnownPosition = newTarget;
                StartSearching();
            }
        }
        else if (currentState == EnemyState.Chasing)
        {
            StartSearching();
        }

        switch (currentState)
        {
            case EnemyState.Patrolling:
                Patrol();
                break;

            case EnemyState.Waiting:
                WaitAtPoint();
                break;

            case EnemyState.Chasing:
                break;

            case EnemyState.Searching:
                Search();
                break;
        }

        UpdateAnimation();
    }

    void StartPatrol()
    {
        agent.speed = patrolSpeed;
        agent.updateRotation = true;
        agent.isStopped = false;

        for (int i = 0; i < 10; i++)
        {
            Vector2 offset =
                Random.insideUnitCircle * patrolRadius;

            Vector3 point = startPosition +
                new Vector3(offset.x, 0f, offset.y);

            if (NavMesh.SamplePosition(
                point, out NavMeshHit hit,
                2f, agent.areaMask))
            {
                NavMeshPath path = new NavMeshPath();

                if (agent.CalculatePath(hit.position, path) &&
                    path.status == NavMeshPathStatus.PathComplete)
                {
                    agent.SetPath(path);
                    currentState = EnemyState.Patrolling;
                    return;
                }
            }
        }

        StartWaiting();
    }

    void Patrol()
    {
        if (HasArrived())
            StartWaiting();
    }

    void StartWaiting()
    {
        currentState = EnemyState.Waiting;
        waitTimer = waitTimeAtPoint;
        agent.isStopped = true;
    }

    void WaitAtPoint()
    {
        waitTimer -= Time.deltaTime;

        if (waitTimer <= 0f)
            StartPatrol();
    }

    void StartSearching()
    {
        currentState = EnemyState.Searching;
        searchTimer = searchTime;

        agent.speed = searchSpeed;
        agent.updateRotation = true;
        agent.isStopped = false;

        if (NavMesh.SamplePosition(
            lastKnownPosition, out NavMeshHit hit,
            2f, agent.areaMask))
        {
            agent.SetDestination(hit.position);
        }
        else
        {
            agent.ResetPath();
        }
    }

    void Search()
    {
        if (!HasArrived())
        {
            searchTimer -= Time.deltaTime;
            if (searchTimer <= -10f) { observedHideSpot = null; StartPatrol(); }
            return;
        }

        agent.isStopped = true;
        agent.updateRotation = false;

        transform.Rotate(
            Vector3.up,
            searchTurnSpeed * Time.deltaTime
        );

        searchTimer -= Time.deltaTime;

        if (searchTimer <= 0f)
        {
            observedHideSpot = null;
            StartPatrol();
        }
    }

    bool CanSeePlayer()
    {
        Vector3 origin = eyes != null
            ? eyes.position
            : transform.position + Vector3.up * eyeHeight;

        Vector3 target = player.position +
            Vector3.up * playerTargetHeight;

        Vector3 direction = target - origin;
        float distance = direction.magnitude;

        if (distance > sightRange)
            return false;

        if (distance < 0.001f)
            return true;

        float angle = Vector3.Angle(
            transform.forward, direction
        );

        if (angle > fieldOfView / 2f)
            return false;

        if (Physics.Raycast(
            origin,
            direction.normalized,
            distance,
            obstacleMask,
            QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        return true;
    }

    bool HasClearLine()
    {
        Vector3 origin = eyes != null ? eyes.position : transform.position + Vector3.up * eyeHeight;
        Vector3 delta = player.position + Vector3.up * playerTargetHeight - origin;
        return delta.sqrMagnitude < .000001f || !Physics.Raycast(origin, delta.normalized, delta.magnitude, obstacleMask, QueryTriggerInteraction.Ignore);
    }

    bool HasArrived()
    {
        return !agent.pathPending &&
            (!agent.hasPath ||
             agent.pathStatus == NavMeshPathStatus.PathInvalid ||
             agent.remainingDistance <=
             agent.stoppingDistance + 0.1f);
    }

    void UpdateAnimation()
    {
        if (animator != null && hasWalkingParameter)
        {
            animator.SetBool(
                "isWalking",
                agent.velocity.sqrMagnitude > 0.01f
            );
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, sightRange);

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(
            Application.isPlaying
                ? startPosition
                : transform.position,
            patrolRadius
        );

        if (Application.isPlaying)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(lastKnownPosition, 0.3f);
        }
    }
}
