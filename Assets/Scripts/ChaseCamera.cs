using UnityEngine;

[RequireComponent(typeof(Camera))]
public class ChaseCamera : MonoBehaviour
{
    public BoardController target;

    [Header("Placement")]
    public float distance = 6f;
    public float height = 2.5f;
    public float lookAhead = 4f;
    public float lookHeight = 1f;
    public float followSharpness = 10f;
    public float headingSharpness = 5f;
    [Tooltip("Everything except the Player layer")]
    public LayerMask collisionMask = ~0;

    [Header("FOV")]
    public float baseFov = 65f;
    public float maxSpeedFov = 80f;
    public float boostFovBonus = 8f;
    public float fovSharpness = 4f;

    Camera cam;
    Vector3 smoothHeading;

    void Start()
    {
        cam = GetComponent<Camera>();
        smoothHeading = target.Heading;
        transform.position = DesiredPosition();
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        smoothHeading = Vector3.Slerp(smoothHeading, target.Heading, 1f - Mathf.Exp(-headingSharpness * dt)).normalized;

        Vector3 desired = DesiredPosition();
        Vector3 pivot = target.transform.position + Vector3.up * lookHeight;
        Vector3 toCam = desired - pivot;
        float len = toCam.magnitude;
        if (len > 0.01f && Physics.SphereCast(pivot, 0.3f, toCam / len, out RaycastHit hit, len,
                collisionMask, QueryTriggerInteraction.Ignore))
        {
            desired = pivot + toCam / len * Mathf.Max(hit.distance, 1f);
        }

        transform.position = Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-followSharpness * dt));

        Vector3 lookAt = target.transform.position + smoothHeading * lookAhead + Vector3.up * lookHeight;
        transform.rotation = Quaternion.LookRotation(lookAt - transform.position, Vector3.up);

        float speedT = Mathf.InverseLerp(0f, target.maxSpeed, target.Speed);
        float fov = Mathf.Lerp(baseFov, maxSpeedFov, speedT) + (target.IsBoosting ? boostFovBonus : 0f);
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fov, 1f - Mathf.Exp(-fovSharpness * dt));
    }

    Vector3 DesiredPosition()
    {
        return target.transform.position - smoothHeading * distance + Vector3.up * height;
    }
}
