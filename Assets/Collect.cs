using UnityEngine;

[RequireComponent(typeof(Collider))]
public class Collect : MonoBehaviour
{

public AudioClip collectSound;
    public float spinSpeed = 90f;
    public float bobHeight = 0.1f;
    public float bobSpeed = 2f;

    Vector3 startPos;

    void Start()
    {
        startPos = transform.position;

        Collider col = GetComponent<Collider>();
        if (!col.isTrigger)
            Debug.LogWarning("Token '" + name + "': its Collider needs 'Is Trigger' ticked, or the player will bump into it instead of collecting it.", this);
    }

    void Update()
    {
        transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
        Vector3 p = startPos;
        p.y += Mathf.Sin(Time.time * bobSpeed) * bobHeight;
        transform.position = p;
    }

    void OnTriggerEnter(Collider other)
    {
        if (GameSession.Instance == null)
        {
            Debug.LogWarning("Token: there is no GameSession in the scene (or the script isn't attached to an object).", this);
            return;
        }

        if (!GameSession.Instance.IsPlayerCollider(other))
        {
            if (other.attachedRigidbody != null || other is CharacterController)
                Debug.Log("Token touched by '" + other.name + "', which isn't recognized as the player. If that IS the player, check GameSession > Player.", this);
            return;
        }

        if (collectSound) AudioSource.PlayClipAtPoint(collectSound, transform.position);
        GameSession.Instance.Collecting();
        Destroy(gameObject);
    }
}
