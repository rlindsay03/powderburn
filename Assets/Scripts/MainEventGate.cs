using UnityEngine;

[RequireComponent(typeof(Collider))]
public class MainEventGate : MonoBehaviour
{
    void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<BoardController>() == null) return;
        var run = FindFirstObjectByType<RunManager>();
        if (run != null) run.StartMainEvent();
    }
}