// Triggers the level win check when the player walks into the exit gate.
// Used on the ExitGate trigger collider in Level01.
using UnityEngine;

public class ExitGate : MonoBehaviour
{
    // Asks GameManager to win the level if the player enters the gate.
    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player"))
        {
            return;
        }

        if (GameManager.Instance != null)
        {
            GameManager.Instance.TryWin();
        }
    }
}
