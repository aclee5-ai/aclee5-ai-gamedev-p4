using UnityEngine;

public class GearSpinner : MonoBehaviour
{
    public Vector3 axis = Vector3.forward;
    public float speed = 60f;

    float currentSpeed;
    float targetSpeed;
    float changeRate;

    void Awake()
    {
        currentSpeed = speed;
        targetSpeed = speed;
    }

    void Update()
    {
        if (changeRate > 0f)
            currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, changeRate * Time.deltaTime);
        else
            currentSpeed = targetSpeed;

        if (Mathf.Abs(currentSpeed) > 0.01f)
            transform.Rotate(axis, currentSpeed * Time.deltaTime, Space.Self);
    }

    public void SpeedTo(float newSpeed, float seconds)
    {
        targetSpeed = newSpeed;
        changeRate = seconds > 0.01f ? Mathf.Abs(newSpeed - currentSpeed) / seconds : 0f;
    }

    public void Jam(float seconds)
    {
        SpeedTo(0f, seconds);
    }
}