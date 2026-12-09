using UnityEngine;

[RequireComponent(typeof(Collider))]
public class Ring : MonoBehaviour
{
    public int points = 250;
    public float boost = 20f;
    public float cooldown = 1f;
    public float spinSpeed = 45f;

    public bool countsForScore = true;
    bool collected;

    float lastHit = -99f;

    void Update()
    {
        transform.Rotate(0f, 0f, spinSpeed * Time.deltaTime, Space.Self);
    }

    void OnTriggerEnter(Collider other)
    {
        if (Time.time - lastHit < cooldown) return;
        var board = other.GetComponentInParent<BoardController>();
        if (board == null || board.score == null) return;

        lastHit = Time.time;
        board.score.CollectRing(points, countsForScore && !collected);
        board.score.AddBoost(boost);
        if (countsForScore) collected = true;
    }
}
