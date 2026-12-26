using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class ZombieController : MonoBehaviour
{
    [SerializeField] private float detectRadius = 10f;
    [SerializeField] private float viewAngle = 360f;

    private NavMeshAgent agent;
    private Transform player;
    private Animator animator;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponentInChildren<Animator>();
    }

    private void Start()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            player = playerObj.transform;
        }
    }

    private void Update()
    {
        if (animator != null)
        {
            animator.SetFloat("speed", agent.velocity.magnitude);
        }

        if (player == null || !agent.isOnNavMesh)
        {
            return;
        }

        Vector3 toPlayer = player.position - transform.position;
        float distance = toPlayer.magnitude;
        if (distance > detectRadius)
        {
            return;
        }

        Vector3 dirToPlayer = distance > 0.001f ? toPlayer / distance : transform.forward;
        float dot = Vector3.Dot(transform.forward, dirToPlayer);
        float cosHalfAngle = Mathf.Cos((viewAngle * 0.5f) * Mathf.Deg2Rad);

        if (dot >= cosHalfAngle)
        {
            agent.SetDestination(player.position);
        }
    }
}
