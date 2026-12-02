using UnityEngine;
using UnityEngine.InputSystem;

public class REStyleCameraPivot : MonoBehaviour
{
    [Header("References")]
    public Transform cameraPivot;
    public Vector3 pivotOffset = new Vector3(0f, 1.5f, 0f);

    [Header("Mouse / Trackpad Look")]
    public float mouseSensitivity = 12f;
    public float rotationSmoothTime = 0.14f;
    public float minPitch = -35f;
    public float maxPitch = 45f;

    [Header("Keyboard Look Fallback (Q/E)")]
    public float keyboardTurnSpeed = 75f;

    [Header("Character Turn")]
    public float characterTurnSpeed = 8f;

    float yaw;
    float pitch;
    float currentYaw;
    float currentPitch;
    float yawVelocity;
    float pitchVelocity;

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        yaw = transform.eulerAngles.y;
        currentYaw = yaw;
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            Cursor.lockState = CursorLockMode.None;
    }

    void LateUpdate()
    {
        if (cameraPivot == null) return;

        cameraPivot.position = transform.position + pivotOffset;

        float lookX = 0f;
        float lookY = 0f;

        if (Mouse.current != null)
        {
            Vector2 mouseDelta = Mouse.current.delta.ReadValue();
            lookX += mouseDelta.x * mouseSensitivity * Time.deltaTime;
            lookY += mouseDelta.y * mouseSensitivity * Time.deltaTime;
        }

        float keyTurn = 0f;
        bool isMoving = false;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.qKey.isPressed) keyTurn -= 1f;
            if (Keyboard.current.eKey.isPressed) keyTurn += 1f;

            isMoving = Keyboard.current.wKey.isPressed ||
                       Keyboard.current.aKey.isPressed ||
                       Keyboard.current.sKey.isPressed ||
                       Keyboard.current.dKey.isPressed;
        }

        lookX += keyTurn * keyboardTurnSpeed * Time.deltaTime;

        yaw += lookX;
        pitch -= lookY;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

        currentYaw = Mathf.SmoothDampAngle(currentYaw, yaw, ref yawVelocity, rotationSmoothTime);
        currentPitch = Mathf.SmoothDampAngle(currentPitch, pitch, ref pitchVelocity, rotationSmoothTime);

        cameraPivot.rotation = Quaternion.Euler(currentPitch, currentYaw, 0f);

        if (isMoving || Mathf.Abs(keyTurn) > 0.01f)
        {
            Quaternion targetBodyRot = Quaternion.Euler(0f, currentYaw, 0f);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetBodyRot, characterTurnSpeed * Time.deltaTime);
        }
    }
}