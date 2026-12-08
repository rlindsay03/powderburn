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
    [Tooltip("UI Image with Image Type = Filled, Fill Method = Horizontal")]
    public Image boostFill;

    public float popupTime = 1.6f;
    float popupTimer;

    void OnEnable()
    {
        score.OnTrickScored += ShowTrick;
        tricks.OnBail += ShowBail;
        board.OnCrash += ShowCrash;
    }

    void OnDisable()
    {
        score.OnTrickScored -= ShowTrick;
        tricks.OnBail -= ShowBail;
        board.OnCrash -= ShowCrash;
    }

    void Update()
    {
        scoreText.text = score.Score.ToString("N0");
        multiplierText.text = score.Multiplier > 1 ? $"x{score.Multiplier}" : "";
        speedText.text = $"{board.Speed * 3.6f:0} KM/H";
        if (boostFill != null) boostFill.fillAmount = score.Boost01;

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

    void ShowCrash()
    {
        trickText.text = "WIPEOUT!";
        popupTimer = popupTime;
        trickText.alpha = 1f;
    }

    void ShowBail(string reason)
    {
        trickText.text = $"WIPEOUT!\n<size=60%>{reason}</size>";
        popupTimer = popupTime;
        trickText.alpha = 1f;
    }
}
