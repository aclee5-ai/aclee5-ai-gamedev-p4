using UnityEngine;
using UnityEngine.InputSystem;

public class PlateScrew : MonoBehaviour
{
    [Header("Coins")]
    [Tooltip("The player must be carrying at least this many coins to unscrew.")]
    public int coinsRequired = 1;
    [Tooltip("Coins used up when the screw comes out. 0 = the coin acts as a screwdriver and is kept.")]
    public int coinsSpent = 0;

    [Header("Interaction")]
    [Tooltip("How close the player has to be (world units).")]
    public float reach = 2.5f;
    [Tooltip("Seconds of holding E to unscrew it.")]
    public float unscrewTime = 1.5f;

    [Header("Look")]
    [Tooltip("The part that turns. Defaults to this object.")]
    public Transform screwVisual;
    [Tooltip("The screw's own axis (in its own space). It turns around this and lifts out along it. Try (0,1,0), (0,0,1) or (1,0,0).")]
    public Vector3 spinAxis = Vector3.up;
    public float spinTurns = 2f;
    [Tooltip("How far the screw lifts out, in world units. Use a negative number if it sinks in instead.")]
    public float liftDistance = 0.15f;
    [Tooltip("Optional: other objects to hide when this screw is out (for example a separate screw head).")]
    public GameObject[] alsoHide;

    [Header("Sound")]
    [Tooltip("Plays on a loop while the screw is turning.")]
    public AudioClip turningSound;
    public AudioClip doneSound;

    public bool IsRemoved => removed;

    ScrewedPlate plate;
    Quaternion startRot;
    Vector3 startWorldPos;
    Vector3 liftDirWorld;
    float progress;
    bool removed;
    AudioSource loopSource;

    void Start()
    {
        if (screwVisual == null) screwVisual = transform;
        if (spinAxis.sqrMagnitude < 0.0001f) spinAxis = Vector3.up;

        startRot = screwVisual.localRotation;
        startWorldPos = screwVisual.position;
        liftDirWorld = screwVisual.TransformDirection(spinAxis.normalized);

        plate = GetComponentInParent<ScrewedPlate>();
        if (plate == null)
            Debug.LogWarning("PlateScrew '" + name + "': it needs to be a child of the plate that has the ScrewedPlate script.", this);
    }

    void Update()
    {
        if (removed) return;

        GameSession gs = GameSession.Instance;
        if (gs == null || gs.player == null) return;

        bool turning = false;
        float distance = Vector3.Distance(gs.player.position, transform.position);
        bool carried = gs.player.TryGetComponent(out PlayerGrabHandler grab) && grab.IsCarried;
        bool isNearest = plate == null || plate.NearestScrew(gs.player.position) == this;

        if (distance <= reach && isNearest && !carried)
        {
            if (!gs.HasCoins(coinsRequired))
            {
                InteractPrompt.Show("This screw is stuck... maybe a coin would turn it.");
            }
            else
            {
                InteractPrompt.Show("Hold E to unscrew", progress);

                Keyboard kb = Keyboard.current;
                if (kb != null && kb.eKey.isPressed)
                {
                    turning = true;
                    progress = Mathf.Clamp01(progress + Time.deltaTime / Mathf.Max(0.05f, unscrewTime));
                    if (progress >= 1f)
                    {
                        Finish(gs);
                        return;
                    }
                }
            }
        }

        UpdateVisual();
        SetTurningSound(turning);
    }

    void UpdateVisual()
    {
        screwVisual.localRotation = startRot * Quaternion.AngleAxis(progress * spinTurns * 360f, spinAxis);
        screwVisual.position = startWorldPos + liftDirWorld * (liftDistance * progress);
    }

    void Finish(GameSession gs)
    {
        removed = true;
        if (coinsSpent > 0) gs.TrySpendCoins(coinsSpent);

        SetTurningSound(false);
        QuickAudio.Play2D(doneSound);

        foreach (GameObject g in alsoHide)
            if (g != null) g.SetActive(false);

        if (plate != null) plate.ScrewRemoved();

        screwVisual.gameObject.SetActive(false);
        gameObject.SetActive(false);
    }

    void SetTurningSound(bool on)
    {
        if (turningSound == null) return;

        if (loopSource == null)
        {
            loopSource = gameObject.AddComponent<AudioSource>();
            loopSource.clip = turningSound;
            loopSource.loop = true;
            loopSource.playOnAwake = false;
            loopSource.spatialBlend = 0f;
        }

        if (on && !loopSource.isPlaying) loopSource.Play();
        else if (!on && loopSource.isPlaying) loopSource.Pause();
    }
}