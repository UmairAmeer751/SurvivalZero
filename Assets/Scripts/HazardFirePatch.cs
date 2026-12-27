using UnityEngine;

public class HazardFirePatch : MonoBehaviour
{
    [SerializeField] private int damageAmount = 8;
    [SerializeField] private float damageInterval = 0.8f;

    private float nextDamageTime;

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
