using UnityEngine;

public class PickupSpinner : MonoBehaviour
{
    [SerializeField] private float spinSpeed = 90f;

    private void Update()
    {
        transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
    }
}
