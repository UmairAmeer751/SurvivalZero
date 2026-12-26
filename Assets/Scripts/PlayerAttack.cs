using UnityEngine;

[RequireComponent(typeof(PlayerInput))]
public class PlayerAttack : MonoBehaviour
{
    [SerializeField] private float attackRange = 2f;
    [SerializeField] private float attackCooldown = 0.8f;
    [SerializeField] private float minForwardDot = 0.2f;

    private PlayerInput input;
    private Animator animator;
    private float nextAttackTime;

    private void Awake()
    {
        input = GetComponent<PlayerInput>();
        animator = GetComponentInChildren<Animator>();
    }

    private void Update()
    {
        if (Time.timeScale == 0f || !input.AttackPressed || Time.time < nextAttackTime)
        {
            return;
        }

        nextAttackTime = Time.time + attackCooldown;

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        if (animator != null)
        {
            animator.SetTrigger("attack");
        }

        HitZombiesInFront();
    }

    private void HitZombiesInFront()
    {
        ZombieHealth[] zombies = FindObjectsByType<ZombieHealth>(FindObjectsSortMode.None);
        foreach (ZombieHealth zombie in zombies)
        {
            if (zombie == null || zombie.IsDead)
            {
                continue;
            }

            Vector3 toZombie = zombie.transform.position - transform.position;
            toZombie.y = 0f;
            float distance = toZombie.magnitude;

            if (distance > attackRange)
            {
                continue;
            }

            Vector3 dir = distance > 0.001f ? toZombie / distance : transform.forward;
            if (Vector3.Dot(transform.forward, dir) >= minForwardDot)
            {
                zombie.TakeHit(1);
            }
        }
    }
}
