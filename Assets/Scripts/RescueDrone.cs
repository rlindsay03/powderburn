using System.Collections;
using UnityEngine;

public class RescueDrone : MonoBehaviour
{
    public BoardController board;
    public TrickSystem tricks;
    [Tooltip("Optional scene object to use as the drone (art pass). Empty = greybox cube.")]
    public Transform droneModel;
    public Material droneMaterial;

    [Header("Timing")]
    public float arriveTime = 1.2f;
    public float carryTime = 2f;
    public float lowerTime = 1f;
    public float leaveTime = 0.8f;

    [Header("Shape")]
    public float arriveHeight = 30f;
    public float carryHeight = 15f;
    public float carryArc = 10f;
    public float ropeLength = 2.5f;

    public bool Active { get; private set; }

    Rigidbody rb;
    Transform rope;
    Vector3 hookOffset;

    void Awake()
    {
        rb = board.GetComponent<Rigidbody>();
        hookOffset = Vector3.up * (1.8f + ropeLength);

        if (droneModel == null) droneModel = MakeCube("RescueDrone", new Vector3(2.5f, 0.6f, 2.5f));
        rope = MakeCube("RescueRope", Vector3.one);
        SetVisible(false);
    }

    public void Begin()
    {
        if (!Active) StartCoroutine(Rescue());
    }

    IEnumerator Rescue()
    {
        Active = true;

        if (board.score != null && !board.IsCrashed) board.score.ApplyWipeoutPenalty();
        PromptDisplay.Show("<b>SKI PATROL INCOMING!</b>", arriveTime + carryTime + lowerTime);

        board.enabled = false;
        tricks.enabled = false;
        rb.linearVelocity = Vector3.zero;
        var oldMode = rb.collisionDetectionMode;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        rb.isKinematic = true;

        Vector3 pickup = rb.position;
        Vector3 dropoff = board.SpawnPosition;
        Vector3 carryEnd = dropoff + Vector3.up * carryHeight;
        SetVisible(true);

        for (float t = 0f; t < arriveTime; t += Time.deltaTime)
        {
            float k = Smooth(t / arriveTime);
            droneModel.position = Vector3.Lerp(pickup + Vector3.up * arriveHeight, pickup + hookOffset, k);
            UpdateRope();
            yield return null;
        }

        for (float t = 0f; t < carryTime; t += Time.deltaTime)
        {
            float k = Smooth(t / carryTime);
            Vector3 p = Vector3.Lerp(pickup, carryEnd, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * carryArc;
            MoveRider(p);
            yield return null;
        }

        for (float t = 0f; t < lowerTime; t += Time.deltaTime)
        {
            MoveRider(Vector3.Lerp(carryEnd, dropoff, Smooth(t / lowerTime)));
            yield return null;
        }

        rb.isKinematic = false;
        rb.collisionDetectionMode = oldMode;
        tricks.enabled = true;      
        board.enabled = true;
        board.Respawn(false);       
        Active = false;

        rope.gameObject.SetActive(false);
        Vector3 leaveFrom = droneModel.position;
        for (float t = 0f; t < leaveTime; t += Time.deltaTime)
        {
            droneModel.position = Vector3.Lerp(leaveFrom, leaveFrom + Vector3.up * arriveHeight, Smooth(t / leaveTime));
            yield return null;
        }
        SetVisible(false);
    }

    void MoveRider(Vector3 p)
    {
        rb.position = p;
        board.transform.position = p;
        droneModel.position = p + hookOffset;
        UpdateRope();
    }

    void UpdateRope()
    {
        Vector3 top = droneModel.position;
        Vector3 bottom = board.transform.position + Vector3.up * 1.8f;
        Vector3 d = bottom - top;
        rope.position = (top + bottom) * 0.5f;
        rope.rotation = Quaternion.FromToRotation(Vector3.forward, d.sqrMagnitude > 0.0001f ? d.normalized : Vector3.down);
        rope.localScale = new Vector3(0.08f, 0.08f, d.magnitude);
    }

    void SetVisible(bool on)
    {
        droneModel.gameObject.SetActive(on);
        rope.gameObject.SetActive(on);
    }

    Transform MakeCube(string objName, Vector3 scale)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(go.GetComponent<Collider>());
        go.name = objName;
        go.transform.localScale = scale;
        if (droneMaterial != null) go.GetComponent<Renderer>().sharedMaterial = droneMaterial;
        return go.transform;
    }

    static float Smooth(float x) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(x));
}