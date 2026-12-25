using UnityEngine;

/// <summary>A glowing pickup that turns slowly and floats until the robot touches it.</summary>
public class Battery : MonoBehaviour
{
    public Transform visual;
    public Light glow;
    public float spinSpeed = 55f;
    public float bobHeight = 0.12f;
    public float popInTime = 0.35f;

    Vector3 restPosition;
    Vector3 restScale;
    float glowIntensity;
    float phase;
    float age;

    void Awake()
    {
        restPosition = visual.localPosition;
        restScale = visual.localScale;
        glowIntensity = glow.intensity;
        phase = Random.value * Mathf.PI * 2f;
        visual.localScale = Vector3.zero;
    }

    void Update()
    {
        age += Time.deltaTime;
        float t = Mathf.Clamp01(age / popInTime);
        float wave = Mathf.Sin(Time.time * 2.2f + phase);
        visual.localScale = restScale * (t + Mathf.Sin(t * Mathf.PI) * 0.3f);
        visual.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
        visual.localPosition = restPosition + Vector3.up * (wave * bobHeight);
        glow.intensity = glowIntensity * t * (1f + wave * 0.25f);
    }
}
