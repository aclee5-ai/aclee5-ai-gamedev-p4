using System.Collections;
using UnityEngine;

public class ScrapDrop : MonoBehaviour
{
    [Header("What triggers it")]
    public GearJam gearJam;
    [Tooltip("Seconds between the gears jamming and the fan starting to shake.")]
    public float delayAfterJam = 3f;
    [Tooltip("Tick to test the drop without jamming the gears. Remember to untick it.")]
    public bool testDropOnStart = false;

    [Header("The scrap")]
    [Tooltip("The scrap object (with a ScrapPickup). It is switched off until the drop.")]
    public GameObject scrap;
    [Tooltip("Where the scrap comes out of the fan.")]
    public Transform spawnPoint;
    [Tooltip("Where the scrap ends up. Put it on a ledge the updraft can reach.")]
    public Transform landingPoint;
    public float fallTime = 1f;
    public float spinSpeed = 360f;
    public float bounceHeight = 0.25f;

    [Header("Fan shake")]
    [Tooltip("Optional: shaken for a moment before the scrap drops.")]
    public Transform shakeTarget;
    public float shakeTime = 1.5f;
    public float shakeAmount = 0.04f;

    [Header("Sound")]
    public AudioClip creakSound;
    public AudioClip clangSound;

    [Header("Debug")]
    public bool debugLog = true;

    bool started;

    void Start()
    {
        if (scrap) scrap.SetActive(false);

        if (scrap == null || spawnPoint == null || landingPoint == null)
            Debug.LogWarning("ScrapDrop: assign Scrap, Spawn Point and Landing Point, or nothing can drop.", this);
        if (gearJam == null && !testDropOnStart)
            Debug.LogWarning("ScrapDrop: Gear Jam is not assigned, so nothing will trigger the drop.", this);

        if (testDropOnStart) Begin();
    }

    void Update()
    {
        if (!started && gearJam != null && gearJam.IsJammed) Begin();
    }

    void Begin()
    {
        if (started || scrap == null || spawnPoint == null || landingPoint == null) return;
        started = true;
        StartCoroutine(DropRoutine());
    }

    IEnumerator DropRoutine()
    {
        if (debugLog) Debug.Log("ScrapDrop: the drop is starting.", this);

        yield return new WaitForSeconds(testDropOnStart && (gearJam == null || !gearJam.IsJammed) ? 1f : delayAfterJam);

        QuickAudio.Play2D(creakSound);
        yield return Shake();

        Collider[] colliders = scrap.GetComponentsInChildren<Collider>(true);
        foreach (Collider c in colliders) c.enabled = false;

        Vector3 from = spawnPoint.position;
        Vector3 to = landingPoint.position;
        scrap.transform.position = from;
        scrap.transform.rotation = Random.rotation;
        scrap.SetActive(true);

        Vector3 tumble = new Vector3(1f, 0.6f, 0.3f);
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.05f, fallTime);
            float e = Mathf.Clamp01(t);

            Vector3 p = Vector3.Lerp(from, to, e);
            p.y = Mathf.Lerp(from.y, to.y, e * e);
            scrap.transform.position = p;
            scrap.transform.Rotate(tumble, spinSpeed * Time.deltaTime, Space.World);
            yield return null;
        }
        scrap.transform.position = to;
        QuickAudio.Play2D(clangSound);

        t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / 0.3f;
            float e = Mathf.Clamp01(t);
            scrap.transform.position = to + Vector3.up * (4f * bounceHeight * e * (1f - e));
            yield return null;
        }
        scrap.transform.position = to;

        foreach (Collider c in colliders) c.enabled = true;
        if (debugLog) Debug.Log("ScrapDrop: the scrap has landed and can be picked up.", this);
    }

    IEnumerator Shake()
    {
        if (shakeTarget == null)
        {
            yield return new WaitForSeconds(shakeTime);
            yield break;
        }

        Vector3 start = shakeTarget.localPosition;
        float t = 0f;
        while (t < shakeTime)
        {
            t += Time.deltaTime;
            shakeTarget.localPosition = start + Random.insideUnitSphere * shakeAmount;
            yield return null;
        }
        shakeTarget.localPosition = start;
    }

    void OnDrawGizmosSelected()
    {
        if (spawnPoint != null)
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(spawnPoint.position, 0.25f);
        }
        if (landingPoint != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(landingPoint.position, 0.25f);
        }
        if (spawnPoint != null && landingPoint != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(spawnPoint.position, landingPoint.position);
        }
    }
}