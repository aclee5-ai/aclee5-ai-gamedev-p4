using UnityEngine;

public class ClawFingers : MonoBehaviour
{
    public Transform[] fingers;
    [HideInInspector] public Quaternion[] openRot;
    [HideInInspector] public Quaternion[] closedRot;
    public float speed = 3f;

    float amount;
    float goal;

    public bool IsMoving => !Mathf.Approximately(amount, goal);

    public void Open()  { goal = 0f; }
    public void Close() { goal = 1f; }

    void Start() { Apply(); }

    void Update()
    {
        if (!IsMoving) return;
        amount = Mathf.MoveTowards(amount, goal, speed * Time.deltaTime);
        Apply();
    }

    void Apply()
    {
        if (openRot == null || closedRot == null) return;
        if (openRot.Length != fingers.Length || closedRot.Length != fingers.Length) return;

        float eased = Mathf.SmoothStep(0f, 1f, amount);
        for (int i = 0; i < fingers.Length; i++)
            fingers[i].localRotation = Quaternion.Slerp(openRot[i], closedRot[i], eased);
    }

    [ContextMenu("Record Open Pose")]
    void RecordOpen()
    {
        openRot = new Quaternion[fingers.Length];
        for (int i = 0; i < fingers.Length; i++) openRot[i] = fingers[i].localRotation;
    }

    [ContextMenu("Record Closed Pose")]
    void RecordClosed()
    {
        closedRot = new Quaternion[fingers.Length];
        for (int i = 0; i < fingers.Length; i++) closedRot[i] = fingers[i].localRotation;
    }

    [ContextMenu("Apply Open Pose")]
    void ApplyOpenInEditor()
    {
        if (openRot == null || openRot.Length != fingers.Length) return;
        for (int i = 0; i < fingers.Length; i++) fingers[i].localRotation = openRot[i];
    }
}