using System;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class BoardController : MonoBehaviour
{
    [Header("References")]
    public ScoreManager score;
    public RescueDrone rescue;

    [Header("Ground Check")]
    [Tooltip("Everything except the Player layer")]
    public LayerMask groundMask = ~0;
    public float groundCheckRadius = 0.3f;
    public float groundCheckDistance = 0.35f;
    public float maxGroundAngle = 60f;
    [Tooltip("Air shorter than this is just a bump, not a jump")]
    public float minAirTime = 0.2f;

    [Header("Speed")]
    public float maxSpeed = 30f;
    public float rollingDrag = 0.1f;
    public float tuckDrag = 0.02f;
    public float brakeDrag = 1.0f;
    public float pushAccel = 5f;
    public float pushBelowSpeed = 6f;
    public float stickForce = 20f;
    public float extraAirGravity = 10f;

    [Tooltip("Hard limit on horizontal speed, ground or air (m/s)")]
    public float absoluteMaxSpeed = 45f;
    [Tooltip("Terminal falling speed (m/s)")]
    public float maxFallSpeed = 35f;
    [Tooltip("How hard you slow down when over the speed cap")]
    public float overspeedDecel = 25f;

    [Header("Carving")]
    public float turnSpeed = 100f;
    [Range(0f, 1f)] public float tuckTurnMultiplier = 0.5f;
    [Tooltip("How quickly sideways sliding is removed")]
    public float grip = 6f;
    [Tooltip("How much sideways speed turns into forward speed when carving")]
    [Range(0f, 1f)] public float carveRetention = 0.85f;
    [Tooltip("Max degrees the rider can face away from downhill (+Z). Stops riding back up the course.")]
    public float maxHeadingAngle = 75f;

    [Header("Out of Bounds")]
    [Tooltip("Airborne longer than this = flew off the map, respawn")]
    public float maxAirTime = 8f;

    [Header("Boost")]
    public float boostMaxSpeed = 40f;
    public float boostAccel = 15f;
    public float boostDrainPerSecond = 30f;

    [Header("Jump")]
    public float minJump = 4f;
    public float maxJump = 9f;
    public float maxChargeTime = 0.6f;
    [Tooltip("You can still release jump this long after leaving a ramp lip")]
    public float lateJumpWindow = 0.15f;

    [Header("Crash")]
    public float crashStunTime = 1.5f;
    [Range(0f, 1f)] public float crashSpeedKeep = 0.3f;

    public event Action OnTakeoff;
    public event Action<float> OnLand;   
    public event Action OnCrash;
    public event Action OnRespawn;
    public event Action OnJump;

    public bool IsGrounded { get; private set; }
    public bool IsCrashed { get; private set; }
    public bool IsBoosting { get; private set; }
    public bool IsCharging { get; private set; }
    public float ChargePercent => maxChargeTime > 0f ? chargeTime / maxChargeTime : 0f;
    public float Speed => rb != null ? rb.linearVelocity.magnitude : 0f;
    public Vector3 Heading => heading;
    public Vector3 GroundNormal { get; private set; } = Vector3.up;
    public Vector3 SpawnPosition => spawnPos;

    Rigidbody rb;
    Vector3 heading;
    float chargeTime, crashTimer, groundLockTimer, airTimer;
    bool jumpQueued, wasGrounded, tookOff, jumpedThisAir;
    Vector3 spawnPos;
    Quaternion spawnRot;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.freezeRotation = true;          
        rb.useGravity = false;             
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        var col = GetComponent<Collider>();
        if (col != null)
        {
            col.material = new PhysicsMaterial("Frictionless")
            {
                dynamicFriction = 0f,
                staticFriction = 0f,
                bounciness = 0f,
                frictionCombine = PhysicsMaterialCombine.Minimum,
                bounceCombine = PhysicsMaterialCombine.Minimum
            };
        }

        heading = FlatForward(transform.rotation);
        spawnPos = transform.position;
        spawnRot = transform.rotation;
    }

    void Update()
    {
        if (RiderInput.ResetPressed) { OutOfBounds(); return; }

        if (IsCrashed)
        {
            crashTimer -= Time.deltaTime;
            if (crashTimer <= 0f) IsCrashed = false;
            IsCharging = false;
            chargeTime = 0f;
            return;
        }

        bool canPop = IsGrounded || (!jumpedThisAir && airTimer < lateJumpWindow);
        if (RiderInput.Jump && canPop)
        {
            IsCharging = true;
            chargeTime = Mathf.Min(chargeTime + Time.deltaTime, maxChargeTime);
        }
        else if (IsCharging)
        {
            if (canPop) jumpQueued = true;
            else chargeTime = 0f;
            IsCharging = false;
        }
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        GroundCheck(dt);
        IsBoosting = false;

        if (IsGrounded) GroundMove(dt);
        else AirMove(dt);

        if (jumpQueued) DoJump();
        UpdateAirState(dt);
    }

    void GroundCheck(float dt)
    {
        if (groundLockTimer > 0f)
        {
            groundLockTimer -= dt;
            IsGrounded = false;
            return;
        }

        const float originHeight = 0.5f;
        Vector3 origin = rb.position + Vector3.up * originHeight;
        float dist = originHeight - groundCheckRadius + groundCheckDistance;

        if (Physics.SphereCast(origin, groundCheckRadius, Vector3.down, out RaycastHit hit, dist,
                groundMask, QueryTriggerInteraction.Ignore)
            && Vector3.Angle(hit.normal, Vector3.up) <= maxGroundAngle)
        {
            IsGrounded = true;
            GroundNormal = hit.normal;
        }
        else
        {
            IsGrounded = false;
            GroundNormal = Vector3.up;
        }
    }

    void GroundMove(float dt)
    {
        float steer = IsCrashed ? 0f : RiderInput.Steer;
        float lean = IsCrashed ? 0f : RiderInput.Lean;
        bool tuck = lean > 0.5f;
        bool brake = lean < -0.5f || IsCrashed;

        float turn = turnSpeed * (tuck ? tuckTurnMultiplier : 1f);
        heading = Quaternion.AngleAxis(steer * turn * dt, Vector3.up) * heading;
        float yaw = Vector3.SignedAngle(Vector3.forward, heading, Vector3.up);
        if (Mathf.Abs(yaw) > maxHeadingAngle)
            heading = Quaternion.AngleAxis(Mathf.Sign(yaw) * maxHeadingAngle, Vector3.up) * Vector3.forward;
        Vector3 fwd = Vector3.ProjectOnPlane(heading, GroundNormal).normalized;

        Vector3 v = rb.linearVelocity;

        float into = Vector3.Dot(v, GroundNormal);
        float spd = v.magnitude;
        if (into < 0f && -into < spd * 0.5f)
        {
            v = Vector3.ProjectOnPlane(v, GroundNormal);
            if (v.sqrMagnitude > 0.0001f) v = v.normalized * Mathf.Min(spd, boostMaxSpeed);
        }

        Vector3 vNormal = Vector3.Project(v, GroundNormal);
        Vector3 vPlane = v - vNormal;
        float fwdSpeed = Vector3.Dot(vPlane, fwd);
        Vector3 vLat = vPlane - fwd * fwdSpeed;

        float gripT = 1f - Mathf.Exp(-grip * dt);
        Vector3 removed = vLat * gripT;
        vLat -= removed;
        fwdSpeed += (fwdSpeed >= 0f ? 1f : -1f) * removed.magnitude * carveRetention;

        fwdSpeed += Vector3.Dot(Physics.gravity, fwd) * dt;

        float drag = brake ? brakeDrag : (tuck ? tuckDrag : rollingDrag);
        fwdSpeed /= 1f + drag * dt;

        if (!brake && fwdSpeed < pushBelowSpeed) fwdSpeed += pushAccel * dt;

        if (!IsCrashed && RiderInput.Boost && score != null && score.TrySpendBoost(boostDrainPerSecond * dt))
        {
            if (fwdSpeed < boostMaxSpeed) fwdSpeed += boostAccel * dt;
            IsBoosting = true;
        }

        float cap = IsBoosting ? boostMaxSpeed : maxSpeed;
        if (fwdSpeed > cap) fwdSpeed = Mathf.MoveTowards(fwdSpeed, cap, overspeedDecel * dt);
        fwdSpeed = Mathf.Min(fwdSpeed, absoluteMaxSpeed);
        
        rb.linearVelocity = fwd * fwdSpeed + vLat + vNormal;
        rb.AddForce(-GroundNormal * stickForce, ForceMode.Acceleration);

        Quaternion target = Quaternion.LookRotation(fwd, GroundNormal);
        rb.MoveRotation(Quaternion.Slerp(rb.rotation, target, 1f - Mathf.Exp(-15f * dt)));
    }

    void AirMove(float dt)
    {
        rb.AddForce(Physics.gravity + Vector3.down * extraAirGravity, ForceMode.Acceleration);
        Vector3 v = rb.linearVelocity;
        if (v.y < -maxFallSpeed) v.y = -maxFallSpeed;
        Vector3 flat = new Vector3(v.x, 0f, v.z);
        if (flat.magnitude > absoluteMaxSpeed) flat = flat.normalized * absoluteMaxSpeed;
        rb.linearVelocity = new Vector3(flat.x, v.y, flat.z);

        Quaternion target = Quaternion.LookRotation(heading, Vector3.up);
        rb.MoveRotation(Quaternion.Slerp(rb.rotation, target, 1f - Mathf.Exp(-5f * dt)));
    }

    void DoJump()
    {
        jumpQueued = false;
        float t = Mathf.Clamp01(chargeTime / maxChargeTime);
        chargeTime = 0f;
        float force = Mathf.Lerp(minJump, maxJump, t);

        Vector3 v = rb.linearVelocity;
        Vector3 dir = IsGrounded ? (GroundNormal + Vector3.up).normalized : Vector3.up;
        if (!IsGrounded && v.y < 0f) v.y = 0f;
        rb.linearVelocity = v + dir * force;

        IsGrounded = false;
        groundLockTimer = 0.15f;
        jumpedThisAir = true;
        OnJump?.Invoke();
        if (!tookOff)
        {
            tookOff = true;
            OnTakeoff?.Invoke();
        }
    }

    void UpdateAirState(float dt)
    {
        if (IsGrounded)
        {
            if (!wasGrounded && tookOff) OnLand?.Invoke(airTimer);
            tookOff = false;
            jumpedThisAir = false;
            airTimer = 0f;
            if (airTimer > maxAirTime)
            {
                OutOfBounds();
                return;
            }
        }
        else
        {
            airTimer += dt;
            if (!tookOff && airTimer >= minAirTime)
            {
                tookOff = true;
                OnTakeoff?.Invoke();
            }
        }
        wasGrounded = IsGrounded;
    }

    public void Crash()
    {
        if (IsCrashed) return;
        IsCrashed = true;
        crashTimer = crashStunTime;
        rb.linearVelocity *= crashSpeedKeep;
        IsCharging = false;
        chargeTime = 0f;
        jumpQueued = false;
        if (score != null) score.ApplyWipeoutPenalty();
        OnCrash?.Invoke();
    }

    public void OutOfBounds()
    {
        if (rescue != null) rescue.Begin();
        else Respawn();
    }

    public void SetRespawn(Vector3 pos, Quaternion rot)
    {
        spawnPos = pos;
        spawnRot = rot;
    }

    public void Respawn(bool penalize = true)
    {
        bool wasCrashed = IsCrashed;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.position = spawnPos;
        rb.rotation = spawnRot;
        transform.SetPositionAndRotation(spawnPos, spawnRot);
        heading = FlatForward(spawnRot);

        IsCrashed = false;
        IsCharging = false;
        jumpQueued = false;
        chargeTime = 0f;
        tookOff = false;
        jumpedThisAir = false;
        airTimer = 0f;
        wasGrounded = false;

        if (score != null)
        {
            if (penalize && !wasCrashed) score.ApplyWipeoutPenalty();
            else score.BreakCombo();
        }
        OnRespawn?.Invoke();
    }

    static Vector3 FlatForward(Quaternion r)
    {
        Vector3 f = Vector3.ProjectOnPlane(r * Vector3.forward, Vector3.up);
        return f.sqrMagnitude > 0.001f ? f.normalized : Vector3.forward;
    }
}
