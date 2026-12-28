// Respawns picked-up medkit hearts at a free location after a short delay.
// Used in Level01 to keep healing hearts available during a level.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class HeartRespawner : MonoBehaviour
{
    [SerializeField] private float respawnDelay = 10f;

    private static readonly Vector3[] SpawnPoints =
    {
        new Vector3(5f, 0.5f, -3f),
        new Vector3(-12f, 0.5f, 2f),
        new Vector3(0f, 0.5f, -12f),
        new Vector3(11f, 0.5f, 3f),
        new Vector3(-6f, 0.5f, 18f),
        new Vector3(14f, 0.5f, -18f)
    };

    // Starts the respawn timer for a collected heart.
    public void ScheduleRespawn(GameObject heartObj)
    {
        StartCoroutine(RespawnRoutine(heartObj));
    }

    // Hides the heart, waits for respawnDelay, then places it at a free spot.
    private IEnumerator RespawnRoutine(GameObject heartObj)
    {
        SetHeartActive(heartObj, false);
        yield return new WaitForSeconds(respawnDelay);

        if (heartObj == null)
        {
            yield break;
        }

        Vector3 chosenPos = PickFreePosition(heartObj);
        heartObj.transform.position = chosenPos;
        SetHeartActive(heartObj, true);
    }

    // Chooses a spawn point that does not already have an active heart.
    private Vector3 PickFreePosition(GameObject self)
    {
        List<Vector3> freePoints = new List<Vector3>();
        MedkitPickup[] allHearts = FindObjectsByType<MedkitPickup>(FindObjectsSortMode.None);

        foreach (Vector3 point in SpawnPoints)
        {
            bool occupied = false;
            foreach (MedkitPickup heart in allHearts)
            {
                if (heart == null || heart.gameObject == self || !heart.IsAvailable)
                {
                    continue;
                }

                if (Vector3.Distance(heart.transform.position, point) < 1.5f)
                {
                    occupied = true;
                    break;
                }
            }

            if (!occupied)
            {
                freePoints.Add(point);
            }
        }

        if (freePoints.Count > 0)
        {
            return freePoints[Random.Range(0, freePoints.Count)];
        }

        return SpawnPoints[Random.Range(0, SpawnPoints.Length)];
    }

    // Enables or disables the heart's collider, visual mesh, and pickup flag.
    private static void SetHeartActive(GameObject heartObj, bool active)
    {
        Collider col = heartObj.GetComponent<Collider>();
        if (col != null)
        {
            col.enabled = active;
        }

        Transform visual = heartObj.transform.Find("Visual");
        if (visual != null)
        {
            visual.gameObject.SetActive(active);
        }

        MedkitPickup pickup = heartObj.GetComponent<MedkitPickup>();
        if (pickup != null)
        {
            pickup.IsAvailable = active;
        }
    }
}
