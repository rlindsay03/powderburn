using System;
using UnityEngine;

public class ScoreManager : MonoBehaviour
{
    public BoardController board;

    [Header("Boost")]
    public float maxBoost = 100f;
    [Tooltip("Boost gained per base trick point (1000 pts * 0.04 = 40 boost)")]
    public float boostPerPoint = 0.04f;
    public float startBoost = 0f;

    [Header("Combo")]
    [Tooltip("Seconds on the ground before the multiplier resets")]
    public float comboWindow = 2.5f;
    public int maxMultiplier = 5;

    public int Score { get; private set; }
    public int Multiplier { get; private set; } = 1;
    public float Boost { get; private set; }
    public float Boost01 => maxBoost > 0f ? Boost / maxBoost : 0f;
    public float ComboTimer01 => Multiplier > 1 ? Mathf.Clamp01(comboTimer / comboWindow) : 0f;

    public event Action<string, int, int> OnTrickScored;   
    public event Action OnComboBroken;

    float comboTimer;

    void Awake()
    {
        Boost = startBoost;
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
        int awarded = basePoints * Multiplier;
        Score += awarded;
        Boost = Mathf.Min(maxBoost, Boost + basePoints * boostPerPoint);
        OnTrickScored?.Invoke(trickName, awarded, Multiplier);

        Multiplier = Mathf.Min(maxMultiplier, Multiplier + 1);
        comboTimer = comboWindow;
    }

    public void AddBonus(string label, int points)
    {
        Score += points;
        OnTrickScored?.Invoke(label, points, 1);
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
        bool had = Multiplier > 1;
        Multiplier = 1;
        comboTimer = 0f;
        if (had) OnComboBroken?.Invoke();
    }

    public void ResetRun()
    {
        Score = 0;
        Multiplier = 1;
        comboTimer = 0f;
        Boost = startBoost;
    }
}
