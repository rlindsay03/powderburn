using UnityEngine;

[RequireComponent(typeof(Collider))]
public class Checkpoint : MonoBehaviour
{
    void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        var board = other.GetComponentInParent<BoardController>();
        if (board != null) board.SetRespawn(transform.position, transform.rotation);
    }
}
