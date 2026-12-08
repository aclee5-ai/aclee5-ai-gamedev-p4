using UnityEngine;

[RequireComponent(typeof(Collider))]
public class ScrapPickup : MonoBehaviour
{
    public string pickupMessage = "You picked up a piece of scrap metal!";
    public AudioClip pickupSound;

    public bool IsCollected { get; private set; }

    void Start()
    {
        Collider col = GetComponent<Collider>();
        if (!col.isTrigger)
            Debug.LogWarning("ScrapPickup '" + name + "': its Collider needs 'Is Trigger' ticked, or the player can't pick it up.", this);
    }

    void OnTriggerEnter(Collider other)
    {
        if (IsCollected) return;
        if (GameSession.Instance == null || !GameSession.Instance.IsPlayerCollider(other)) return;

        IsCollected = true;
        QuickAudio.Play2D(pickupSound);
        GameSession.Instance.ShowMessage(pickupMessage);
        gameObject.SetActive(false);
    }
}