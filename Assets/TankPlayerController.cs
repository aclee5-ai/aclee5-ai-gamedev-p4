using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-100)]
[RequireComponent(typeof(CharacterController))]
public class TankPlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 3f;
    [Range(0.1f, 1f)] public float backwardSpeedMultiplier = 0.6f;
    public float turnSpeed = 150f;
    public float jumpHeight = 1.2f;
    public float gravity = -20f;

    [Header("Conflicting scripts")]
    public string[] conflictingScripts = { "ThirdPersonController" };

    [Header("Animator (missing parameters are skipped)")]
    public Animator animator;
    public string speedParam = "Speed";
    public string motionSpeedParam = "MotionSpeed";
    public string groundedParam = "Grounded";
    public string jumpParam = "Jump";
    public string freeFallParam = "FreeFall";
    public float turnInPlaceAnimSpeed = 1.5f;

    [Header("Debug")]
    public bool logInput = false;

    CharacterController cc;
    float yaw;
    float verticalVelocity;
    bool grounded;
    bool hasSpeed, hasMotionSpeed, hasGrounded, hasJump, hasFreeFall;
    float debugTurn, debugForward;
    int lockFrame = -10;
    float updraftTime = -10f;
    float updraftSpeed;
    float updraftAccel;

    void Awake()
    {
        cc = GetComponent<CharacterController>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        CacheAnimatorParameters();
        DisableConflictingScripts();
    }

    void OnEnable()
    {
        yaw = transform.eulerAngles.y;
        verticalVelocity = 0f;
        grounded = false;
    }

    public void LockForThisFrame()
    {
        lockFrame = Time.frameCount;
    }

    public void ApplyUpdraft(float upSpeed, float acceleration)
    {
        updraftTime = Time.time;
        updraftSpeed = upSpeed;
        updraftAccel = acceleration;
    }

    void Update()
    {
        float turn = 0f;
        float forward = 0f;
        bool jumpPressed = false;

        Keyboard kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) turn += 1f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) turn -= 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) forward += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) forward -= 1f;
            jumpPressed = kb.spaceKey.wasPressedThisFrame;
        }

        if (Time.frameCount - lockFrame <= 1)
        {
            turn = 0f;
            forward = 0f;
            jumpPressed = false;
        }

        debugTurn = turn;
        debugForward = forward;

        yaw += turn * turnSpeed * Time.deltaTime;
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        float speed = forward >= 0f ? moveSpeed : moveSpeed * backwardSpeedMultiplier;
        Vector3 facing = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
        Vector3 velocity = facing * (forward * speed);

        bool inUpdraft = Time.time - updraftTime < 0.12f;
        if (inUpdraft)
        {
            verticalVelocity = Mathf.MoveTowards(verticalVelocity, updraftSpeed, updraftAccel * Time.deltaTime);
        }
        else
        {
            if (grounded && verticalVelocity < 0f) verticalVelocity = -2f;
            if (grounded && jumpPressed && jumpHeight > 0f)
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            verticalVelocity += gravity * Time.deltaTime;
        }
        velocity.y = verticalVelocity;

        cc.Move(velocity * Time.deltaTime);
        grounded = cc.isGrounded;

        UpdateAnimator(forward, turn);
    }

    void LateUpdate()
    {
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
    }

    void DisableConflictingScripts()
    {
        foreach (MonoBehaviour b in GetComponents<MonoBehaviour>())
        {
            if (b == null || b == this || !b.enabled) continue;

            string typeName = b.GetType().Name;
            foreach (string conflict in conflictingScripts)
            {
                if (typeName == conflict)
                {
                    b.enabled = false;
                    Debug.LogWarning("TankPlayerController: switched off '" + typeName +
                                     "' because it was fighting this script for control. You can remove that component.", this);
                }
            }
        }
    }

    void UpdateAnimator(float forward, float turn)
    {
        if (animator == null) return;

        float animSpeed = Mathf.Abs(forward) * moveSpeed;
        if (animSpeed < 0.01f && Mathf.Abs(turn) > 0f) animSpeed = turnInPlaceAnimSpeed;

        if (hasSpeed) animator.SetFloat(speedParam, animSpeed);
        if (hasMotionSpeed) animator.SetFloat(motionSpeedParam, 1f);
        if (hasGrounded) animator.SetBool(groundedParam, grounded);
        if (hasJump) animator.SetBool(jumpParam, !grounded && verticalVelocity > 0f);
        if (hasFreeFall) animator.SetBool(freeFallParam, !grounded && verticalVelocity < 0f);
    }

    void CacheAnimatorParameters()
    {
        if (animator == null || animator.runtimeAnimatorController == null) return;

        foreach (AnimatorControllerParameter p in animator.parameters)
        {
            if (p.name == speedParam && p.type == AnimatorControllerParameterType.Float) hasSpeed = true;
            else if (p.name == motionSpeedParam && p.type == AnimatorControllerParameterType.Float) hasMotionSpeed = true;
            else if (p.name == groundedParam && p.type == AnimatorControllerParameterType.Bool) hasGrounded = true;
            else if (p.name == jumpParam && p.type == AnimatorControllerParameterType.Bool) hasJump = true;
            else if (p.name == freeFallParam && p.type == AnimatorControllerParameterType.Bool) hasFreeFall = true;
        }
    }

    void OnGUI()
    {
        if (!logInput) return;

        GUIStyle style = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold };
        style.normal.textColor = Color.yellow;
        GUI.Label(new Rect(20, 110, 900, 30),
            "Tank input -> turn: " + debugTurn + "   forward: " + debugForward +
            "   yaw: " + yaw.ToString("F0") + "   actual: " + transform.eulerAngles.y.ToString("F0"), style);
    }
}