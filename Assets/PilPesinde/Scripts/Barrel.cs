using UnityEngine;

/// <summary>Rolls in a straight line across the arena and disappears on the far side.</summary>
[RequireComponent(typeof(Rigidbody))]
public class Barrel : MonoBehaviour
{
    [Tooltip("The visible part, which turns as the barrel rolls.")]
    public Transform visual;
    public float radius = 0.5f;
    [Tooltip("Trail left behind on the ground. It outlives the barrel so the dust can settle.")]
    public ParticleSystem dust;
    public float popInTime = 0.25f;

    GameManager game;
    Rigidbody body;
    float speed;
    float remainingDistance;
    float age;

    void Awake()
    {
        body = GetComponent<Rigidbody>();
    }

    public void Launch(GameManager owner, Vector3 groundPosition, Vector3 direction, float rollSpeed, float distance)
    {
        game = owner;
        var rotation = Quaternion.LookRotation(direction);
        Vector3 position = groundPosition + Vector3.up * radius;
        transform.SetPositionAndRotation(position, rotation);
        body.position = position;
        body.rotation = rotation;
        speed = rollSpeed;
        remainingDistance = distance;
        visual.localScale = Vector3.zero;
    }

    void FixedUpdate()
    {
        float step = speed * Time.fixedDeltaTime;
        body.MovePosition(body.position + transform.forward * step);
        remainingDistance -= step;
        if (remainingDistance <= 0f) game.RemoveBarrel(this);
    }

    /// <summary>Leaves a last puff of dust that fades out on its own.</summary>
    public void ReleaseDust()
    {
        dust.Emit(14);
        dust.transform.SetParent(null, true);
        dust.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }

    void Update()
    {
        age += Time.deltaTime;
        visual.localScale = Vector3.one * Mathf.SmoothStep(0f, 1f, age / popInTime);
        visual.Rotate(Vector3.right, speed * Time.deltaTime / radius * Mathf.Rad2Deg, Space.Self);
    }
}
