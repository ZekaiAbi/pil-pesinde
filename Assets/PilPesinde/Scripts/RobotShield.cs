using UnityEngine;

/// <summary>Protects the robot from barrels for a few seconds after it takes a shield battery, and shows the blue halo.</summary>
public class RobotShield : MonoBehaviour
{
    public float duration = 5f;
    [Tooltip("The halo flickers during this many last seconds.")]
    public float warningTime = 1f;

    [Header("Halo")]
    public GameObject halo;
    [Tooltip("The part of the halo that always faces the camera.")]
    public Transform bubble;
    public float bubbleHeight = 1.35f;
    [Tooltip("Moves the bubble towards the camera, so the whole robot is seen through it.")]
    public float bubbleForward = 1.4f;
    public float popInTime = 0.3f;

    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    Transform view;
    Material[] materials;
    float[] restAlpha;
    float endTime;
    float shown;

    public bool IsActive => Time.time < endTime;

    void Awake()
    {
        view = Camera.main.transform;
        // Own copies, so the flicker doesn't change the material assets.
        materials = System.Array.ConvertAll(halo.GetComponentsInChildren<MeshRenderer>(true), r => r.material);
        restAlpha = System.Array.ConvertAll(materials, m => m.GetColor(BaseColor).a);
        halo.SetActive(false);
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.TryGetComponent(out ShieldBattery battery)) return;
        endTime = Time.time + duration;
        Destroy(battery.gameObject);
    }

    public void Clear()
    {
        endTime = 0f;
        shown = 0f;
        halo.SetActive(false);
    }

    void LateUpdate()
    {
        if (halo.activeSelf != IsActive) halo.SetActive(IsActive);
        if (!IsActive)
        {
            shown = 0f;
            return;
        }

        shown = Mathf.MoveTowards(shown, 1f, Time.deltaTime / popInTime);
        halo.transform.localScale = Vector3.one * (shown + Mathf.Sin(shown * Mathf.PI) * 0.2f);
        bubble.SetPositionAndRotation(
            transform.position + Vector3.up * bubbleHeight - view.forward * bubbleForward, view.rotation);

        float remaining = endTime - Time.time;
        bool dimmed = remaining < warningTime && Mathf.Repeat(remaining, 0.2f) < 0.1f;
        SetStrength(dimmed ? 0.15f : 0.9f + Mathf.Sin(Time.time * 5f) * 0.1f);
    }

    void SetStrength(float strength)
    {
        for (int i = 0; i < materials.Length; i++)
        {
            Color color = materials[i].GetColor(BaseColor);
            color.a = restAlpha[i] * strength;
            materials[i].SetColor(BaseColor, color);
        }
    }

    void OnDestroy()
    {
        foreach (var material in materials) Destroy(material);
    }
}
