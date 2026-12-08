using System.Collections;
using UnityEngine;


public class ScrewedPlate : MonoBehaviour
{
    [Tooltip("The hatch that opens once the plate is gone.")]
    public DropHatch hatch;

    [Header("Opening animation")]
    public float openTime = 0.6f;
    public float popHeight = 0.5f;
    public float spinDegrees = 360f;
    [Tooltip("Optional: other objects to hide when the plate has gone (for example a separate plate model).")]
    public GameObject[] alsoHide;

    [Header("Feedback")]
    public string looseMessage = "The plate comes loose!";
    public AudioClip openSound;

    PlateScrew[] screws;
    int remaining;
    bool opened;

    void Start()
    {
        screws = GetComponentsInChildren<PlateScrew>(true);
        remaining = screws.Length;

        if (remaining == 0)
            Debug.LogWarning("ScrewedPlate: no PlateScrew components found under this plate.", this);
        if (hatch == null)
            Debug.LogWarning("ScrewedPlate: the Hatch slot is empty, so nothing will open when the plate is gone.", this);
    }

    public PlateScrew NearestScrew(Vector3 position)
    {
        if (screws == null) return null;

        PlateScrew best = null;
        float bestDistance = float.MaxValue;
        foreach (PlateScrew s in screws)
        {
            if (s == null || s.IsRemoved) continue;
            float d = Vector3.Distance(position, s.transform.position);
            if (d < bestDistance) { bestDistance = d; best = s; }
        }
        return best;
    }

    public void ScrewRemoved()
    {
        if (opened) return;
        remaining--;

        if (GameSession.Instance != null)
        {
            GameSession.Instance.ShowMessage(remaining > 0
                ? remaining + (remaining == 1 ? " screw left" : " screws left")
                : looseMessage);
        }

        if (remaining <= 0) StartCoroutine(OpenRoutine());
    }

    IEnumerator OpenRoutine()
    {
        opened = true;

        foreach (Collider c in GetComponentsInChildren<Collider>())
            c.enabled = false;

        QuickAudio.Play2D(openSound);

        Vector3 startScale = transform.localScale;
        Vector3 startPos = transform.position;
        Quaternion startRot = transform.rotation;

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.05f, openTime);
            float e = Mathf.Clamp01(t);

            transform.position = startPos + Vector3.up * (Mathf.Sin(e * Mathf.PI) * popHeight);
            transform.rotation = startRot * Quaternion.Euler(0f, spinDegrees * e, 0f);
            transform.localScale = Vector3.Lerp(startScale, Vector3.zero, e * e);
            yield return null;
        }

        foreach (GameObject g in alsoHide)
            if (g != null) g.SetActive(false);

        if (hatch != null) hatch.Open();
        gameObject.SetActive(false);
    }
}