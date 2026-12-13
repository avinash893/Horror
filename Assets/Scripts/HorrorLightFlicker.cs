using UnityEngine;

/// <summary>
/// Deterministic subtle electrical voltage flicker for damaged horror practical lights.
/// Zero per-frame GC allocations.
/// </summary>
public class HorrorLightFlicker : MonoBehaviour
{
    public Light targetLight;
    [Range(0.02f, 0.45f)] public float flickerAmplitude = 0.14f;
    [Range(0.5f, 12f)] public float baseFrequency = 2.8f;
    public float phaseSeed = 1.37f;

    private float baseIntensity = 1.5f;

    void Awake()
    {
        if (targetLight == null) targetLight = GetComponent<Light>();
        if (targetLight != null) baseIntensity = targetLight.intensity;
    }

    public void SetBaseline(float intensity)
    {
        baseIntensity = intensity;
    }

    void Update()
    {
        if (targetLight == null || !targetLight.enabled) return;

        float t = Time.time + phaseSeed;
        float slowWave = Mathf.PerlinNoise(t * 0.65f, phaseSeed) * 2f - 1f;
        float microDip = Mathf.PerlinNoise(t * baseFrequency, phaseSeed + 7.13f);

        // Occasional brief voltage sag rather than constant strobe
        float sag = microDip < 0.16f ? -(0.16f - microDip) * 2.2f : 0f;
        float factor = 1f + slowWave * flickerAmplitude + sag * flickerAmplitude;
        targetLight.intensity = Mathf.Max(0.15f, baseIntensity * factor);
    }
}
