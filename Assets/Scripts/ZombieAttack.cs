using UnityEngine;

public class ZombieAttack : MonoBehaviour
{
    [SerializeField] private int damage = 10;
    [SerializeField] private float attackRange = 1.8f;
    [SerializeField] private float attackInterval = 1f;

    private PlayerHealth playerHealth;
    private Animator animator;
    private float nextAttackTime;

    private void Awake()
    {
        animator = GetComponentInChildren<Animator>();
    }

    public void SetDamage(int newDamage)
    {
        damage = newDamage;
    }

    private void Start()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            playerHealth = playerObj.GetComponent<PlayerHealth>();
        }
    }

    private void Update()
    {
        if (playerHealth == null || Time.time < nextAttackTime)
        {
            return;
        }

        float distance = Vector3.Distance(transform.position, playerHealth.transform.position);
        if (distance <= attackRange)
        {
            playerHealth.TakeDamage(damage);
            if (animator != null)
            {
                animator.SetTrigger("attack");
            }
            nextAttackTime = Time.time + attackInterval;
        }
    }
}
