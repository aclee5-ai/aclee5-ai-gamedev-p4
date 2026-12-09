using UnityEngine;
using UnityEngine.InputSystem;

public class PlateScrew : MonoBehaviour
{
    [Header("Coins")]
    public int coinsRequired = 1;
    public int coinsSpent = 0;

    [Header("Interaction")]
    public float reach = 2.5f;
    public float unscrewTime = 1.5f;

    [Header("Look")]
    public Transform screwVisual;
    public Vector3 spinAxis = Vector3.up;
    public float spinTurns = 2f;
    public float liftDistance = 0.15f;
    public GameObject[] alsoHide;

    [Header("Sound")]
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
        else if (!on && loopSource.isPlaying) loopSource.Stop();
    }

}