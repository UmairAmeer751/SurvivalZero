// Damages the player repeatedly while they stand inside a fire patch.
// Used on Level 5 fire hazard triggers in Level01.
using UnityEngine;

public class HazardFirePatch : MonoBehaviour
{
    [SerializeField] private int damageAmount = 8;
    [SerializeField] private float damageInterval = 0.8f;

    private float nextDamageTime;

    // Deals damage to the player on a cooldown while inside the fire trigger.
    private void OnTriggerStay(Collider other)
    {
        if (!other.CompareTag("Player") || Time.time < nextDamageTime)
        {
            return;
        }

        PlayerHealth health = other.GetComponent<PlayerHealth>();
        if (health != null)
        {
            health.TakeDamage(damageAmount);
            nextDamageTime = Time.time + damageInterval;
        }
    }
}
