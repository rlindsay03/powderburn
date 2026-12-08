using TMPro;
using UnityEngine;

public class PromptDisplay : MonoBehaviour
{
    public TMP_Text text;

    static PromptDisplay instance;
    float timer;

    void Awake()
    {
        instance = this;
        if (text != null) text.alpha = 0f;
    }

    public static void Show(string message, float duration)
    {
        if (instance == null || instance.text == null) return;
        instance.text.text = message;
        instance.timer = duration;
    }

    void Update()
    {
        if (text == null) return;
        if (timer > 0f)
        {
            timer -= Time.deltaTime;
            text.alpha = Mathf.Clamp01(timer / 0.5f);
        }
        else
        {
            text.alpha = 0f;
        }
    }
}
