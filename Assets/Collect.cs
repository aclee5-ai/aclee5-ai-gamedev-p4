using UnityEngine;
using UnityEngine.Audio;

[RequireComponent(typeof(Collider))]
public class Collect : MonoBehaviour
{
    [Header("Sound")]
    public AudioClip collectSound;
    [Range(0f, 1f)] public float volume = 1f;
    public AudioMixerGroup mixerGroup;

    [Header("Motion")]
    public float spinSpeed = 90f;
    public float bobHeight = 0.1f;
    public float bobSpeed = 2f;

    float bobOffset;

    void Start()
    {
        Collider col = GetComponent<Collider>();
        if (!col.isTrigger)
            Debug.LogWarning("Token '" + name + "': its Collider needs 'Is Trigger' ticked, or the player will bump into it instead of collecting it.", this);
    }

    void Update()
    {
        transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);

        float newOffset = Mathf.Sin(Time.time * bobSpeed) * bobHeight;
        transform.position += Vector3.up * (newOffset - bobOffset);
        bobOffset = newOffset;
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

        PlayCollectSound();
        GameSession.Instance.CollectToken();
        Destroy(gameObject);
    }

    void PlayCollectSound()
    {
        if (collectSound == null) return;

        GameObject go = new GameObject("TokenCollectSound");
        AudioSource src = go.AddComponent<AudioSource>();
        src.clip = collectSound;
        src.volume = volume;
        src.spatialBlend = 0f;
        if (mixerGroup) src.outputAudioMixerGroup = mixerGroup;
        src.Play();
        Destroy(go, collectSound.length + 0.1f);
    }
}