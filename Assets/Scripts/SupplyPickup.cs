// Awards one coin and score points when the player touches a supply pickup.
// Used on the 5 Coin pickups in Level01.
using UnityEngine;

public class SupplyPickup : MonoBehaviour
{
    [SerializeField] private int scoreValue = 10;

    // Adds coin/score, plays pickup sound, and destroys this coin when touched by Player.
    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player"))
        {
            return;
        }

        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddSupply(scoreValue);
        }

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayPickup();
        }

        Destroy(gameObject);
    }
}
