using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;


public class PlayerGrabHandler : MonoBehaviour
{
    [Header("Movement")]
    public string movementScriptName = "ThirdPersonController";
    public MonoBehaviour[] disableWhileCarried;

    [Header("Wriggle free (mash A/D or Left/Right)")]
    public int pressesNeeded = 12;
    public bool requireAlternating = true;
    public float decayPerSecond = 1.5f;
    public float wobbleAngle = 12f;
    public float wobbleSpeed = 35f;

    [Header("Optional animation")]
    public Animator animator;
    public string carriedState = "";
    public string releasedState = "";
    public float blendTime = 0.1f;

    readonly List<MonoBehaviour> toDisable = new List<MonoBehaviour>();
    readonly Dictionary<MonoBehaviour, bool> previouslyEnabled = new Dictionary<MonoBehaviour, bool>();

    ClawController claw;
    bool carried;
    float progress;
    int lastSide;
    float kick;
    Quaternion baseLocalRot;

    public bool IsCarried => carried;
    public float Progress01 => pressesNeeded > 0 ? Mathf.Clamp01(progress / pressesNeeded) : 0f;

    void Awake()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();

        foreach (MonoBehaviour b in disableWhileCarried)
            if (b != null && b != this && !toDisable.Contains(b)) toDisable.Add(b);

        foreach (MonoBehaviour b in GetComponents<MonoBehaviour>())
        {
            if (b == null || b == this || toDisable.Contains(b)) continue;

            if (b is TankPlayerController) { toDisable.Add(b); continue; }

            if (!string.IsNullOrEmpty(movementScriptName) && b.GetType().Name == movementScriptName)
                toDisable.Add(b);
        }

        if (toDisable.Count == 0)
            Debug.LogWarning("PlayerGrabHandler: couldn't find a movement script on this object, so movement won't stop while the claw holds you. " +
                             "Make sure TankPlayerController (or your own movement script) is on the same object as this component.", this);
    }

    void OnGrabbed(ClawController grabbedBy)
    {
        claw = grabbedBy;
        carried = true;
        progress = 0f;
        lastSide = 0;
        kick = 0f;
        baseLocalRot = transform.localRotation;

        DisableScripts();
        if (animator && !string.IsNullOrEmpty(carriedState))
            animator.CrossFade(carriedState, blendTime);
    }

    void OnReleased()
    {
        carried = false;
        claw = null;

        transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);

        RestoreScripts();
        if (animator && !string.IsNullOrEmpty(releasedState))
            animator.CrossFade(releasedState, blendTime);
    }

    void Update()
    {
        if (!carried) return;

        Keyboard kb = Keyboard.current;
        if (kb != null)
        {
            bool left = kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame;
            bool right = kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame;
            if (left) TryPress(-1);
            if (right && carried) TryPress(1);
        }
        if (!carried) return;

        progress = Mathf.Max(0f, progress - decayPerSecond * Time.deltaTime);
        kick = Mathf.MoveTowards(kick, 0f, 4f * Time.deltaTime);

        float intensity = 0.3f + Progress01 + kick;
        float angle = Mathf.Sin(Time.time * wobbleSpeed) * wobbleAngle * intensity;
        transform.localRotation = baseLocalRot * Quaternion.Euler(0f, 0f, angle);
    }

    void TryPress(int side)
    {
        if (requireAlternating && side == lastSide) return;
        lastSide = side;

        progress += 1f;
        kick = 1f;

        if (progress >= pressesNeeded && claw != null)
            claw.EscapeFromClaw(transform);
    }

    void DisableScripts()
    {
        previouslyEnabled.Clear();
        foreach (MonoBehaviour b in toDisable)
        {
            if (b == null) continue;
            previouslyEnabled[b] = b.enabled;
            b.enabled = false;
        }
    }

    void RestoreScripts()
    {
        foreach (KeyValuePair<MonoBehaviour, bool> kv in previouslyEnabled)
            if (kv.Key != null) kv.Key.enabled = kv.Value;
        previouslyEnabled.Clear();
    }

    void OnGUI()
    {
        if (!carried) return;

        float barW = Mathf.Min(360f, Screen.width * 0.6f);
        float barH = 26f;
        float barX = (Screen.width - barW) / 2f;
        float barY = Screen.height - 90f;

        int dynamicFontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.width * 0.024f), 18, 28);
        GUIStyle style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = dynamicFontSize,
            fontStyle = FontStyle.Bold,
            wordWrap = true
        };
        style.normal.textColor = Color.white;
        style.padding = new RectOffset(8, 8, 8, 8);

        float labelW = Screen.width * 0.9f;
        float labelH = 90f;
        float labelX = (Screen.width - labelW) / 2f;
        GUI.Label(new Rect(labelX, barY - labelH - 6f, labelW, labelH), "Mash A / D to wriggle free!", style);

        Color old = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.6f);
        GUI.DrawTexture(new Rect(barX, barY, barW, barH), Texture2D.whiteTexture);
        GUI.color = Color.Lerp(Color.yellow, Color.green, Progress01);
        GUI.DrawTexture(new Rect(barX + 3f, barY + 3f, (barW - 6f) * Progress01, barH - 6f), Texture2D.whiteTexture);
        GUI.color = old;
    }

}