// Damages the player at a fixed interval when a zombie is within attack range.
// Used on the Zombie prefab in Level01.
using UnityEngine;

public class ZombieAttack : MonoBehaviour
{
    [SerializeField] private int damage = 10;
    [SerializeField] private float attackRange = 1.8f;
    [SerializeField] private float attackInterval = 1f;

    private PlayerHealth playerHealth;
    private Animator animator;
    private float nextAttackTime;

    // Finds the zombie's Animator component.
    private void Awake()
    {
        animator = GetComponentInChildren<Animator>();
    }

    // Sets the damage value used by this zombie (scaled by level).
    public void SetDamage(int newDamage)
    {
        damage = newDamage;
    }

    // Finds the PlayerHealth component on the Player object.
    private void Start()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            playerHealth = playerObj.GetComponent<PlayerHealth>();
        }
    }

    // Attacks the player if within attackRange and the cooldown has passed.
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
