using UnityEngine;

public class ChaseCamera : MonoBehaviour
{
    [Header("Target")]
    public Transform target;
    [Tooltip("Found automatically on the target if left empty.")]
    public PlayerGrabHandler grabHandler;

    [Header("Behind the player")]
    public float distance = 4f;
    public float height = 2.5f;
    [Tooltip("How far above the player's feet the camera aims.")]
    public float lookHeight = 0.8f;

    [Header("While grabbed (front view)")]
    public float grabDistance = 2.5f;
    public float grabHeight = 0.6f;
    public float grabLookHeight = 0.8f;

    [Header("Smoothing")]
    [Tooltip("How quickly the camera swings round behind you when you turn. Lower = stays tighter behind you, higher = lazier.")]
    public float yawSmoothTime = 0.2f;
    [Tooltip("How closely the camera's aim point follows the player.")]
    public float focusSmoothTime = 0.08f;
    [Tooltip("How long the swing between the normal view and the grabbed view takes.")]
    public float modeSmoothTime = 0.35f;

    [Header("Obstacles")]
    [Tooltip("Pull the camera in when something (a toy, a wall) is between it and the player.")]
    public bool avoidObstacles = true;
    public float collisionRadius = 0.25f;
    public LayerMask obstacleMask = ~0;

    float yaw, yawVelocity;
    float curDist, distVelocity;
    float curHeight, heightVelocity;
    float curLook, lookVelocity;
    Vector3 focus, focusVelocity;

    bool wasCarried;
    float grabYaw;

    void Start()
    {
        if (target == null)
        {
            Debug.LogWarning("ChaseCamera: Target is not assigned.", this);
            enabled = false;
            return;
        }

        if (grabHandler == null) grabHandler = target.GetComponent<PlayerGrabHandler>();
        if (grabHandler == null)
            Debug.LogWarning("ChaseCamera: no PlayerGrabHandler found on the target, so the grab view won't be used.", this);

        yaw = target.eulerAngles.y;
        curDist = distance;
        curHeight = height;
        curLook = lookHeight;
        focus = target.position + Vector3.up * curLook;
    }

    void LateUpdate()
    {
        bool carried = grabHandler != null && grabHandler.IsCarried;

        if (carried && !wasCarried) grabYaw = target.eulerAngles.y;
        wasCarried = carried;

        float targetYaw = carried ? grabYaw + 180f : target.eulerAngles.y;
        float targetDist = carried ? grabDistance : distance;
        float targetHeight = carried ? grabHeight : height;
        float targetLook = carried ? grabLookHeight : lookHeight;

        float yawTime = carried ? modeSmoothTime : yawSmoothTime;
        yaw = Mathf.SmoothDampAngle(yaw, targetYaw, ref yawVelocity, yawTime);
        curDist = Mathf.SmoothDamp(curDist, targetDist, ref distVelocity, modeSmoothTime);
        curHeight = Mathf.SmoothDamp(curHeight, targetHeight, ref heightVelocity, modeSmoothTime);
        curLook = Mathf.SmoothDamp(curLook, targetLook, ref lookVelocity, modeSmoothTime);

        Vector3 focusTarget = target.position + Vector3.up * curLook;
        focus = Vector3.SmoothDamp(focus, focusTarget, ref focusVelocity, focusSmoothTime);

        Vector3 pos = focus + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, curHeight - curLook, -curDist);
        if (avoidObstacles) pos = PullInFromObstacles(focus, pos);

        transform.position = pos;

        Vector3 lookDir = focus - pos;
        if (lookDir.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(lookDir, Vector3.up);
    }

    Vector3 PullInFromObstacles(Vector3 from, Vector3 to)
    {
        Vector3 dir = to - from;
        float dist = dir.magnitude;
        if (dist < 0.01f) return to;
        dir /= dist;

        if (Physics.SphereCast(from, collisionRadius, dir, out RaycastHit hit, dist, obstacleMask, QueryTriggerInteraction.Ignore))
            return from + dir * Mathf.Max(hit.distance, 0.4f);

        return to;
    }
}