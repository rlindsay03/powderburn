using UnityEngine;

public class Obstacle : MonoBehaviour
{
    public float crashSpeed = 6f;

    void OnCollisionEnter(Collision collision)
    {
        var board = collision.collider.GetComponentInParent<BoardController>();
        if (board != null && collision.relativeVelocity.magnitude >= crashSpeed) board.Crash();
    }
}
