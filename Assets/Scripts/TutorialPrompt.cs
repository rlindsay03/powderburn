using UnityEngine;

[RequireComponent(typeof(Collider))]
public class TutorialPrompt : MonoBehaviour
{
    [TextArea(2, 4)] public string message;
    public float duration = 5f;

    void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<BoardController>() == null) return;
        PromptDisplay.Show(message, duration);
    }
}
