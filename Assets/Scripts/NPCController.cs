using UnityEngine;
using UnityEngine.AI;

public class MazeHunterAI : MonoBehaviour
{
    [Header("References")]
    public NavMeshAgent agent;
    public Transform player;
    public Animator animator;

    [Header("Movement Settings")]
    public float huntSpeed = 6f;              // Slightly faster than player's walk speed
    public float pathUpdateInterval = 0.2f;   // How often to recalculate path to player

    [Header("Attack Settings")]
    public float attackRange = 1f;            // Distance at which hunter catches player

    [Header("Detection Settings")]
    public float detectionRadius = 10f;       // How close player needs to be to trigger hunt
    public float losePlayerRadius = 15f;      // If player gets this far, return to patrol

    [Header("Patrol Settings")]
    public Transform[] patrolPoints;          // Optional patrol points for Idle state
    public float patrolSpeed = 3f;
    public float waypointTolerance = 1f;
    public float idleAtWaypointSeconds = 1f;


    // ===== Finite State Machine =====
    enum State { Idle, Hunt, Attack }
    State currentState;

    // Internal variables
    private float lastPathUpdate = -999f;
    private bool endedGame = false;
    private Vector3 spawnPosition;

    // Patrol state variables
    private int currentPatrolIndex = 0;
    private float idleTimer = 0f;

    void Awake()
    {
        if (!agent) agent = GetComponent<NavMeshAgent>();
        spawnPosition = transform.position;

        if (animator)
        {
            animator.applyRootMotion = false;
        }

        // Configure agent
        if (agent)
        {
            agent.speed = huntSpeed;
            agent.angularSpeed = 360f;
            agent.acceleration = 16f;
            agent.stoppingDistance = attackRange * 0.8f;
        }
    }

    void OnEnable()
    {
        // Find player if not assigned
        if (!player)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj) player = playerObj.transform;
        }

        // Initialize state machine
        currentState = State.Idle;
        endedGame = false;
        lastPathUpdate = -999f;
        currentPatrolIndex = 0;
        idleTimer = 0f;

        // Ensure agent is on NavMesh
        if (agent && !agent.isOnNavMesh)
        {
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 2f, NavMesh.AllAreas))
            {
                agent.Warp(hit.position);
            }
        }

        // Start patrolling if points exist
        if (patrolPoints != null && patrolPoints.Length > 0)
        {
            agent.speed = patrolSpeed;
            agent.SetDestination(patrolPoints[currentPatrolIndex].position);
        }
    }

    void Update()
    {
        if (endedGame)
            return;

        // FSM Update
        switch (currentState)
        {
            case State.Idle:
                TickIdle();
                break;
            case State.Hunt:
                TickHunt();
                break;
            case State.Attack:
                TickAttack();
                break;
        }

        // Update animator
        UpdateAnimator();
    }

    // ===== STATE: IDLE =====
    // Patrols between waypoints if available
    void TickIdle()
    {
        if (agent == null)
            return;

        // Always transition to Hunt when player is found
        if (player != null)
        {
            float distanceToPlayer = Vector3.Distance(transform.position, player.position);

            if (distanceToPlayer <= detectionRadius)
            {
                TransitionToHunt();
                return;
            }
        }

        // Handle patrol behavior
        if (patrolPoints == null || patrolPoints.Length == 0)
        {
            // No patrol points, just wait for player
            if (!agent.hasPath)
                agent.SetDestination(spawnPosition);
            return;
        }

        // Check if reached waypoint
        if (!agent.pathPending && agent.remainingDistance <= waypointTolerance)
        {
            idleTimer += Time.deltaTime;

            if (idleTimer >= idleAtWaypointSeconds)
            {
                // Move to next waypoint
                currentPatrolIndex = (currentPatrolIndex + 1) % patrolPoints.Length;
                agent.SetDestination(patrolPoints[currentPatrolIndex].position);
                idleTimer = 0f;
            }
        }
    }

    // ===== STATE: HUNT =====
    // Constantly chases the player
    void TickHunt()
    {
        if (player == null)
        {
            TransitionToIdle();
            return;
        }

        if (agent == null)
            return;

        // Check if close enough to attack
        float distanceToPlayer = Vector3.Distance(transform.position, player.position);

        if (distanceToPlayer > losePlayerRadius)
        {
            TransitionToIdle();
            return;
        }

        if (distanceToPlayer <= attackRange)
        {
            TransitionToAttack();
            return;
        }

        // Update path to player at intervals
        if (Time.time - lastPathUpdate >= pathUpdateInterval)
        {
            lastPathUpdate = Time.time;
            agent.isStopped = false;
            agent.SetDestination(player.position);
        }
    }

    // ===== STATE: ATTACK =====
    // Player has been caught
    void TickAttack()
    {
        if (agent)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }

        EndGame();
    }

    // ===== STATE TRANSITIONS =====
    void TransitionToIdle()
    {
        currentState = State.Idle;
        currentPatrolIndex = 0;
        idleTimer = 0f;

        if (agent)
        {
            agent.speed = patrolSpeed;
            agent.isStopped = false;

            if (patrolPoints != null && patrolPoints.Length > 0)
                agent.SetDestination(patrolPoints[currentPatrolIndex].position);
        }

        Debug.Log("Hunter: Idle");
    }

    void TransitionToHunt()
    {
        currentState = State.Hunt;
        lastPathUpdate = -999f;

        if (agent)
        {
            agent.speed = huntSpeed;
            agent.isStopped = false;
        }

        Debug.Log("Hunter: Hunting Player!");
    }

    void TransitionToAttack()
    {
        currentState = State.Attack;
        Debug.Log("Hunter: Attack!");
    }

    // ===== HELPER METHODS =====
    void UpdateAnimator()
    {
        if (animator == null || agent == null)
            return;

        float speed = agent.velocity.magnitude;

        // Set common animator parameters
        if (animator.parameters.Length > 0)
        {
            animator.SetFloat("Speed", speed);
            animator.SetFloat("Velocity", speed);
            animator.SetBool("IsMoving", speed > 0.1f);
            animator.SetBool("IsWalking", speed > 0.1f);
            animator.SetBool("IsRunning", currentState == State.Hunt);
        }
    }

    void EndGame()
    {
        if (endedGame)
            return;

        endedGame = true;

        Debug.Log("Player caught by Hunter!");

        // Try to end the game via GameManager
        var gameManager = FindObjectOfType<GameManager>();
        if (gameManager != null)
        {
            gameManager.LoseGame();
        }
        else
        {
            Debug.LogWarning("No GameManager found! Create a GameManager script with EndGame() method.");
        }

        enabled = false;
    }

    // ===== GIZMOS =====
    void OnDrawGizmosSelected()
    {
        // Draw attack range
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);

        // Draw line to player if hunting
        if (player != null && currentState == State.Hunt)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(transform.position, player.position);
        }

        // Draw current path
        if (agent != null && agent.hasPath)
        {
            Gizmos.color = Color.cyan;
            Vector3 previousCorner = transform.position;

            foreach (Vector3 corner in agent.path.corners)
            {
                Gizmos.DrawLine(previousCorner, corner);
                Gizmos.DrawSphere(corner, 0.1f);
                previousCorner = corner;
            }
        }

        // Draw patrol points
        if (patrolPoints != null && patrolPoints.Length > 0)
        {
            Gizmos.color = Color.green;
            for (int i = 0; i < patrolPoints.Length; i++)
            {
                if (patrolPoints[i] == null) continue;

                Gizmos.DrawSphere(patrolPoints[i].position, 0.3f);

                // Draw line to next patrol point
                int nextIndex = (i + 1) % patrolPoints.Length;
                if (patrolPoints[nextIndex] != null)
                {
                    Gizmos.DrawLine(patrolPoints[i].position, patrolPoints[nextIndex].position);
                }
            }
        }
    }
}