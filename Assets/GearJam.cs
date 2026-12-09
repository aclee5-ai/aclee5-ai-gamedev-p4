using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class GearJam : MonoBehaviour
{
    [Header("What gets jammed")]
    public Transform gearRoot;
    public string[] otherSpinnerScripts = { "RotationScript", "OscillateRotation" };
    public float stopTime = 1.2f;

    [Header("Coins")]
    public int coinsRequired = 1;

    public int coinsSpent = 1;

    [Header("Interaction")]

    public float reach = 3f;

    public float holdTime = 1f;
    public bool lockPlayerWhileHolding = true;

    [Header("When jammed")]

    public AudioSource gearLoopAudio;

    public Updraft[] fansToPower;
    public bool unlockExit = true;
    public string jammedMessage = "The gears jam! The machine is overheating... the fans are roaring!";
    public float shakeTime = 0.6f;
    public float shakeAmount = 0.05f;
    public AudioClip jamSound;
    public GameObject sparks;

    [Header("Debug")]
    public bool debugLog = true;

    public bool IsJammed => jammed;

    Bounds wallBounds;
    float progress;
    bool jammed;

    void Start()
    {
        if (gearRoot == null) gearRoot = transform;
        if (sparks) sparks.SetActive(false);

        Renderer[] renderers = gearRoot.GetComponentsInChildren<Renderer>();
        if (renderers.Length > 0)
        {
            wallBounds = renderers[0].bounds;
            foreach (Renderer r in renderers) wallBounds.Encapsulate(r.bounds);
        }
        else
        {
            wallBounds = new Bounds(gearRoot.position, Vector3.one);
            Debug.LogWarning("GearJam: no renderers found under Gear Root, so distance is measured to its centre.", this);
        }

        if (debugLog)
            Debug.Log("GearJam: found " + gearRoot.GetComponentsInChildren<GearSpinner>().Length + " GearSpinner(s) and " + fansToPower.Length + " fan(s) to power.", this);
    }

    void Update()
    {
        if (jammed) return;

        GameSession gs = GameSession.Instance;
        if (gs == null || gs.player == null) return;

        Vector3 closest = wallBounds.ClosestPoint(gs.player.position);
        float distance = Vector3.Distance(gs.player.position, closest);
        bool carried = gs.player.TryGetComponent(out PlayerGrabHandler grab) && grab.IsCarried;

        if (distance > reach || carried) return;

        if (!gs.HasCoins(coinsRequired))
        {
            InteractPrompt.Show("The gears keep grinding... something small might jam them.");
            return;
        }

        InteractPrompt.Show("Hold E to jam the gears", progress);

        Keyboard kb = Keyboard.current;
        if (kb != null && kb.eKey.isPressed)
        {
            if (lockPlayerWhileHolding && gs.player.TryGetComponent(out TankPlayerController tank))
                tank.LockForThisFrame();

            progress = Mathf.Clamp01(progress + Time.deltaTime / Mathf.Max(0.05f, holdTime));
            if (progress >= 1f) Jam(gs);
        }
        else
        {
            progress = Mathf.MoveTowards(progress, 0f, Time.deltaTime * 2f);
        }
    }

    void Jam(GameSession gs)
    {
        jammed = true;
        if (gearLoopAudio != null) gearLoopAudio.Stop();
        foreach (AudioSource src in gearRoot.GetComponentsInChildren<AudioSource>())
            src.Stop();

        if (debugLog) Debug.Log("GearJam: jammed!", this);

        if (coinsSpent > 0) gs.TrySpendCoins(coinsSpent);

        foreach (GearSpinner g in gearRoot.GetComponentsInChildren<GearSpinner>())
            g.Jam(stopTime);

        foreach (MonoBehaviour mb in gearRoot.GetComponentsInChildren<MonoBehaviour>())
        {
            if (mb == null) continue;
            string typeName = mb.GetType().Name;
            foreach (string spinnerName in otherSpinnerScripts)
                if (typeName == spinnerName) mb.enabled = false;
        }

        foreach (Updraft fan in fansToPower)
            if (fan != null) fan.SetPowered(true);

        if (jamSound != null)
        {
            GameObject tempAudio = new GameObject("GearJamAudio");
            AudioSource src = tempAudio.AddComponent<AudioSource>();
            src.clip = jamSound;
            src.spatialBlend = 0f;
            src.Play();
            Destroy(tempAudio, stopTime);
        }

        if (sparks) sparks.SetActive(true);
        StartCoroutine(Shake());

        if (unlockExit) gs.UnlockExit(jammedMessage);
        else gs.ShowMessage(jammedMessage);
    }


    IEnumerator Shake()
    {
        Vector3 start = gearRoot.localPosition;
        float t = 0f;
        while (t < shakeTime)
        {
            t += Time.deltaTime;
            gearRoot.localPosition = start + Random.insideUnitSphere * shakeAmount;
            yield return null;
        }
        gearRoot.localPosition = start;
    }

    void OnDrawGizmosSelected()
    {
        Transform root = gearRoot != null ? gearRoot : transform;
        Gizmos.color = Color.yellow;
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return;

        Bounds b = renderers[0].bounds;
        foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
        Gizmos.DrawWireCube(b.center, b.size);
    }
}