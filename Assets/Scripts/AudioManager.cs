// Plays background music and 2D sound effects (pickup, hurt) across scenes.
// Used as a persistent Singleton on the AudioManager object.
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Audio Sources")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource sfxSource;

    [Header("Clips")]
    [SerializeField] private AudioClip musicClip;
    [SerializeField] private AudioClip pickupClip;
    [SerializeField] private AudioClip hurtClip;

    // Keeps one AudioManager across scenes and starts looping background music.
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (musicSource != null)
        {
            musicSource.loop = true;
            musicSource.spatialBlend = 0f;
            if (musicClip != null && !musicSource.isPlaying)
            {
                musicSource.clip = musicClip;
                musicSource.Play();
            }
        }

        if (sfxSource != null)
        {
            sfxSource.loop = false;
            sfxSource.spatialBlend = 0f;
        }
    }

    // Plays a given sound effect once on the SFX audio source.
    public void PlaySFX(AudioClip clip)
    {
        if (clip != null && sfxSource != null)
        {
            sfxSource.PlayOneShot(clip);
        }
    }

    // Plays the pickup sound effect for coins and hearts.
    public void PlayPickup()
    {
        PlaySFX(pickupClip);
    }

    // Plays the hurt sound effect when the player takes damage.
    public void PlayHurt()
    {
        PlaySFX(hurtClip);
    }
}
