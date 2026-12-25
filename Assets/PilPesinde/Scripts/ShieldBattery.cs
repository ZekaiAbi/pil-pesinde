using UnityEngine;

/// <summary>The blue pickup that gives the robot its shield. Floats like a battery, but gives no points and vanishes after a while.</summary>
public class ShieldBattery : MonoBehaviour
{
    public Transform visual;
    public Light glow;
    public float spinSpeed = 80f;
    public float bobHeight = 0.16f;
    public float popInTime = 0.35f;
    [Tooltip("Seconds until it vanishes if the robot doesn't take it.")]
    public float lifetime = 10f;

    Vector3 restPosition;
    Vector3 restScale;
    float glowIntensity;
    float age;

    void Awake()
    {
        restPosition = visual.localPosition;
        restScale = visual.localScale;
        glowIntensity = glow.intensity;
        visual.localScale = Vector3.zero;
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age >= lifetime)
        {
            Destroy(gameObject);
            return;
        }

        float t = Mathf.Clamp01(age / popInTime);
        float remaining = Mathf.Clamp01((lifetime - age) / popInTime);
        float wave = Mathf.Sin(age * 2.2f);
        transform.localScale = Vector3.one * remaining;
        visual.localScale = restScale * (t + Mathf.Sin(t * Mathf.PI) * 0.3f);
        visual.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
        visual.localPosition = restPosition + Vector3.up * (wave * bobHeight);
        glow.intensity = glowIntensity * t * remaining * (1f + wave * 0.25f);
    }
}
