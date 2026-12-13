using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

[RequireComponent(typeof(Camera))]
public class InfectionVisualEffect : MonoBehaviour
{
    public static InfectionVisualEffect Instance;

    [Header("Post Processing Volume")]
    public PostProcessVolume postProcessVolume;

    [Header("Infection Thresholds")]
    [Range(0f, 100f)] public float blurStartThreshold = 90f;
    [Range(0f, 100f)] public float severeBlurThreshold = 96f;

    [Header("Interpolation Speed")]
    public float smoothSpeed = 3.5f;

    private DepthOfField dof;
    private ChromaticAberration chromaticAberration;
    private LensDistortion lensDistortion;
    private Vignette vignette;

    private const float ClearFocusDistance = 10f;
    private const float ClearAperture = 16f;
    private const float ClearFocalLength = 50f;

    private float currentFocusDistance = ClearFocusDistance;
    private float currentAperture = ClearAperture;
    private float currentFocalLength = ClearFocalLength;
    private float currentCA = 0f;
    private float currentVignette = 0.25f;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        if (postProcessVolume == null)
        {
            postProcessVolume = GetComponent<PostProcessVolume>();
            if (postProcessVolume == null)
            {
                postProcessVolume = FindObjectOfType<PostProcessVolume>();
            }
        }

        if (postProcessVolume != null && postProcessVolume.profile != null)
        {
            RefreshVolumeSettings();
        }
    }

    public void RefreshVolumeSettings()
    {
        if (postProcessVolume == null || postProcessVolume.profile == null) return;

        postProcessVolume.profile.TryGetSettings(out dof);
        postProcessVolume.profile.TryGetSettings(out chromaticAberration);
        postProcessVolume.profile.TryGetSettings(out lensDistortion);
        postProcessVolume.profile.TryGetSettings(out vignette);

        bool extremeInfection = Mathf.Clamp(SaveScript.infection, 0f, 100f) > blurStartThreshold;
        if (dof != null && !extremeInfection) dof.enabled.value = false;
        if (chromaticAberration != null)
        {
            chromaticAberration.enabled.value = true;
            if (!extremeInfection) chromaticAberration.intensity.value = 0f;
        }
        if (lensDistortion != null)
        {
            lensDistortion.enabled.value = true;
            if (!extremeInfection) lensDistortion.intensity.value = 0f;
        }
    }

    void Update()
    {
        if (postProcessVolume == null) return;

        float infection = Mathf.Clamp(SaveScript.infection, 0f, 100f);

        if (infection <= blurStartThreshold)
        {
            // Keep vision razor-sharp until infection passes 90%
            if (dof != null && dof.enabled.value) dof.enabled.value = false;
            if (chromaticAberration != null) chromaticAberration.intensity.value = Mathf.Lerp(chromaticAberration.intensity.value, 0f, Time.deltaTime * smoothSpeed);
            if (lensDistortion != null) lensDistortion.intensity.value = Mathf.Lerp(lensDistortion.intensity.value, 0f, Time.deltaTime * smoothSpeed);
            if (vignette != null) vignette.intensity.value = Mathf.Lerp(vignette.intensity.value, 0.22f, Time.deltaTime * smoothSpeed);

            currentFocusDistance = ClearFocusDistance;
            currentAperture = ClearAperture;
            currentFocalLength = ClearFocalLength;
            currentCA = 0f;
            return;
        }

        if (dof != null && !dof.enabled.value) dof.enabled.value = true;

        float t = Mathf.Clamp01((infection - blurStartThreshold) / Mathf.Max(1f, 100f - blurStartThreshold));
        float targetFocusDistance = Mathf.Lerp(6f, 0.25f, Mathf.Pow(t, 1.3f));
        float targetAperture = Mathf.Lerp(8f, 1.6f, t);
        float targetFocalLength = Mathf.Lerp(55f, 130f, t);
        float targetCA = Mathf.Lerp(0.08f, 0.65f, t);
        float targetVignette = Mathf.Lerp(0.28f, 0.56f, t);
        float targetDistortion = 0f;

        if (infection > severeBlurThreshold)
        {
            float feverSeverity = (infection - severeBlurThreshold) / Mathf.Max(1f, 100f - severeBlurThreshold);
            targetDistortion = -Mathf.Sin(Time.time * 2.2f) * (6f * feverSeverity);
        }

        float dt = Time.deltaTime * smoothSpeed;
        currentFocusDistance = Mathf.Lerp(currentFocusDistance, targetFocusDistance, dt);
        currentAperture = Mathf.Lerp(currentAperture, targetAperture, dt);
        currentFocalLength = Mathf.Lerp(currentFocalLength, targetFocalLength, dt);
        currentCA = Mathf.Lerp(currentCA, targetCA, dt);
        currentVignette = Mathf.Lerp(currentVignette, targetVignette, dt);

        if (dof != null)
        {
            dof.focusDistance.value = currentFocusDistance;
            dof.aperture.value = currentAperture;
            dof.focalLength.value = currentFocalLength;
        }
        if (chromaticAberration != null) chromaticAberration.intensity.value = currentCA;
        if (vignette != null) vignette.intensity.value = currentVignette;
        if (lensDistortion != null) lensDistortion.intensity.value = Mathf.Lerp(lensDistortion.intensity.value, targetDistortion, dt);
    }
}
