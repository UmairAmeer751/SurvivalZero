// Runs the player's 3-hit melee axe combo, lunge, knockback, and zombie hit detection.
// Used on the Player object in Level01.
using System.Collections;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(PlayerInput))]
public class PlayerAttack : MonoBehaviour
{
    [Header("Attack Timing & Range")]
    [SerializeField] private float attackRange = 2.35f;
    [SerializeField] private float attackCooldown = 0.52f;
    [SerializeField] private float comboResetWindow = 1.35f;
    [SerializeField] private float hitDelay = 0.20f;
    [SerializeField] private float minForwardDot = 0.15f;

    [Header("Impact & Feel")]
    [SerializeField] private float swingLungeDistance = 0.45f;
    [SerializeField] private float knockbackDistance = 0.90f;
    [SerializeField] private float finisherKnockbackDistance = 1.65f;
    [SerializeField] private float zombieStaggerDuration = 0.35f;

    private PlayerInput input;
    private Animator animator;
    private CharacterController characterController;

    private float nextAttackTime;
    private float lastAttackTime;
    private int comboStep;

    // Caches input, animator, and character controller references.
    private void Awake()
    {
        input = GetComponent<PlayerInput>();
        animator = GetComponentInChildren<Animator>();
        characterController = GetComponent<CharacterController>();
    }

    // Starts the next combo swing when attack is pressed and cooldown is ready.
    private void Update()
    {
        if (Time.timeScale == 0f || !input.AttackPressed || Time.time < nextAttackTime)
        {
            return;
        }

        if (Time.time - lastAttackTime > comboResetWindow)
        {
            comboStep = 0;
        }

        int currentStep = comboStep;
        comboStep = (comboStep + 1) % 3;

        lastAttackTime = Time.time;
        nextAttackTime = Time.time + attackCooldown;

        FaceNearestZombieInRange();

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        if (animator != null)
        {
            if (animator.layerCount > 1)
            {
                animator.SetLayerWeight(1, 1f);
            }
            animator.SetInteger("attackIndex", currentStep);
            animator.SetTrigger("attack");
        }

        StartCoroutine(PerformSwingRoutine(currentStep));
    }

    // Lunges forward slightly, waits for the hit moment, and damages zombies in front.
    private IEnumerator PerformSwingRoutine(int step)
    {
        // Smooth forward step into the axe swing
        float lungeTime = 0.14f;
        float elapsed = 0f;
        while (elapsed < lungeTime)
        {
            if (characterController != null && characterController.enabled)
            {
                characterController.Move(transform.forward * (swingLungeDistance / lungeTime * Time.deltaTime));
            }
            elapsed += Time.deltaTime;
            yield return null;
        }

        float remainingDelay = Mathf.Max(0f, hitDelay - lungeTime);
        if (remainingDelay > 0f)
        {
            yield return new WaitForSeconds(remainingDelay);
        }

        int damage = step == 2 ? 2 : 1;
        float push = step == 2 ? finisherKnockbackDistance : knockbackDistance;
        bool hitAny = HitZombiesInFront(damage, push);

        if (hitAny && step == 2)
        {
            StartCoroutine(MicroHitStop(0.04f));
        }
    }

    // Briefly slows time on the 3rd combo hit for stronger impact feel.
    private IEnumerator MicroHitStop(float duration)
    {
        Time.timeScale = 0.15f;
        yield return new WaitForSecondsRealtime(duration);
        if (GameManager.Instance == null || !GameManager.Instance.IsGameOver)
        {
            Time.timeScale = 1f;
        }
    }

    // Rotates the player toward the closest living zombie within swing range.
    private void FaceNearestZombieInRange()
    {
        ZombieHealth[] zombies = FindObjectsByType<ZombieHealth>(FindObjectsSortMode.None);
        Transform closest = null;
        float bestDist = attackRange + 0.7f;

        foreach (ZombieHealth zombie in zombies)
        {
            if (zombie == null || zombie.IsDead)
            {
                continue;
            }

            Vector3 toZombie = zombie.transform.position - transform.position;
            toZombie.y = 0f;
            float d = toZombie.magnitude;
            if (d < bestDist)
            {
                bestDist = d;
                closest = zombie.transform;
            }
        }

        if (closest != null)
        {
            Vector3 dir = closest.position - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(dir);
            }
        }
    }

    // Damages and knocks back zombies within range and in front of the player.
    private bool HitZombiesInFront(int damage, float pushDistance)
    {
        bool hitAny = false;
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
                hitAny = true;
                zombie.TakeHit(damage);

                if (!zombie.IsDead)
                {
                    if (pushDistance > 0f)
                    {
                        zombie.transform.position += dir * pushDistance;
                    }
                    StartCoroutine(StaggerZombie(zombie.GetComponent<NavMeshAgent>()));
                }
            }
        }

        return hitAny;
    }

    // Pauses a zombie's NavMeshAgent briefly after being hit.
    private IEnumerator StaggerZombie(NavMeshAgent agent)
    {
        if (agent == null || !agent.enabled || !agent.isOnNavMesh)
        {
            yield break;
        }

        agent.isStopped = true;
        yield return new WaitForSeconds(zombieStaggerDuration);
        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = false;
        }
    }
}
