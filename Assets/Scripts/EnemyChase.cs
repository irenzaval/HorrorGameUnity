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

    [Header("Closed door and return")]
    [Min(.1f)] public float doorWaitTime = 5f;
    [Min(.1f)] public float returnSpeed = 2f;
    [Min(0f)] public float homeWaitTime = 2f;

    PlayerMovement playerMovement;
    CharacterController playerController;
    HideSpot observedHideSpot;
    bool sawPlayerLastFrame;
    NavMeshAgent agent;
    Animator animator;
    Vector3 startPosition, lastKnownPosition;
    Quaternion startRotation;
    float waitTimer, searchTimer, returnRetry;
    bool hasWalkingParameter, returningHasPath;
    enum EnemyState { Patrolling, Waiting, Chasing, Searching, WaitingAtDoor, Returning }
    [SerializeField] EnemyState currentState;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();
        if (animator != null)
            foreach (var parameter in animator.parameters)
                if (parameter.name == "isWalking" && parameter.type == AnimatorControllerParameterType.Bool)
                { hasWalkingParameter = true; break; }
        if (!agent.isOnNavMesh || player == null)
        {
            Debug.LogError("Enemy requires a valid NavMesh and assigned Player.", this);
            enabled = false; return;
        }
        startPosition = agent.nextPosition;
        startRotation = transform.rotation;
        playerMovement = player.GetComponentInParent<PlayerMovement>();
        playerController = player.GetComponentInParent<CharacterController>();
        // Allow approach within catch range even if an old scene has a 2 m stopping distance.
        agent.stoppingDistance = Mathf.Min(agent.stoppingDistance, Mathf.Max(.05f, catchRange * .55f));
        StartPatrol();
    }

    void Update()
    {
        if (player == null || !agent.isOnNavMesh || GameplayUI.IsModal || Time.timeScale <= 0f) return;

        bool hidden = playerMovement != null && playerMovement.IsHidden;
        if (hidden && sawPlayerLastFrame) observedHideSpot = playerMovement.CurrentHideSpot;
        if (!hidden) observedHideSpot = null;
        bool observedHidden = hidden && observedHideSpot != null && observedHideSpot == playerMovement.CurrentHideSpot;
        Vector3 origin = eyes != null ? eyes.position : transform.position + Vector3.up * eyeHeight;
        Vector3 target = player.position + Vector3.up * playerTargetHeight;
        if (playerController != null)
        {
            // Keep the visibility ray inside the actual player capsule, below the head.
            Bounds bounds = playerController.bounds;
            target.y = Mathf.Clamp(target.y, bounds.min.y + bounds.size.y*.25f, bounds.max.y - bounds.size.y*.25f);
        }
        Vector3 direction = target - origin;
        float range = direction.magnitude;
        bool clear = TraceClear(origin, direction, out DoorController blockingDoor);
        bool canSee = !hidden && clear && range <= sightRange &&
            (range < .001f || Vector3.Angle(transform.forward,direction) <= fieldOfView*.5f);
        float distance = Vector3.Distance(transform.position, player.position);
        // Deliberately do not hear running through solid walls or closed doors.
        bool heard = !hidden && clear && playerMovement != null && playerMovement.IsSprinting && distance <= hearingRange;
        if (distance <= catchRange && clear && (!hidden || observedHidden) && GameplayUI.Instance != null)
        {
            StopAgent();
            GameplayUI.Instance.GameOver();
            UpdateAnimation();
            return;
        }
        sawPlayerLastFrame = canSee;

        if (canSee)
        {
            lastKnownPosition = player.position;
            currentState = EnemyState.Chasing;
            agent.speed = chaseSpeed;
            agent.updateRotation = true;
            agent.isStopped = false;
            agent.SetDestination(lastKnownPosition);
        }
        else if (currentState == EnemyState.WaitingAtDoor)
        {
            // A closed door breaks pursuit; wait once, never refresh the timer from sound.
            waitTimer -= Time.deltaTime;
            if (waitTimer <= 0f) StartReturning();
        }
        else if (blockingDoor != null &&
            (currentState == EnemyState.Chasing || currentState == EnemyState.Searching))
        {
            StartDoorWait();
        }
        else if (heard || (observedHidden && clear))
        {
            Vector3 point = observedHidden && observedHideSpot.exitPoint != null ?
                observedHideSpot.exitPoint.position : player.position;
            if (currentState != EnemyState.Searching || (point-lastKnownPosition).sqrMagnitude > 1f)
            {
                lastKnownPosition = point;
                StartSearching();
            }
        }
        else if (currentState == EnemyState.Chasing) StartSearching();

        switch (currentState)
        {
            case EnemyState.Patrolling:
                if (HasArrived()) StartWaiting(waitTimeAtPoint);
                break;
            case EnemyState.Waiting:
                waitTimer -= Time.deltaTime;
                if (waitTimer <= 0f) StartPatrol();
                break;
            case EnemyState.Searching:
                Search();
                break;
            case EnemyState.Returning:
                ReturnHome();
                break;
        }
        UpdateAnimation();
    }

    bool TraceClear(Vector3 origin, Vector3 direction, out DoorController blockingDoor)
    {
        blockingDoor = null;
        float distance = direction.magnitude;
        if (distance < .001f) return true;
        var hits = Physics.RaycastAll(origin,direction/distance,distance,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        float nearest = float.PositiveInfinity;
        bool blocked = false;
        foreach (var hit in hits)
        {
            var tr = hit.collider.transform;
            if (tr.IsChildOf(transform) || tr.IsChildOf(player) ||
                (playerMovement != null && tr.IsChildOf(playerMovement.transform))) continue;
            var door = hit.collider.GetComponentInParent<DoorController>();
            bool closedDoor = door != null && !door.isOpen;
            bool obstacle = (obstacleMask.value & (1 << hit.collider.gameObject.layer)) != 0;
            if ((!closedDoor && !obstacle) || hit.distance >= nearest) continue;
            nearest = hit.distance;
            blocked = true;
            blockingDoor = closedDoor ? door : null;
        }
        return !blocked;
    }

    void StopAgent()
    {
        agent.isStopped = true;
        agent.ResetPath();
    }

    void StartDoorWait()
    {
        currentState = EnemyState.WaitingAtDoor;
        waitTimer = Mathf.Max(.1f,doorWaitTime);
        observedHideSpot = null;
        StopAgent();
    }

    bool TryPath(Vector3 point, float sampleRadius)
    {
        if (!NavMesh.SamplePosition(point,out NavMeshHit hit,sampleRadius,agent.areaMask)) return false;
        var path = new NavMeshPath();
        if (!agent.CalculatePath(hit.position,path) || path.status != NavMeshPathStatus.PathComplete) return false;
        agent.updateRotation = true;
        agent.isStopped = false;
        if (agent.SetPath(path)) return true;
        StopAgent();
        return false;
    }

    void StartPatrol()
    {
        agent.speed = patrolSpeed;
        for (int i=0;i<10;i++)
        {
            Vector2 offset = Random.insideUnitCircle * patrolRadius;
            if (TryPath(startPosition+new Vector3(offset.x,0f,offset.y),2f))
            { currentState=EnemyState.Patrolling; return; }
        }
        StartWaiting(waitTimeAtPoint);
    }

    void StartWaiting(float seconds)
    {
        currentState = EnemyState.Waiting;
        waitTimer = Mathf.Max(0f,seconds);
        StopAgent();
    }

    void StartSearching()
    {
        currentState = EnemyState.Searching;
        searchTimer = Mathf.Max(.1f,searchTime);
        agent.speed = searchSpeed;
        if (!TryPath(lastKnownPosition,2f)) StopAgent();
    }

    void Search()
    {
        // Count from loss of contact, not from arrival at an unreachable destination.
        searchTimer -= Time.deltaTime;
        if (searchTimer <= 0f) { StartReturning(); return; }
        if (!HasArrived()) return;
        StopAgent();
        agent.updateRotation = false;
        transform.Rotate(Vector3.up,searchTurnSpeed*Time.deltaTime);
    }

    void StartReturning()
    {
        currentState = EnemyState.Returning;
        observedHideSpot = null;
        sawPlayerLastFrame = false;
        agent.speed = returnSpeed;
        returningHasPath = TryPath(startPosition,.5f);
        if (!returningHasPath) StopAgent();
        returnRetry = 1f;
    }

    void ReturnHome()
    {
        if (Vector3.Distance(agent.nextPosition,startPosition) <= Mathf.Max(.25f,agent.stoppingDistance+.15f))
        {
            StopAgent();
            transform.rotation = startRotation;
            StartWaiting(homeWaitTime);
            return;
        }
        if (returningHasPath && !HasArrived() && agent.pathStatus==NavMeshPathStatus.PathComplete) return;
        returnRetry -= Time.deltaTime;
        if (returnRetry > 0f) return;
        returnRetry = 1f;
        returningHasPath = TryPath(startPosition,.5f);
        if (!returningHasPath) StopAgent(); // Never teleport or walk through an inaccessible door.
    }

    bool HasArrived()
    {
        return !agent.pathPending &&
            (!agent.hasPath || agent.pathStatus == NavMeshPathStatus.PathInvalid ||
             agent.remainingDistance <= agent.stoppingDistance+.1f);
    }

    void UpdateAnimation()
    {
        if (animator != null && hasWalkingParameter)
            animator.SetBool("isWalking",!agent.isStopped && agent.velocity.sqrMagnitude>.01f);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color=Color.yellow; Gizmos.DrawWireSphere(transform.position,sightRange);
        Gizmos.color=Color.cyan; Gizmos.DrawWireSphere(Application.isPlaying?startPosition:transform.position,patrolRadius);
        if(Application.isPlaying){Gizmos.color=Color.red;Gizmos.DrawWireSphere(lastKnownPosition,.3f);}
    }
}