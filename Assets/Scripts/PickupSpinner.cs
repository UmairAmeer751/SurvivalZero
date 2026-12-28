// Slowly spins pickup objects around the Y axis so they stand out to the player.
// Used on Coin and Medkit Heart pickups in Level01.
using UnityEngine;

public class PickupSpinner : MonoBehaviour
{
    [SerializeField] private float spinSpeed = 90f;

    // Rotates the object smoothly every frame.
    private void Update()
    {
        transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
    }
}
