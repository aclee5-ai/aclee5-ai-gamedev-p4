using UnityEngine;

public class PlayerGrabHandler : MonoBehaviour
{
    [Tooltip("Movement/input scripts to switch off while the claw holds the player.")]
    public MonoBehaviour[] disableWhileCarried;

    [Header("Optional animation")]
    public Animator animator;
    [Tooltip("Exact name of the Animator state to play when grabbed (e.g. your defeat/limp animation). Leave empty to skip.")]
    public string carriedState = "";
    [Tooltip("Exact name of the state to return to when released (e.g. your idle state). Leave empty to skip.")]
    public string releasedState = "";
    public float blendTime = 0.1f;

    void Awake()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();
    }

    void OnGrabbed()
    {
        SetScriptsEnabled(false);
        if (animator && !string.IsNullOrEmpty(carriedState))
            animator.CrossFade(carriedState, blendTime);
    }

    void OnReleased()
    {
        SetScriptsEnabled(true);
        if (animator && !string.IsNullOrEmpty(releasedState))
            animator.CrossFade(releasedState, blendTime);
    }

    void SetScriptsEnabled(bool value)
    {
        foreach (MonoBehaviour b in disableWhileCarried)
            if (b != null) b.enabled = value;
    }
}