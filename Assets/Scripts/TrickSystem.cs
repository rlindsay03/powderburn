using System;
using System.Collections.Generic;
using UnityEngine;

public class TrickSystem : MonoBehaviour
{
    [Header("References")]
    public BoardController board;
    public ScoreManager score;
    [Tooltip("Child object holding the rider + board meshes, pivot at body center")]
    public Transform visual;
    [Tooltip("Optional - for the art pass")]
    public Animator animator;

    [Header("Rotation")]
    public float spinSpeed = 540f;
    public float flipSpeed = 360f;
    [Tooltip("Degrees away from clean you can still land")]
    public float landingTolerance = 45f;
    [Tooltip("Deg/sec the rider auto-rotates toward a clean landing when you let go (0 = off)")]
    public float landingAssist = 180f;
    [Tooltip("If you're holding steer/lean at takeoff, you must let go before it starts a spin/flip")]
    public bool requireNeutralOnTakeoff = true;

    [Header("Scoring")]
    public int pointsPer180 = 150;
    public int pointsPerFlip = 500;
    public int grabPointsPerSecond = 300;
    public int airPointsPerSecond = 60;
    public float minGrabTime = 0.2f;
    public float maxGrabTime = 1.5f;
    public float bigAirTime = 1.2f;
    [Tooltip("Multiplier when a trick mixes 2+ of spin / flip / grab")]
    public float mixedTrickBonus = 1.5f;

    public static readonly string[] GrabNames = { "INDY", "METHOD", "MELON" };

    [Header("Grab Tweaks")]
    [Tooltip("Extra tilt (degrees) applied to rider + board for each grab: INDY, METHOD, MELON")]
    public Vector3[] grabTweaks = { new Vector3(-15f, 0f, 25f), new Vector3(0f, 30f, -35f), new Vector3(25f, -20f, 0f) };
    public float grabTweakSpeed = 6f;
    float grabBlend;
    int lastGrab;

    public event Action<string> OnBail;   

    public bool InTrick { get; private set; }
    public int CurrentGrab { get; private set; }

    float spinDeg, flipDeg, stanceYaw;
    bool spinArmed, flipArmed;
    readonly float[] grabTime = new float[3];

    void OnEnable()
    {
        board.OnTakeoff += HandleTakeoff;
        board.OnLand += HandleLand;
        board.OnRespawn += HandleRespawn;
    }

    void OnDisable()
    {
        board.OnTakeoff -= HandleTakeoff;
        board.OnLand -= HandleLand;
        board.OnRespawn -= HandleRespawn;
    }

    void Update()
    {
        float dt = Time.deltaTime;

        if (board.IsCrashed)
        {
            InTrick = false;
            CurrentGrab = 0;
            Quaternion fallen = Quaternion.Euler(0f, stanceYaw, 75f);
            visual.localRotation = Quaternion.Slerp(visual.localRotation, fallen, 1f - Mathf.Exp(-10f * dt));
        }
        else if (InTrick)
        {
            float steer = RiderInput.Steer;
            float lean = RiderInput.Lean;
            if (!spinArmed && Mathf.Abs(steer) < 0.3f) spinArmed = true;
            if (!flipArmed && Mathf.Abs(lean) < 0.3f) flipArmed = true;
            if (!spinArmed) steer = 0f;
            if (!flipArmed) lean = 0f;

            spinDeg += steer * spinSpeed * dt;
            flipDeg += lean * flipSpeed * dt;

            if (landingAssist > 0f)
            {
                if (Mathf.Abs(steer) < 0.1f)
                    spinDeg = Mathf.MoveTowards(spinDeg, Mathf.Round(spinDeg / 180f) * 180f, landingAssist * dt);
                if (Mathf.Abs(lean) < 0.1f)
                    flipDeg = Mathf.MoveTowards(flipDeg, Mathf.Round(flipDeg / 360f) * 360f, landingAssist * dt);
            }

            CurrentGrab = RiderInput.Grab;
            if (CurrentGrab > 0) grabTime[CurrentGrab - 1] += dt;

            if (CurrentGrab > 0) lastGrab = CurrentGrab;
            grabBlend = Mathf.MoveTowards(grabBlend, CurrentGrab > 0 ? 1f : 0f, grabTweakSpeed * dt);
            Quaternion tweak = lastGrab > 0
                ? Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(grabTweaks[lastGrab - 1]), grabBlend)
                : Quaternion.identity;

            visual.localRotation = Quaternion.AngleAxis(flipDeg, Vector3.right)
                                 * Quaternion.AngleAxis(stanceYaw + spinDeg, Vector3.up)
                                 * tweak;
        }
        else
        {
            CurrentGrab = 0;
            Quaternion neutral = Quaternion.Euler(0f, stanceYaw, 0f);
            visual.localRotation = Quaternion.Slerp(visual.localRotation, neutral, 1f - Mathf.Exp(-20f * dt));
        }

        UpdateAnimator();
    }

    void HandleTakeoff()
    {
        if (board.IsCrashed) return;
        InTrick = true;
        spinDeg = 0f;
        flipDeg = 0f;
        grabBlend = 0f;
        lastGrab = 0;
        Array.Clear(grabTime, 0, grabTime.Length);
        spinArmed = !requireNeutralOnTakeoff || Mathf.Abs(RiderInput.Steer) < 0.3f;
        flipArmed = !requireNeutralOnTakeoff || Mathf.Abs(RiderInput.Lean) < 0.3f;
    }

    void HandleLand(float airTime)
    {
        if (!InTrick) return;
        InTrick = false;
        if (board.IsCrashed) return;

        float cleanSpin = Mathf.Round(spinDeg / 180f) * 180f;
        float spinError = Mathf.Abs(spinDeg - cleanSpin);
        float flipError = Mathf.Abs(Mathf.DeltaAngle(flipDeg, 0f));
        bool stillGrabbing = CurrentGrab > 0;

        if (stillGrabbing || spinError > landingTolerance || flipError > landingTolerance)
        {
            string reason = stillGrabbing ? "Let go of the grab before landing!"
                          : flipError > landingTolerance ? "Land your flip upright!"
                          : "Finish your spin!";
            board.Crash();
            OnBail?.Invoke(reason);
            return;
        }

        int halfSpins = Mathf.RoundToInt(Mathf.Abs(cleanSpin) / 180f);
        int flips = Mathf.RoundToInt(Mathf.Abs(flipDeg) / 360f);
        var parts = new List<string>();
        int points = Mathf.RoundToInt(airTime * airPointsPerSecond);
        int kinds = 0;

        if (halfSpins > 0)
        {
            parts.Add($"{(spinDeg < 0f ? "FS" : "BS")} {halfSpins * 180}");
            points += halfSpins * pointsPer180;
            kinds++;
        }

        if (flips > 0)
        {
            string f = flipDeg > 0f ? "FRONTFLIP" : "BACKFLIP";
            parts.Add(flips == 1 ? f : flips == 2 ? $"DOUBLE {f}" : $"{flips}x {f}");
            points += flips * pointsPerFlip;
            kinds++;
        }

        bool anyGrab = false;
        for (int i = 0; i < grabTime.Length; i++)
        {
            if (grabTime[i] < minGrabTime) continue;
            parts.Add(GrabNames[i]);
            points += Mathf.RoundToInt(Mathf.Min(grabTime[i], maxGrabTime) * grabPointsPerSecond);
            anyGrab = true;
        }
        if (anyGrab) kinds++;

        if (kinds >= 2) points = Mathf.RoundToInt(points * mixedTrickBonus);

        if (parts.Count == 0)
        {
            if (airTime < bigAirTime) return;  
            parts.Add("BIG AIR");
        }

        stanceYaw = Mathf.Repeat(stanceYaw + cleanSpin, 360f);

        if (score != null) score.AddTrick(string.Join(" + ", parts), points);
    }

    void HandleRespawn()
    {
        InTrick = false;
        CurrentGrab = 0;
        stanceYaw = 0f;
        visual.localRotation = Quaternion.identity;
    }

    void UpdateAnimator()
    {
        if (animator == null) return;
        animator.SetBool("Grounded", board.IsGrounded);
        animator.SetBool("Crashed", board.IsCrashed);
        animator.SetBool("Charging", board.IsCharging);
        animator.SetInteger("Grab", CurrentGrab);
        animator.SetFloat("Speed", board.Speed);
    }
}
