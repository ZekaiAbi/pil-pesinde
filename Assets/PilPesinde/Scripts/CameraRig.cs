using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>Follows the robot up close, looks ahead of its movement and shakes on impact.</summary>
[RequireComponent(typeof(Camera))]
public class CameraRig : MonoBehaviour
{
    public RobotController robot;
    public float pitch = 52f;
    public float distance = 21f;
    [Tooltip("The camera backs away on narrow screens until this much width is visible.")]
    public float minVisibleWidth = 15f;

    [Header("Follow")]
    [Tooltip("How far ahead of a walking robot the camera looks.")]
    public float lookAhead = 2.2f;
    public float lookAheadTime = 0.45f;
    public float followTime = 0.25f;
    [Tooltip("The view stops this far from the centre, so it isn't wasted on the scenery. Barrels start at 9.5.")]
    public float viewLimit = 10.6f;
    [Tooltip("Same limit at the far side, where the robot needs headroom below the score panels.")]
    public float farViewLimit = 13.2f;
    [Tooltip("Shows a little more ground on the near side, where perspective hides barrels longest.")]
    public float nearBias = 0.7f;

    [Header("Background blur")]
    [Tooltip("Volume with the depth of field. Only things behind the arena are blurred.")]
    public Volume lookVolume;
    [Tooltip("Distance from the centre where the blur may start; must lie behind the barrels.")]
    public float blurFrom = 10.6f;
    public float blurFade = 5f;

    [Header("Shake")]
    public float shakeDuration = 0.4f;
    public float shakeStrength = 0.32f;

    Camera cam;
    DepthOfField blur;
    Vector3 focus;
    Vector3 focusVelocity;
    Vector3 ahead;
    Vector3 aheadVelocity;
    float shakeTimer;

    void Awake()
    {
        cam = GetComponent<Camera>();
        lookVolume.profile.TryGet(out blur);
    }

    public void Shake()
    {
        shakeTimer = shakeDuration;
    }

    public void ResetRig()
    {
        shakeTimer = 0f;
    }

    void LateUpdate()
    {
        ahead = Vector3.SmoothDamp(ahead, robot.MoveDirection * lookAhead, ref aheadVelocity, lookAheadTime);
        Vector3 wanted = robot.transform.position + ahead;
        wanted.y = 0f;
        wanted.z -= nearBias;
        focus = Vector3.SmoothDamp(focus, KeepOnArena(cam, wanted), ref focusVelocity, followTime);
        Place(cam, focus);
        UpdateBlur();

        if (shakeTimer <= 0f) return;
        shakeTimer -= Time.deltaTime;
        float amount = Mathf.Clamp01(shakeTimer / shakeDuration);
        amount *= amount * shakeStrength;
        float t = Time.time * 28f;
        transform.position += transform.right * (Noise(t, 0f) * amount) + transform.up * (Noise(t, 7f) * amount);
        transform.Rotate(0f, 0f, Noise(t, 13f) * amount * 3f, Space.Self);
    }

    /// <summary>Also used in the Editor, so the Scene and Game views match.</summary>
    public void Place(Camera view, Vector3 lookAt)
    {
        Quaternion rotation = Quaternion.Euler(pitch, 0f, 0f);
        transform.SetPositionAndRotation(lookAt - rotation * Vector3.forward * ViewDistance(view), rotation);
    }

    float ViewDistance(Camera view)
    {
        float halfWidth = Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad) * view.aspect;
        return Mathf.Max(distance, minVisibleWidth * 0.5f / halfWidth);
    }

    Vector3 KeepOnArena(Camera view, Vector3 point)
    {
        float d = ViewDistance(view);
        float half = view.fieldOfView * 0.5f;
        float height = d * Mathf.Sin(pitch * Mathf.Deg2Rad);
        float back = d * Mathf.Cos(pitch * Mathf.Deg2Rad);
        // Ground covered by the view, measured from the point it looks at.
        float far = height / Mathf.Tan((pitch - half) * Mathf.Deg2Rad) - back;
        float near = back - height / Mathf.Tan((pitch + half) * Mathf.Deg2Rad);
        float side = d * Mathf.Tan(half * Mathf.Deg2Rad) * view.aspect;

        point.x = ClampOrCentre(point.x, side - viewLimit, viewLimit - side);
        point.z = ClampOrCentre(point.z, near - viewLimit, farViewLimit - far);
        return point;
    }

    static float ClampOrCentre(float value, float min, float max)
    {
        return min < max ? Mathf.Clamp(value, min, max) : (min + max) * 0.5f;
    }

    void UpdateBlur()
    {
        if (blur == null) return;
        Vector3 behindArena = new Vector3(0f, 0f, blurFrom) - transform.position;
        float start = Vector3.Dot(behindArena, transform.forward);
        blur.gaussianStart.value = start;
        blur.gaussianEnd.value = start + blurFade;
    }

    static float Noise(float t, float seed) => Mathf.PerlinNoise(t, seed) * 2f - 1f;
}
