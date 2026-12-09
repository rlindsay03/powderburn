using System;
using System.Collections.Generic;
using UnityEngine;

public class ScoreManager : MonoBehaviour
{
    public BoardController board;

    [Header("boost")]
    public float maxBoost = 100f;
    public float boostPerPoint = 0.04f;
    public float startBoost = 0f;

    [Header("combo")]
    public float comboWindow = 2.5f;
    public int maxMultiplier = 5;

    [Header("trick variety")]
    public int repeatMemory = 5;
    [Range(0f, 1f)] public float repeatPointScale = 0.5f;

    [Header("wipeouts")]
    public int wipeoutPenalty = 500;

    public int Score { get; private set; }
    public int LastPenalty { get; private set; }
    public int RingsCollected { get; private set; }
    public int TotalRings { get; private set; }
    public float RingPercent => TotalRings > 0 ? (float)RingsCollected / TotalRings : 1f;
    public int Multiplier { get; private set; } = 1;
    public float Boost { get; private set; }
    public float Boost01 => maxBoost > 0f ? Boost / maxBoost : 0f;

    public event Action<string, int, int> OnTrickScored;
    public event Action<int> OnPenalty;

    readonly List<string> recentTricks = new List<string>();
    float comboTimer;

    void Awake()
    {
        Boost = startBoost;
        foreach (Ring r in FindObjectsByType<Ring>(FindObjectsSortMode.None))
            if (r.countsForScore) TotalRings++;
    }

    void Update()
    {
        if (Multiplier > 1 && board != null && board.IsGrounded)
        {
            comboTimer -= Time.deltaTime;
            if (comboTimer <= 0f) Multiplier = 1;
        }
    }

    public void AddTrick(string trickName, int basePoints)
    {
        int repeats = 0;
        foreach (string t in recentTricks)
            if (t == trickName) repeats++;

        int adjusted = Mathf.RoundToInt(basePoints * Mathf.Pow(repeatPointScale, repeats));
        int awarded = adjusted * Multiplier;
        Score += awarded;
        Boost = Mathf.Min(maxBoost, Boost + adjusted * boostPerPoint);

        string label = repeats > 0 ? $"{trickName} <size=60%>(REPEAT)</size>" : trickName;
        OnTrickScored?.Invoke(label, awarded, Multiplier);

        if (repeats == 0) Multiplier = Mathf.Min(maxMultiplier, Multiplier + 1);
        comboTimer = comboWindow;

        recentTricks.Add(trickName);
        if (recentTricks.Count > repeatMemory) recentTricks.RemoveAt(0);
    }

    public void CollectRing(int points, bool counts)
    {
        if (counts)
        {
            RingsCollected++;
            Score += points;
            OnTrickScored?.Invoke($"RING  {RingsCollected}/{TotalRings}", points, 1);
        }
        if (Multiplier > 1) comboTimer = comboWindow;
    }

    public void AddBoost(float amount)
    {
        Boost = Mathf.Clamp(Boost + amount, 0f, maxBoost);
    }

    public bool TrySpendBoost(float amount)
    {
        if (Boost <= 0f) return false;
        Boost = Mathf.Max(0f, Boost - amount);
        return true;
    }

    public void BreakCombo()
    {
        Multiplier = 1;
        comboTimer = 0f;
    }

    public void ApplyWipeoutPenalty()
    {
        LastPenalty = Mathf.Min(Score, wipeoutPenalty);
        Score -= LastPenalty;
        BreakCombo();
        OnPenalty?.Invoke(LastPenalty);
    }

    public void ResetScore()
    {
        Score = 0;
        Multiplier = 1;
        comboTimer = 0f;
        RingsCollected = 0;
        recentTricks.Clear();
    }
}