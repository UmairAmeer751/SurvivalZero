// Tracks zombie hit points, awards kill score, disables AI on death, and destroys the body.
// Used on the Zombie prefab in Level01.
using UnityEngine;
using UnityEngine.AI;

public class ZombieHealth : MonoBehaviour
{
    [SerializeField] private int maxHits = 3;
    [SerializeField] private int killScore = 20;
    [SerializeField] private float destroyDelay = 2.0f;

    private int currentHits;
    private Animator animator;

    public bool IsDead { get; private set; }

    // Sets starting hit points and caches the Animator.
    private void Awake()
    {
        currentHits = maxHits;
        animator = GetComponentInChildren<Animator>();
    }

    // Overrides max hit points (used for tougher zombies in Levels 4 and 5).
    public void SetMaxHits(int hits)
    {
        maxHits = Mathf.Max(1, hits);
        currentHits = maxHits;
    }

    // Subtracts hits and handles zombie death, score reward, and delayed cleanup.
    public void TakeHit(int amount = 1)
    {
        if (IsDead || amount <= 0)
        {
            return;
        }

        currentHits -= amount;
        if (currentHits > 0)
        {
            return;
        }

        IsDead = true;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddScore(killScore);
        }

        NavMeshAgent agent = GetComponent<NavMeshAgent>();
        if (agent != null)
        {
            agent.enabled = false;
        }

        ZombieController controller = GetComponent<ZombieController>();
        if (controller != null)
        {
            controller.enabled = false;
        }

        ZombieAttack attack = GetComponent<ZombieAttack>();
        if (attack != null)
        {
            attack.enabled = false;
        }

        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            col.enabled = false;
        }

        if (animator != null)
        {
            animator.SetTrigger("die");
        }

        Destroy(gameObject, destroyDelay);
    }
}
