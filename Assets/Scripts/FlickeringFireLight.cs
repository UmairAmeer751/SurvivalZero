using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Light))]
public class FlickeringFireLight : MonoBehaviour
{
    [SerializeField] private float baseIntensity = 2.6f;
    [SerializeField] private float intensityVariance = 0.8f;
    [SerializeField] private float minDelay = 0.05f;
    [SerializeField] private float maxDelay = 0.14f;

    private Light fireLight;
    private Coroutine flickerCoroutine;

    private void Awake()
    {
        fireLight = GetComponent<Light>();
    }

    private void OnEnable()
    {
        if (fireLight != null && flickerCoroutine == null)
        {
            flickerCoroutine = StartCoroutine(FlickerRoutine());
        }
    }

    private void OnDisable()
    {
        if (flickerCoroutine != null)
        {
            StopCoroutine(flickerCoroutine);
            flickerCoroutine = null;
        }
    }

    private IEnumerator FlickerRoutine()
    {
        while (true)
        {
            float target = baseIntensity + Random.Range(-intensityVariance, intensityVariance);
            fireLight.intensity = Mathf.Max(0.4f, target);
            yield return new WaitForSeconds(Random.Range(minDelay, maxDelay));
        }
    }
}
