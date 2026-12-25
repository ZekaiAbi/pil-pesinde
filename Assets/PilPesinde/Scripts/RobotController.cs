using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Walks the robot with the arrow keys, rolls it with Space and reacts to barrels and batteries.</summary>
[RequireComponent(typeof(Rigidbody))]
public class RobotController : MonoBehaviour
{
    public GameManager game;
    public RobotShield shield;
    public float speed = 5f;
    public float turnSpeed = 720f;
    [Tooltip("Keeps the robot's body inside the arena edge.")]
    public float edgeMargin = 0.5f;
    [Tooltip("Seconds the robot can't be hit again after losing a life.")]
    public float safeTimeAfterHit = 1.5f;

    [Header("Walk animation")]
    public Transform leftLeg;
    public Transform rightLeg;
    public Transform leftArm;
    public Transform rightArm;
    public float swingAngle = 35f;
    public float swingSpeed = 12f;
    [Tooltip("The visible robot, which bounces while the collider stays put.")]
    public Transform visual;
    public float bounceHeight = 0.09f;
    public float squash = 0.08f;
    public float leanAngle = 7f;
    public ParticleSystem footDust;
    public int dustPerStep = 4;

    [Header("Roll")]
    public float rollDuration = 0.6f;
    public float rollDistance = 4f;
    [Tooltip("Seconds after a roll ends before the next one can start.")]
    public float rollCooldown = 1f;
    [Tooltip("Everything above the body. It sinks into the body while the robot is tucked.")]
    public Transform[] headParts;

    // The six poses drawn in Referans/takla.png, evenly spaced in time.
    // Lengths are in the visual's own units.
    static readonly float[] RollAngle = { 0f, 35f, 120f, 230f, 330f, 360f };
    static readonly float[] RollHeadSink = { 0f, 0.13f, 0.44f, 0.44f, 0.23f, 0f };
    static readonly float[] RollLegTuck = { 0f, 0.11f, 0.36f, 0.36f, 0.2f, 0f };
    // Height of the middle of head and body, with one extra value between every two poses
    // so that the antenna and feet never sink into the floor.
    static readonly float[] RollHeight = { 1.005f, 0.94f, 0.78f, 0.5f, 0.54f, 0.755f, 0.73f, 0.6f, 0.68f, 0.85f, 1.005f };
    const float UprightMiddle = 1.005f;

    public bool IsRolling { get; private set; }
    public event System.Action RollStarted;

    /// <summary>Direction the robot is steered or rolling in, or zero when standing still.</summary>
    public Vector3 MoveDirection => IsRolling ? rollDirection : moveInput;

    Rigidbody body;
    MeshRenderer[] renderers;
    Vector3 visualScale;
    float walkAmount;
    int stepCount;
    Vector3 moveInput;
    float safeTimer;
    float walkPhase;
    Vector3 rollDirection;
    float rollTime;
    float cooldownTimer;
    int resetFrame;
    Vector3[] headRest;
    Vector3 leftLegRest;
    Vector3 rightLegRest;

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        renderers = visual.GetComponentsInChildren<MeshRenderer>();
        visualScale = visual.localScale;
        headRest = System.Array.ConvertAll(headParts, part => part.localPosition);
        leftLegRest = leftLeg.localPosition;
        rightLegRest = rightLeg.localPosition;
    }

    public void ResetRobot()
    {
        // Face the camera while waiting for the first key.
        body.position = Vector3.zero;
        body.rotation = Quaternion.Euler(0f, 180f, 0f);
        transform.SetPositionAndRotation(body.position, body.rotation);
        moveInput = Vector3.zero;
        safeTimer = 0f;
        IsRolling = false;
        cooldownTimer = 0f;
        resetFrame = Time.frameCount;
        SetVisible(true);
    }

    void Update()
    {
        moveInput = game.IsPlaying ? ReadArrows() : Vector3.zero;
        if (!IsRolling) cooldownTimer -= Time.deltaTime;
        // The Space press that restarts the game must not also start a roll.
        if (game.IsPlaying && !IsRolling && cooldownTimer <= 0f && Time.frameCount != resetFrame && RollPressed()) StartRoll();
        AnimateWalk();
        AnimateRoll();

        if (safeTimer > 0f)
        {
            safeTimer -= Time.deltaTime;
            SetVisible(safeTimer <= 0f || Mathf.Repeat(safeTimer, 0.2f) < 0.12f);
        }
    }

    void FixedUpdate()
    {
        // Ends one step late, so the last step of the roll is still protected.
        if (IsRolling && rollTime >= rollDuration) IsRolling = false;
        if (IsRolling)
        {
            float step = Mathf.Min(Time.fixedDeltaTime, rollDuration - rollTime);
            rollTime += Time.fixedDeltaTime;
            MoveInsideArena(rollDirection * (rollDistance * step / rollDuration));
            body.MoveRotation(Quaternion.LookRotation(rollDirection));
            return;
        }

        if (moveInput == Vector3.zero) return;

        MoveInsideArena(moveInput * (speed * Time.fixedDeltaTime));
        body.MoveRotation(Quaternion.RotateTowards(body.rotation,
            Quaternion.LookRotation(moveInput), turnSpeed * Time.fixedDeltaTime));
    }

    void MoveInsideArena(Vector3 movement)
    {
        float limit = game.arenaHalfSize - edgeMargin;
        Vector3 target = body.position + movement;
        target.x = Mathf.Clamp(target.x, -limit, limit);
        target.z = Mathf.Clamp(target.z, -limit, limit);
        body.MovePosition(target);
    }

    static bool RollPressed()
    {
        var keyboard = Keyboard.current;
        return keyboard != null && keyboard.spaceKey.wasPressedThisFrame;
    }

    void StartRoll()
    {
        IsRolling = true;
        rollTime = 0f;
        cooldownTimer = rollCooldown;
        rollDirection = Vector3.ProjectOnPlane(body.rotation * Vector3.forward, Vector3.up).normalized;
        RollStarted?.Invoke();
    }

    static Vector3 ReadArrows()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return Vector3.zero;

        var direction = Vector3.zero;
        if (keyboard.leftArrowKey.isPressed) direction.x -= 1f;
        if (keyboard.rightArrowKey.isPressed) direction.x += 1f;
        if (keyboard.downArrowKey.isPressed) direction.z -= 1f;
        if (keyboard.upArrowKey.isPressed) direction.z += 1f;
        return direction.normalized;
    }

    void AnimateWalk()
    {
        bool walking = moveInput != Vector3.zero && !IsRolling;
        walkAmount = Mathf.MoveTowards(walkAmount, walking ? 1f : 0f, Time.deltaTime * 8f);
        if (walking)
        {
            walkPhase += Time.deltaTime * swingSpeed;
            int step = Mathf.FloorToInt(walkPhase / Mathf.PI);
            if (step != stepCount)
            {
                stepCount = step;
                KickDust(step % 2 == 0 ? leftLeg : rightLeg);
            }
        }

        float swing = Mathf.Sin(walkPhase) * swingAngle * walkAmount;
        float lift = Mathf.Abs(Mathf.Sin(walkPhase));
        float stretch = (lift - 0.5f) * squash * walkAmount + Mathf.Sin(Time.time * 2.5f) * 0.012f;
        visual.localPosition = Vector3.up * (lift * bounceHeight * walkAmount);
        visual.localScale = Vector3.Scale(visualScale, new Vector3(1f - stretch * 0.5f, 1f + stretch, 1f - stretch * 0.5f));
        visual.localRotation = Quaternion.Euler(leanAngle * walkAmount, 0f, 0f);
        leftLeg.localRotation = Quaternion.Euler(swing, 0f, 0f);
        rightLeg.localRotation = Quaternion.Euler(-swing, 0f, 0f);
        leftArm.localRotation = Quaternion.Euler(-swing, 0f, 0f);
        rightArm.localRotation = Quaternion.Euler(swing, 0f, 0f);
    }

    /// <summary>Adds the roll on top of the pose set by AnimateWalk.</summary>
    void AnimateRoll()
    {
        // Between physics steps the time runs on, so the turn stays smooth at any frame rate.
        float t = IsRolling ? Mathf.Clamp01((rollTime + Time.time - Time.fixedTime) / rollDuration) : 0f;
        float sink = SamplePose(RollHeadSink, t);
        float tuck = SamplePose(RollLegTuck, t);

        for (int i = 0; i < headParts.Length; i++)
            headParts[i].localPosition = headRest[i] + Vector3.down * sink;
        leftLeg.localPosition = leftLegRest + Vector3.up * tuck;
        rightLeg.localPosition = rightLegRest + Vector3.up * tuck;
        if (!IsRolling) return;

        // Turn around the middle of head and body instead of the feet.
        Quaternion turn = Quaternion.AngleAxis(SamplePose(RollAngle, t), Vector3.right);
        Vector3 middle = Vector3.up * ((UprightMiddle - sink * 0.5f) * visualScale.y);
        Vector3 height = Vector3.up * (SamplePose(RollHeight, t) * visualScale.y);
        visual.localPosition = height + turn * (visual.localPosition - middle);
        visual.localRotation = turn * visual.localRotation;
    }

    /// <summary>Smooth curve that passes exactly through every drawn pose.</summary>
    static float SamplePose(float[] poses, float t)
    {
        int last = poses.Length - 1;
        float position = t * last;
        int i = Mathf.Min((int)position, last - 1);
        float from = poses[i], to = poses[i + 1];
        float slopeIn = i > 0 ? (to - poses[i - 1]) * 0.5f : to - from;
        float slopeOut = i + 2 <= last ? (poses[i + 2] - from) * 0.5f : to - from;
        float u = position - i;
        return Mathf.Lerp(from, to, u * u * (3f - 2f * u))
            + u * (1f - u) * ((1f - u) * slopeIn - u * slopeOut);
    }

    void KickDust(Transform leg)
    {
        Vector3 foot = leg.position;
        foot.y = 0.08f;
        footDust.transform.position = foot;
        footDust.Emit(dustPerStep);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.TryGetComponent(out Battery battery))
        {
            game.CollectBattery(battery);
        }
        else if (!IsRolling && !shield.IsActive && safeTimer <= 0f && other.TryGetComponent(out Barrel _))
        {
            game.LoseLife();
            if (!game.IsGameOver) safeTimer = safeTimeAfterHit;
        }
    }

    void SetVisible(bool visible)
    {
        foreach (var r in renderers) r.enabled = visible;
    }
}
