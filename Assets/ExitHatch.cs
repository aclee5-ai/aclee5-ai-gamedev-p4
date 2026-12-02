using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class ExitHatch : MonoBehaviour
{
    [Header("Glow box")]
    public Renderer glowRenderer; 
    public Material lockedMaterial; 
    public Material unlockedMaterial;
    public float pulseAmount = 0.03f;
    public float pulseSpeed = 3f;

    [Header("Optional extra visuals")]
    public GameObject lockedVisual;
    public GameObject unlockedVisual;

    bool unlocked;
    Vector3 glowBaseScale = Vector3.one;

    void Start()
    {
        if (glowRenderer) glowBaseScale = glowRenderer.transform.localScale;
        SetUnlocked(false);
    }

    void Update()
    {
        if (unlocked && glowRenderer && pulseAmount > 0f)
            glowRenderer.transform.localScale = glowBaseScale * (1f + Mathf.Sin(Time.time * pulseSpeed) * pulseAmount);
    }

    public void SetUnlocked(bool value)
    {
        unlocked = value;

        if (glowRenderer)
        {
            Material m = value ? unlockedMaterial : lockedMaterial;
            if (m != null) glowRenderer.sharedMaterial = m;
            if (!value) glowRenderer.transform.localScale = glowBaseScale;
        }
        if (lockedVisual) lockedVisual.SetActive(!value);
        if (unlockedVisual) unlockedVisual.SetActive(value);
    }

    void OnTriggerStay(Collider other)
    {
        if (GameSession.Instance == null || !GameSession.Instance.IsPlayerCollider(other)) return;
        GameSession.Instance.TouchHatch(unlocked);
    }

    [ContextMenu("Create Glow Box")]
    void CreateGlowBox()
    {
        if (glowRenderer != null)
        {
            Debug.LogWarning("ExitHatch: a glow box is already assigned. Delete it first if you want a new one.", this);
            return;
        }

        BoxCollider box = GetComponent<BoxCollider>();
        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = "HatchGlow";
        DestroyImmediate(cube.GetComponent<Collider>());

        cube.transform.SetParent(transform, false);
        cube.transform.localPosition = box.center;
        cube.transform.localRotation = Quaternion.identity;
        cube.transform.localScale = box.size;

        Renderer r = cube.GetComponent<Renderer>();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        if (lockedMaterial != null) r.sharedMaterial = lockedMaterial;

        glowRenderer = r;
    }
}