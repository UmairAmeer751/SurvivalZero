// Plays 3D zombie groan sounds at random intervals.
// Used on the Zombie prefab in Level01.
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class ZombieAudio : MonoBehaviour
{
    [SerializeField] private AudioClip groanClip;
    [SerializeField] private float minInterval = 3f;
    [SerializeField] private float maxInterval = 7f;

    private AudioSource audioSource;

    // Configures the AudioSource for 3D spatial sound.
    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        audioSource.spatialBlend = 1f;
        audioSource.playOnAwake = false;
        audioSource.minDistance = 2f;
        audioSource.maxDistance = 18f;
    }

    // Starts the repeating groan coroutine.
    private void Start()
    {
        StartCoroutine(GroanRoutine());
    }

    // Waits a random delay and plays the groan clip in a loop.
    private IEnumerator GroanRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(minInterval, maxInterval));
            if (groanClip != null)
            {
                audioSource.PlayOneShot(groanClip);
            }
        }
    }
}
