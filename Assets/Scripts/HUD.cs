using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HUD : MonoBehaviour
{
    public BoardController board;
    public ScoreManager score;
    public TrickSystem tricks;

    public TMP_Text scoreText;
    public TMP_Text multiplierText;
    public TMP_Text speedText;
    public TMP_Text trickText;
    public TMP_Text ringsText;
    public TMP_Text grabText;

    [Tooltip("UI Image with Image Type = Filled, Fill Method = Horizontal")]
    public Image boostFill;

    public float popupTime = 1.6f;
    float popupTimer;

    void OnEnable()
    {
        score.OnTrickScored += ShowTrick;
        tricks.OnBail += ShowBail;
        score.OnPenalty += ShowPenalty;
    }

    void OnDisable()
    {
        score.OnTrickScored -= ShowTrick;
        tricks.OnBail -= ShowBail;
        score.OnPenalty -= ShowPenalty;
    }

    void Update()
    {
        scoreText.text = score.Score.ToString("N0");
        multiplierText.text = score.Multiplier > 1 ? $"x{score.Multiplier}" : "";
        speedText.text = $"{board.Speed * 3.6f:0} KM/H";
        if (boostFill != null) boostFill.fillAmount = score.Boost01;
        
        if (ringsText != null) ringsText.text = $"RINGS {score.RingsCollected}/{score.TotalRings}";

        if (grabText != null) grabText.text = tricks.CurrentGrab > 0 ? $"{TrickSystem.GrabNames[tricks.CurrentGrab - 1]}!" : "";

        if (popupTimer > 0f)
        {
            popupTimer -= Time.deltaTime;
            trickText.alpha = Mathf.Clamp01(popupTimer / 0.4f);
        }
        else
        {
            trickText.alpha = 0f;
        }
    }

    void ShowTrick(string trickName, int points, int multiplier)
    {
        trickText.text = multiplier > 1
            ? $"{trickName}\n+{points:N0}  (x{multiplier})"
            : $"{trickName}\n+{points:N0}";
        popupTimer = popupTime;
        trickText.alpha = 1f;
    }

    string PenaltyText(int amount) => amount > 0 ? $"  <color=#FF4040>-{amount:N0}</color>" : "";

    void ShowPenalty(int amount)
    {
        trickText.text = $"WIPEOUT!{PenaltyText(amount)}";
        popupTimer = popupTime;
        trickText.alpha = 1f;
    }

    void ShowBail(string reason)
    {
        trickText.text = $"WIPEOUT!{PenaltyText(score.LastPenalty)}\n<size=60%>{reason}</size>";
        popupTimer = popupTime;
        trickText.alpha = 1f;
    }
}
