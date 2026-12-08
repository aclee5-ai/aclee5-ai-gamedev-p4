using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class DropHatch : MonoBehaviour
{
    [Header("Destination")]
    [Tooltip("Where the duck lands in the machine room. Its facing direction is used too.")]
    public Transform destination;

    [Header("State")]
    public bool startsOpen = false;
    [Tooltip("Optional: shown only while the hatch is open (for example a green glow).")]
    public GameObject openVisual;
    [Tooltip("Optional: shown only while the hatch is closed.")]
    public GameObject closedVisual;

    [Header("Transition")]
    public float fadeOutTime = 0.35f;
    [Tooltip("Time on a black screen, so the camera can settle behind the duck before the fade back in.")]
    public float holdBlackTime = 0.6f;
    public float fadeInTime = 0.5f;
    public AudioClip dropSound;
    public string arrivalMessage = "You dropped into the machine!";

    [Header("Upstairs claw")]
    [Tooltip("The claw. It stops hunting once the player has dropped down.")]
    public ClawController claw;
    public bool stopClaw = true;

    [Header("Debug")]
    public bool debugLog = true;

    bool isOpen;
    bool transitioning;
    bool loggedClosedTouch;
    float fade;

    void Start()
    {
        SetOpen(startsOpen);

        if (destination == null)
            Debug.LogWarning("DropHatch: Destination is not assigned, so the player can't be teleported.", this);

        Collider col = GetComponent<Collider>();
        if (!col.isTrigger)
            Debug.LogWarning("DropHatch: its Collider needs 'Is Trigger' ticked.", this);

        if (GetComponent<ExitHatch>() != null)
            Debug.LogWarning("DropHatch: this object also has an ExitHatch script. Remove it, or stepping here will say 'It's still locked.'", this);
    }

    public void Open()
    {
        SetOpen(true);
        if (debugLog) Debug.Log("DropHatch: opened. Step onto it to drop down.", this);
    }

    void SetOpen(bool value)
    {
        isOpen = value;
        if (openVisual) openVisual.SetActive(value);
        if (closedVisual) closedVisual.SetActive(!value);
    }

    void OnTriggerStay(Collider other)
    {
        if (transitioning) return;
        if (GameSession.Instance == null || !GameSession.Instance.IsPlayerCollider(other)) return;

        if (!isOpen)
        {
            if (debugLog && !loggedClosedTouch)
            {
                Debug.Log("DropHatch: the player is on the hatch but it is still closed (the plate has not finished opening, or ScrewedPlate's Hatch slot isn't set to this object).", this);
                loggedClosedTouch = true;
            }
            return;
        }

        if (destination == null) return;
        StartCoroutine(DropRoutine());
    }

    void OnTriggerExit(Collider other)
    {
        if (GameSession.Instance != null && GameSession.Instance.IsPlayerCollider(other))
            loggedClosedTouch = false;
    }

    IEnumerator DropRoutine()
    {
        transitioning = true;
        if (debugLog) Debug.Log("DropHatch: dropping the player to " + destination.name, this);

        Transform player = GameSession.Instance.player;
        TankPlayerController tank = player.GetComponent<TankPlayerController>();
        CharacterController cc = player.GetComponent<CharacterController>();

        if (tank) tank.enabled = false;
        QuickAudio.Play2D(dropSound);

        yield return Fade(0f, 1f, fadeOutTime);

        if (stopClaw && claw != null)
        {
            claw.StopAllCoroutines();
            claw.enabled = false;
        }

        if (cc) cc.enabled = false;
        player.position = destination.position;
        player.rotation = Quaternion.Euler(0f, destination.eulerAngles.y, 0f);
        if (cc) cc.enabled = true;

        yield return new WaitForSeconds(holdBlackTime);

        if (tank) tank.enabled = true;
        if (!string.IsNullOrEmpty(arrivalMessage)) GameSession.Instance.ShowMessage(arrivalMessage);

        yield return Fade(1f, 0f, fadeInTime);
        transitioning = false;
    }

    IEnumerator Fade(float from, float to, float duration)
    {
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.01f, duration);
            fade = Mathf.Lerp(from, to, Mathf.Clamp01(t));
            yield return null;
        }
        fade = to;
    }

    void OnGUI()
    {
        if (fade <= 0.001f) return;

        GUI.depth = -1000;
        Color old = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, fade);
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = old;
    }
}