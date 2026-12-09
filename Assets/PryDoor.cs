using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class PryDoor : MonoBehaviour
{
    [Header("Needs")]
    public ScrapPickup requiredItem;

    [Header("Interaction")]
    public float reach = 2.5f;
    public float holdTime = 2f;
    public bool lockPlayerWhilePrying = true;

    [Header("Door")]
    public Transform door;
    public Vector3 openEuler = new Vector3(0f, 100f, 0f);
    public Vector3 openOffset = Vector3.zero;
    public float openTime = 0.8f;
    public float rattleDegrees = 2f;

    [Header("Feedback")]
    public string noToolPrompt = "The door is jammed shut. Something to unlock it with would help.";
    public string openedMessage = "The door screeches open!";
    public AudioClip pryingSound;
    public AudioClip openSound;

    [Header("Exit")]
    public ExitHatch exit;

    [Header("Debug")]
    public bool debugLog = true;

    Bounds doorBounds;
    Vector3 startLocalPos;
    Quaternion startLocalRot;
    float progress;
    bool opened;
    AudioSource loopSource;

    void Start()
    {
        if (door == null) door = transform;
        startLocalPos = door.localPosition;
        startLocalRot = door.localRotation;

        Renderer[] renderers = door.GetComponentsInChildren<Renderer>();
        if (renderers.Length > 0)
        {
            doorBounds = renderers[0].bounds;
            foreach (Renderer r in renderers) doorBounds.Encapsulate(r.bounds);
        }
        else
        {
            doorBounds = new Bounds(door.position, Vector3.one);
        }

        if (requiredItem == null && debugLog)
            Debug.Log("PryDoor: no Required Item is set, so the door can be opened without the scrap.", this);
    }

    void Update()
    {
        if (opened) return;

        GameSession gs = GameSession.Instance;
        if (gs == null || gs.player == null) return;

        Vector3 closest = doorBounds.ClosestPoint(gs.player.position);
        float distance = Vector3.Distance(gs.player.position, closest);
        bool carried = gs.player.TryGetComponent(out PlayerGrabHandler grab) && grab.IsCarried;
        bool prying = false;

        if (distance <= reach && !carried)
        {
            bool hasTool = requiredItem == null || requiredItem.IsCollected;
            if (!hasTool)
            {
                InteractPrompt.Show(noToolPrompt);
            }
            else
            {
                InteractPrompt.Show("Hold E to pry the door open", progress);

                Keyboard kb = Keyboard.current;
                if (kb != null && kb.eKey.isPressed)
                {
                    prying = true;

                    if (lockPlayerWhilePrying && gs.player.TryGetComponent(out TankPlayerController tank))
                        tank.LockForThisFrame();

                    progress = Mathf.Clamp01(progress + Time.deltaTime / Mathf.Max(0.05f, holdTime));
                    if (progress >= 1f)
                    {
                        StartCoroutine(OpenRoutine(gs));
                        return;
                    }
                }
            }
        }

        if (!prying) progress = Mathf.MoveTowards(progress, 0f, Time.deltaTime * 1.5f);

        if (prying)
            door.localRotation = startLocalRot * Quaternion.Euler(Random.insideUnitSphere * (rattleDegrees * progress));
        else
            door.localRotation = startLocalRot;

        SetPryingSound(prying);
    }

    IEnumerator OpenRoutine(GameSession gs)
    {
        opened = true;
        if (debugLog) Debug.Log("PryDoor: opening.", this);

        SetPryingSound(false);
        QuickAudio.Play2D(openSound);

        door.gameObject.SetActive(false);

        if (exit != null) exit.SetUnlocked(true);
        gs.UnlockExit(openedMessage);
        yield break;
    }


    void SetPryingSound(bool on)
    {
        if (pryingSound == null) return;

        if (loopSource == null)
        {
            loopSource = gameObject.AddComponent<AudioSource>();
            loopSource.clip = pryingSound;
            loopSource.loop = true;
            loopSource.playOnAwake = false;
            loopSource.spatialBlend = 0f;
        }

        if (on && !loopSource.isPlaying) loopSource.Play();
        else if (!on && loopSource.isPlaying) loopSource.Pause();
    }
}