using System.Collections;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class ZombieAudio : MonoBehaviour
{
    [SerializeField] private AudioClip groanClip;
    [SerializeField] private float minInterval = 3f;
    [SerializeField] private float maxInterval = 7f;

    private AudioSource audioSource;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        audioSource.spatialBlend = 1f;
        audioSource.playOnAwake = false;
        audioSource.minDistance = 2f;
        audioSource.maxDistance = 18f;
    }

    private void Start()
    {
        StartCoroutine(GroanRoutine());
    }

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
