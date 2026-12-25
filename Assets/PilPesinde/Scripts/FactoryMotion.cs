using UnityEngine;

/// <summary>Keeps the scenery alive: turns a cog or sways a robot arm. Decoration only.</summary>
public class FactoryMotion : MonoBehaviour
{
    public Vector3 axis = Vector3.up;
    [Tooltip("Degrees per second. Zero for parts that only sway.")]
    public float spin;
    [Tooltip("Degrees to each side. Zero for parts that only spin.")]
    public float swayAngle;
    public float swaySpeed = 0.8f;
    public float phase;

    Quaternion rest;

    void Awake()
    {
        rest = transform.localRotation;
    }

    void Update()
    {
        float angle = spin * Time.time + Mathf.Sin(Time.time * swaySpeed + phase) * swayAngle;
        transform.localRotation = rest * Quaternion.AngleAxis(angle, axis);
    }
}
