using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;


public class IntroCutscene : MonoBehaviour
{
    [Header("Actors")]
    public ClawController claw;
    public Transform victim;

    [Header("Camera shots")]
    public Transform wideShot;
    [Tooltip("Optional. The camera glides here once the victim has been grabbed.")]
    public Transform chuteShot;

    [Header("Found automatically if left empty")]
    public Transform cameraTransform;
    public ChaseCamera chaseCamera;
    public TankPlayerController playerControls;

    [Header("Timing")]
    public bool playOnStart = true;
    [Tooltip("Pause before the scene starts, so the level can settle.")]
    public float startDelay = 1f;
    [Tooltip("How long to keep watching after the victim drops into the chute.")]
    public float holdAfterDrop = 1.5f;
    [Tooltip("Safety: the scene ends after this many seconds even if the victim never reaches the chute.")]
    public float maxDuration = 30f;

    [Header("Camera feel")]
    public float cameraSmoothTime = 0.6f;
    public float rotationSpeed = 5f;
    [Tooltip("How far above the victim's pivot the camera aims.")]
    public float lookHeight = 0.3f;

    [Header("Polish")]
    public float skipTimeScale = 8f;
    public bool showLetterbox = true;

    bool running;
    bool delivered;
    bool usingChuteShot;
    bool skipping;
    Vector3 camVelocity;

    void Start()
    {
        AutoFind();
        if (playOnStart) StartCoroutine(PlayRoutine());
    }

    public void Play()
    {
        if (!running) StartCoroutine(PlayRoutine());
    }

    void AutoFind()
    {
        if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        if (chaseCamera == null && cameraTransform != null) chaseCamera = cameraTransform.GetComponent<ChaseCamera>();
        if (chaseCamera == null) chaseCamera = FindFirstObjectByType<ChaseCamera>();
        if (playerControls == null) playerControls = FindFirstObjectByType<TankPlayerController>();
        if (claw == null) claw = FindFirstObjectByType<ClawController>();
    }

    IEnumerator PlayRoutine()
    {
        if (claw == null || victim == null || wideShot == null || cameraTransform == null)
        {
            Debug.LogWarning("IntroCutscene: assign the Claw, Victim and Wide Shot (and make sure there is a Main Camera). Skipping the cutscene.", this);
            yield break;
        }

        yield return new WaitForSeconds(startDelay);

        running = true;
        delivered = false;
        usingChuteShot = false;
        skipping = false;
        bool wasSkipped = false;

        if (chaseCamera) chaseCamera.enabled = false;
        if (playerControls) playerControls.enabled = false;
        claw.PlushieDelivered += OnDelivered;

        camVelocity = Vector3.zero;
        cameraTransform.position = wideShot.position;
        cameraTransform.rotation = LookAtVictim(cameraTransform.position);

        claw.StartCoroutine(claw.PlayVictimScene(victim));

        float elapsed = 0f;
        while (!delivered && elapsed < maxDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            if (!usingChuteShot && chuteShot != null && victim.parent == claw.transform)
                usingChuteShot = true;

            Keyboard kb = Keyboard.current;
            if (!skipping && kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
            {
                skipping = true;
                wasSkipped = true;
                Time.timeScale = skipTimeScale;
            }
            yield return null;
        }

        Time.timeScale = 1f;
        skipping = false;

        yield return new WaitForSeconds(wasSkipped ? 0.3f : holdAfterDrop);

        claw.PlushieDelivered -= OnDelivered;
        running = false;
        if (chaseCamera) chaseCamera.enabled = true;
        if (playerControls) playerControls.enabled = true;
    }

    void OnDelivered(Transform toy)
    {
        if (toy == victim) delivered = true;
    }

    void LateUpdate()
    {
        if (!running || cameraTransform == null) return;

        Transform shot = (usingChuteShot && chuteShot != null) ? chuteShot : wideShot;

        cameraTransform.position = Vector3.SmoothDamp(cameraTransform.position, shot.position, ref camVelocity, cameraSmoothTime);

        Quaternion desired = LookAtVictim(cameraTransform.position);
        float t = 1f - Mathf.Exp(-rotationSpeed * Time.deltaTime);
        cameraTransform.rotation = Quaternion.Slerp(cameraTransform.rotation, desired, t);
    }

    Quaternion LookAtVictim(Vector3 from)
    {
        Vector3 dir = (victim.position + Vector3.up * lookHeight) - from;
        return dir.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(dir, Vector3.up) : cameraTransform.rotation;
    }

    void OnGUI()
    {
        if (!running) return;

        if (showLetterbox)
        {
            float bar = Screen.height * 0.1f;
            Color old = GUI.color;
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, bar), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0f, Screen.height - bar, Screen.width, bar), Texture2D.whiteTexture);
            GUI.color = old;
        }

        if (!skipping)
        {
            GUIStyle style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleRight, fontSize = 20 };
            style.normal.textColor = Color.white;
            GUI.Label(new Rect(Screen.width - 420f, Screen.height - 60f, 400f, 40f), "Press Space to skip", style);
        }
    }

    void OnDrawGizmosSelected()
    {
        if (victim == null) return;

        Gizmos.color = Color.cyan;
        if (wideShot != null) { Gizmos.DrawWireSphere(wideShot.position, 0.3f); Gizmos.DrawLine(wideShot.position, victim.position); }

        Gizmos.color = Color.yellow;
        if (chuteShot != null) { Gizmos.DrawWireSphere(chuteShot.position, 0.3f); Gizmos.DrawLine(chuteShot.position, victim.position); }
    }
}
