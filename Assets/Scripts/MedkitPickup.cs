using UnityEngine;

public class MedkitPickup : MonoBehaviour
{
    [SerializeField] private int healAmount = 25;

    public bool IsAvailable { get; set; } = true;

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
