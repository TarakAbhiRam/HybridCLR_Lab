using UnityEngine;

/// <summary>
/// Rotates a Directional Light around a target to simulate a day/night cycle.
/// Attach this script to the Directional Light GameObject.
/// </summary>
public class DayNightRotator : MonoBehaviour
{
    [Header("Target")]
    [Tooltip("The object to orbit around. Leave empty to orbit the world origin.")]
    public Transform target;

    [Header("Cycle Settings")]
    [Tooltip("Full day/night cycle duration in seconds.")]
    public float cycleDuration = 120f;

    [Tooltip("Axis of rotation (typically X for sun arc).")]
    public Vector3 rotationAxis = Vector3.right;

    [Header("Light Color Gradient")]
    [Tooltip("Color of the light at noon (sun directly overhead).")]
    public Color noonColor = new Color(1f, 0.95f, 0.8f);

    [Tooltip("Color of the light at sunrise/sunset.")]
    public Color horizonColor = new Color(1f, 0.4f, 0.1f);

    [Tooltip("Color of the light at night (moon-like).")]
    public Color nightColor = new Color(0.05f, 0.05f, 0.15f);

    [Header("Intensity")]
    [Tooltip("Light intensity at noon.")]
    public float noonIntensity = 1.2f;

    [Tooltip("Light intensity at sunrise/sunset.")]
    public float horizonIntensity = 0.6f;

    [Tooltip("Light intensity at night.")]
    public float nightIntensity = 0.05f;

    private Light _light;
    private float _angle;

    void Start()
    {
        _light = GetComponent<Light>();
        // Start at sunrise (light coming from the horizon)
        _angle = 0f;
    }

    void Update()
    {
        if (cycleDuration <= 0f) return;

        float degreesPerSecond = 360f / cycleDuration;
        _angle = (_angle + degreesPerSecond * Time.deltaTime) % 360f;

        // Rotate the light around the target (or origin)
        Vector3 pivot = target != null ? target.position : Vector3.zero;
        transform.position = pivot + Quaternion.AngleAxis(_angle, rotationAxis) * (Vector3.back * 50f);
        transform.LookAt(pivot);

        // Map angle to a 0-1 cycle value where 0=sunrise, 0.25=noon, 0.5=sunset, 0.75=midnight
        float t = _angle / 360f; // 0 to 1

        UpdateLightAppearance(t);
    }

    void UpdateLightAppearance(float t)
    {
        if (_light == null) return;

        // sin curve: peaks at noon (t=0.25), troughs at midnight (t=0.75)
        float sinVal = Mathf.Sin(t * Mathf.PI * 2f - Mathf.PI * 0.5f); // -1 at sunrise/set, +1 at noon

        // Normalise to 0-1: 0 = night/horizon, 1 = noon
        float dayBlend = Mathf.Clamp01((sinVal + 1f) * 0.5f);

        // Horizon blend: peaks twice per cycle (sunrise & sunset)
        float horizonBlend = Mathf.Clamp01(1f - Mathf.Abs(sinVal) * 2f);

        if (sinVal >= 0f)
        {
            // Daytime: lerp between horizon and noon
            _light.color = Color.Lerp(horizonColor, noonColor, dayBlend);
            _light.intensity = Mathf.Lerp(horizonIntensity, noonIntensity, dayBlend);
        }
        else
        {
            // Nighttime: lerp between horizon and night
            float nightBlend = Mathf.Clamp01(-sinVal);
            _light.color = Color.Lerp(horizonColor, nightColor, nightBlend);
            _light.intensity = Mathf.Lerp(horizonIntensity, nightIntensity, nightBlend);
        }
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        Vector3 pivot = target != null ? target.position : Vector3.zero;
        Gizmos.color = Color.yellow;
        // Draw orbit circle approximation
        int segments = 64;
        Vector3 prev = pivot + Quaternion.AngleAxis(0f, rotationAxis) * (Vector3.back * 50f);
        for (int i = 1; i <= segments; i++)
        {
            float a = i * (360f / segments);
            Vector3 next = pivot + Quaternion.AngleAxis(a, rotationAxis) * (Vector3.back * 50f);
            Gizmos.DrawLine(prev, next);
            prev = next;
        }
    }
#endif
}
