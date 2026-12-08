using UnityEngine;

[RequireComponent(typeof(Collider))]
public class Updraft : MonoBehaviour
{
    [Header("Wind")]
    public bool poweredAtStart = false;
    public float liftSpeed = 5f;
    public float acceleration = 20f;

    [Header("Look and sound")]
    public GearSpinner[] fanBlades;
    public Animation[] fanAnimations;
    public float poweredBladeSpeed = 720f;
    public float spinUpTime = 1.5f;
    public GameObject windVisual;
    public AudioClip windLoop;
    [Range(0f, 1f)] public float windVolume = 0.6f;



    [Header("Debug")]
    public bool debugLog = true;

    bool powered;
    AudioSource loopSource;

    void Start()
    {
        Collider col = GetComponent<Collider>();
        if (!col.isTrigger)
            Debug.LogWarning("Updraft '" + name + "': its Collider needs 'Is Trigger' ticked, or the player will bump into it instead of being lifted.", this);

        SetPowered(poweredAtStart);
    }

    public void SetPowered(bool value)
    {
        powered = value;
        if (debugLog) Debug.Log("Updraft '" + name + "': " + (value ? "powered on." : "off."), this);

        if (windVisual) windVisual.SetActive(value);

        if (value)
        {
            foreach (GearSpinner blade in fanBlades)
                if (blade != null) blade.SpeedTo(poweredBladeSpeed, spinUpTime);
        }

        foreach (Animation anim in fanAnimations)
        {
            if (anim == null) continue;
            if (value) anim.Play();
            else anim.Stop();
        }

        UpdateWindSound();
    }


    void UpdateWindSound()
    {
        if (windLoop == null) return;

        if (loopSource == null)
        {
            loopSource = gameObject.AddComponent<AudioSource>();
            loopSource.clip = windLoop;
            loopSource.loop = true;
            loopSource.playOnAwake = false;
            loopSource.spatialBlend = 0f;
            loopSource.volume = windVolume;
        }

        if (powered && !loopSource.isPlaying) loopSource.Play();
        else if (!powered && loopSource.isPlaying) loopSource.Stop();
    }

    void OnTriggerStay(Collider other)
    {
        if (!powered) return;
        if (GameSession.Instance == null || !GameSession.Instance.IsPlayerCollider(other)) return;

        if (GameSession.Instance.player.TryGetComponent(out TankPlayerController tank))
            tank.ApplyUpdraft(liftSpeed, acceleration);
    }

    void OnDrawGizmos()
    {
        Collider col = GetComponent<Collider>();
        if (col == null) return;
        Gizmos.color = powered ? Color.cyan : new Color(0f, 1f, 1f, 0.35f);
        Gizmos.DrawWireCube(col.bounds.center, col.bounds.size);
    }
}