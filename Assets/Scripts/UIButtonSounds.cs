using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UIButtonSounds : MonoBehaviour
{
    public AudioClip clickSound;
    public AudioClip selectSound;
    [Range(0f, 1f)] public float volume = 0.8f;

    AudioSource src;

    void Awake()
    {
        src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.spatialBlend = 0f;
        src.ignoreListenerPause = true;   

        foreach (Button b in GetComponentsInChildren<Button>(true))
        {
            b.onClick.AddListener(PlayClick);

            EventTrigger trigger = b.GetComponent<EventTrigger>();
            if (trigger == null) trigger = b.gameObject.AddComponent<EventTrigger>();
            AddTrigger(trigger, EventTriggerType.Select);        
            AddTrigger(trigger, EventTriggerType.PointerEnter);  
        }
    }

    void AddTrigger(EventTrigger trigger, EventTriggerType type)
    {
        var entry = new EventTrigger.Entry { eventID = type };
        entry.callback.AddListener(_ => PlaySelect());
        trigger.triggers.Add(entry);
    }

    void PlayClick()
    {
        if (clickSound != null) src.PlayOneShot(clickSound, volume);
    }

    void PlaySelect()
    {
        if (selectSound != null) src.PlayOneShot(selectSound, volume * 0.6f);
    }
}