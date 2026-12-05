using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ClawController : MonoBehaviour
{
    [Header("References")]
    public Transform gripPoint;
    public Transform chutePoint;
    public ClawFingers fingers;
    public BoxCollider playArea;
    public GameObject telegraphLight;

    [Header("Movement")]
    public float moveSpeed = 3f;
    public float descendSpeed = 4f;
    public float ascendSpeed = 2.5f;
    public float grabHeightOffset = 0.3f;
    public float moveTimeout = 20f;

    [Header("Behavior")]
    public float startDelay = 6f;
    public float idleDelay = 2f;
    public float telegraphTime = 1.2f;
    public float grabRadius = 0.8f;
    public float maxLiftMass = 2f;
    public float movingBonus = 3f;
    public float escapeImmunity = 3f;

    [Header("Physics")]
    [Tooltip("Turns off the claw's own solid colliders at startup so it can't shove or fling toys. Trigger colliders are left alone. The grab uses an overlap check instead.")]
    public bool disableClawColliders = true;

    public event System.Action<Transform> PlushieDelivered;

    Vector3 gripOffset;
    Vector3 GripPos => transform.position + gripOffset;

    Vector3 homePos;
    float startGripY;
    Transform carried;
    Coroutine aiRoutine;
    readonly HashSet<Transform> delivered = new HashSet<Transform>();
    readonly Dictionary<Transform, float> immuneUntil = new Dictionary<Transform, float>();

    void Start()
    {
        if (gripPoint == null)
        {
            Debug.LogError("ClawController: Grip Point is not assigned.", this);
            enabled = false;
            return;
        }

        if (chutePoint == null)
        {
            Debug.LogWarning("ClawController: Chute Point is not assigned. The claw can't deliver plushies.", this);
        }
        else if (chutePoint.IsChildOf(transform))
        {
            Debug.LogWarning("ClawController: Chute Point was a child of the claw, so it moved with it. Detaching it so it stays put.", this);
            chutePoint.SetParent(null, true);
        }

        if (disableClawColliders)
        {
            foreach (Collider c in GetComponentsInChildren<Collider>())
            {
                if (c.isTrigger) continue;
                c.enabled = false;
            }
        }

        gripOffset = gripPoint.position - transform.position;
        startGripY = GripPos.y;
        homePos = GripPos;

        if (telegraphLight) telegraphLight.SetActive(false);
        if (fingers) fingers.Open();
        aiRoutine = StartCoroutine(AILoop());
    }

    IEnumerator AILoop()
    {
        yield return new WaitForSeconds(startDelay);
        while (true)
        {
            yield return new WaitForSeconds(idleDelay);
            Transform target = PickTarget();
            if (target == null) continue;
            Debug.Log("Claw going for: " + target.name);
            yield return RunGrabSequence(target);
        }
    }

    public IEnumerator PlayVictimScene(Transform victim)
    {
        if (aiRoutine != null) StopCoroutine(aiRoutine);
        yield return RunGrabSequence(victim);
        aiRoutine = StartCoroutine(AILoop());
    }

    IEnumerator RunGrabSequence(Transform target)
    {
        if (fingers) fingers.Open();
        yield return MoveXZ(() => target.position);

        if (telegraphLight) telegraphLight.SetActive(true);
        yield return new WaitForSeconds(telegraphTime);
        if (telegraphLight) telegraphLight.SetActive(false);

        yield return MoveY(target.position.y + grabHeightOffset, descendSpeed);

        if (fingers)
        {
            fingers.Close();
            yield return new WaitUntil(() => !fingers.IsMoving);
        }
        TryGrab();
        if (carried == null) Debug.Log("Claw missed.");
        yield return new WaitForSeconds(0.2f);

        yield return MoveY(startGripY, ascendSpeed);

        if (carried != null && chutePoint != null)
        {
            Transform toy = carried;

            Vector3 carryOffset = toy.position - GripPos;
            carryOffset.y = 0f;
            yield return MoveXZ(() => chutePoint.position - carryOffset, true);

            if (carried != null)
                yield return MoveY(Mathf.Min(chutePoint.position.y, startGripY), descendSpeed, true);

            if (carried != null)
            {
                if (fingers) fingers.Open();
                yield return new WaitForSeconds(0.3f);
            }

            if (carried != null)
            {
                Release();
                delivered.Add(toy);
                PlushieDelivered?.Invoke(toy);
            }

            yield return MoveY(startGripY, ascendSpeed);
        }
        else if (carried != null)
        {
            Release();
        }

        yield return MoveXZ(() => homePos);
    }

    public void EscapeFromClaw(Transform toy)
    {
        if (carried == null || carried != toy) return;

        if (fingers) fingers.Open();
        Release();
        immuneUntil[toy] = Time.time + escapeImmunity;
        Debug.Log(toy.name + " wriggled free!");
    }

    Transform PickTarget()
    {
        Transform best = null;
        float bestScore = float.MaxValue;

        foreach (ClawTarget ct in FindObjectsByType<ClawTarget>(FindObjectsSortMode.None))
        {
            Transform t = ct.transform;
            if (delivered.Contains(t)) continue;
            if (immuneUntil.TryGetValue(t, out float until) && Time.time < until) continue;
            if (!IsTargetable(t)) continue;

            float score = FlatDistance(t.position, GripPos) - ct.priorityBonus;
            Rigidbody rb = ct.GetComponent<Rigidbody>();
            if (rb != null && rb.linearVelocity.magnitude > 0.5f) score -= movingBonus;
            if (score < bestScore) { bestScore = score; best = t; }
        }
        return best;
    }

    protected virtual bool IsTargetable(Transform t) => true;

    void TryGrab()
    {
        Collider[] hits = Physics.OverlapSphere(GripPos, grabRadius);
        foreach (Collider c in hits)
        {
            Rigidbody rb = c.attachedRigidbody;
            CharacterController cc = rb == null ? c.GetComponentInParent<CharacterController>() : null;
            Transform root = rb != null ? rb.transform : (cc != null ? cc.transform : null);

            if (root == null || root.GetComponent<ClawTarget>() == null) continue;
            if (delivered.Contains(root)) continue;
            if (immuneUntil.TryGetValue(root, out float until) && Time.time < until) continue;
            if (rb != null && rb.mass > maxLiftMass)
            {
                Debug.Log(root.name + " is too heavy to lift (mass " + rb.mass + " > " + maxLiftMass + ").");
                continue;
            }

            carried = root;
            if (rb != null) rb.isKinematic = true;
            if (cc != null) cc.enabled = false;
            carried.SetParent(transform, true);
            carried.SendMessage("OnGrabbed", this, SendMessageOptions.DontRequireReceiver);
            Debug.Log("Claw grabbed: " + carried.name);
            return;
        }
    }

    void Release()
    {
        Rigidbody rb = carried.GetComponent<Rigidbody>();
        CharacterController cc = carried.GetComponent<CharacterController>();
        carried.SetParent(null, true);
        if (rb != null)
        {
            rb.isKinematic = false;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
        if (cc != null) cc.enabled = true;
        Transform released = carried;
        carried = null;
        released.SendMessage("OnReleased", SendMessageOptions.DontRequireReceiver);
    }

    IEnumerator MoveXZ(System.Func<Vector3> getTarget, bool requireCarried = false)
    {
        float timer = 0f;
        while (timer < moveTimeout)
        {
            if (requireCarried && carried == null) yield break;

            timer += Time.deltaTime;
            Vector3 goal = getTarget();

            if (playArea != null)
            {
                Bounds b = playArea.bounds;
                goal.x = Mathf.Clamp(goal.x, b.min.x, b.max.x);
                goal.z = Mathf.Clamp(goal.z, b.min.z, b.max.z);
            }

            Vector3 grip = GripPos;
            Vector3 delta = new Vector3(goal.x - grip.x, 0f, goal.z - grip.z);
            if (delta.sqrMagnitude < 0.01f) yield break;

            transform.position += Vector3.ClampMagnitude(delta, moveSpeed * Time.deltaTime);
            yield return null;
        }
        Debug.LogWarning("ClawController: a horizontal move timed out. The goal is probably moving or unreachable (is the Chute Point or Play Area in the wrong place?).", this);
    }

    IEnumerator MoveY(float targetY, float speed, bool requireCarried = false)
    {
        float timer = 0f;
        while (timer < moveTimeout && Mathf.Abs(GripPos.y - targetY) > 0.01f)
        {
            if (requireCarried && carried == null) yield break;

            timer += Time.deltaTime;
            float newY = Mathf.MoveTowards(GripPos.y, targetY, speed * Time.deltaTime);
            transform.position += new Vector3(0f, newY - GripPos.y, 0f);
            yield return null;
        }
    }

    static float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f; b.y = 0f;
        return Vector3.Distance(a, b);
    }

    void OnDrawGizmosSelected()
    {
        if (chutePoint)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(chutePoint.position, 0.4f);
        }
        if (gripPoint)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(gripPoint.position, grabRadius);
        }
    }
}