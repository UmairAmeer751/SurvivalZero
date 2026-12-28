// Heals the player when picked up and schedules the heart to respawn later.
// Used on the Medkit heart pickup object in Level01.
using UnityEngine;

public class MedkitPickup : MonoBehaviour
{
    [SerializeField] private int healAmount = 25;

    public bool IsAvailable { get; set; } = true;

    // Heals the player, plays pickup SFX, and asks HeartRespawner to respawn this heart.
    private void OnTriggerEnter(Collider other)
    {
        if (!IsAvailable || !other.CompareTag("Player"))
        {
            return;
        }

        PlayerHealth health = other.GetComponent<PlayerHealth>();
        if (health != null)
        {
            health.Heal(healAmount);
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayPickup();
            }

            HeartRespawner respawner = FindFirstObjectByType<HeartRespawner>();
            if (respawner != null)
            {
                respawner.ScheduleRespawn(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }
    }
}
