// Controls zombie AI movement using NavMeshAgent: chases the player or wanders slowly.
// Used on the Zombie prefab in Level01.
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class ZombieController : MonoBehaviour
{
    [SerializeField] private float detectRadius = 22f;
    [SerializeField] private float viewAngle = 360f;
    [SerializeField] private float wanderRadius = 5f;
    [SerializeField] private float wanderInterval = 4f;

    private NavMeshAgent agent;
    private Transform player;
    private Animator animator;

    private float baseSpeed;
    private float phaseOffset;
    private float shambleFrequency;
    private float wanderTimer;
    private float smoothedAnimSpeed;

    // Caches NavMeshAgent and Animator, and randomizes shambling cadence.
    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponentInChildren<Animator>();
        phaseOffset = Random.Range(0f, Mathf.PI * 2f);
        shambleFrequency = Random.Range(2.8f, 3.8f);
        wanderTimer = Random.Range(0.5f, wanderInterval);
    }

    // Saves base speed and finds the Player transform.
    private void Start()
    {
        baseSpeed = agent.speed > 0.1f ? agent.speed : 2.5f;

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            player = playerObj.transform;
        }
    }

    // Updates animation speed and either chases the player or wanders on the NavMesh.
    private void Update()
    {
        UpdateAnimatorSpeed();

        if (!agent.isOnNavMesh)
        {
            return;
        }

        if (player != null && CanSeePlayer(out float distanceToPlayer))
        {
            // Uneven shambling cadence so each zombie lurches organically
            float lurch = 0.84f + 0.22f * Mathf.Sin(Time.time * shambleFrequency + phaseOffset);
            agent.speed = baseSpeed * lurch;
            agent.SetDestination(player.position);

            if (distanceToPlayer <= agent.stoppingDistance + 0.35f)
            {
                FaceTarget(player.position);
            }
            return;
        }

        // Slow shambling wander when player is out of range
        agent.speed = baseSpeed * 0.45f;
        wanderTimer -= Time.deltaTime;
        if (wanderTimer <= 0f)
        {
            wanderTimer = wanderInterval + Random.Range(-1f, 1.5f);
            Vector3 randomDir = Random.insideUnitSphere * wanderRadius;
            randomDir.y = 0f;
            if (NavMesh.SamplePosition(transform.position + randomDir, out NavMeshHit hit, wanderRadius, NavMesh.AllAreas))
            {
                agent.SetDestination(hit.position);
            }
        }
    }

    // Checks if the player is within detectRadius and the zombie's field of view.
    private bool CanSeePlayer(out float distance)
    {
        Vector3 toPlayer = player.position - transform.position;
        distance = toPlayer.magnitude;
        if (distance > detectRadius)
        {
            return false;
        }

        Vector3 dirToPlayer = distance > 0.001f ? toPlayer / distance : transform.forward;
        float dot = Vector3.Dot(transform.forward, dirToPlayer);
        float cosHalfAngle = Mathf.Cos((viewAngle * 0.5f) * Mathf.Deg2Rad);
        return dot >= cosHalfAngle;
    }

    // Smoothly rotates the zombie to face the target position.
    private void FaceTarget(Vector3 targetPos)
    {
        Vector3 dir = targetPos - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.001f)
        {
            return;
        }

        Quaternion targetRot = Quaternion.LookRotation(dir);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 6f * Time.deltaTime);
    }

    // Smoothly updates the Animator's speed parameter from the NavMeshAgent velocity.
    private void UpdateAnimatorSpeed()
    {
        if (animator == null)
        {
            return;
        }

        float currentSpeed = agent.enabled ? agent.velocity.magnitude : 0f;
        smoothedAnimSpeed = Mathf.Lerp(smoothedAnimSpeed, currentSpeed, 10f * Time.deltaTime);
        animator.SetFloat("speed", smoothedAnimSpeed);
    }
}
