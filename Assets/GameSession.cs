using UnityEngine;
using UnityEngine.SceneManagement;

public class GameSession : MonoBehaviour
{
    public static GameSession Instance { get; private set; }

    [Header("References")]
    public Transform player;
    public ClawController claw;
    public ExitHatch exitHatch;

    [Header("Claw escalation (applied each time a coin is collected)")]
    public float speedMultiplier = 1.15f;
    public float telegraphStep = 0.1f;
    public float minTelegraphTime = 0.5f;
    public float idleDelayStep = 0.2f;
    public float minIdleDelay = 0.5f;

    enum State { Playing, Won, Lost }
    State state = State.Playing;

    int coins;
    string message = "";
    float messageUntil;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        Time.timeScale = 1f;
        if (claw) claw.PlushieDelivered += OnPlushieDelivered;

        if (player == null)
        {
            Debug.LogError("GameSession: Player is not assigned. Coins and interactions won't work.", this);
        }
        else
        {
            bool hasBody =
                player.GetComponentInParent<Rigidbody>() != null || player.GetComponentInChildren<Rigidbody>() != null ||
                player.GetComponentInParent<CharacterController>() != null || player.GetComponentInChildren<CharacterController>() != null;
            if (!hasBody)
                Debug.LogWarning("GameSession: the Player has no Rigidbody or Character Controller. Triggers can't detect it and the claw can't lift it.", this);
        }
    }

    void OnDestroy()
    {
        if (claw) claw.PlushieDelivered -= OnPlushieDelivered;
        if (Instance == this) Instance = null;
    }

    public int CoinsHeld => coins;

    public bool HasCoins(int amount)
    {
        return coins >= amount;
    }

    public bool TrySpendCoins(int amount)
    {
        if (coins < amount) return false;
        coins -= amount;
        return true;
    }

    public void CollectToken()
    {
        if (state != State.Playing) return;
        coins++;

        if (claw)
        {
            claw.moveSpeed *= speedMultiplier;
            claw.telegraphTime = Mathf.Max(minTelegraphTime, claw.telegraphTime - telegraphStep);
            claw.idleDelay = Mathf.Max(minIdleDelay, claw.idleDelay - idleDelayStep);
        }
    }

    public bool IsPlayer(Transform t)
    {
        return player != null && t != null && (t == player || t.IsChildOf(player));
    }

    public bool IsPlayerCollider(Collider c)
    {
        if (player == null || c == null) return false;
        if (IsPlayer(c.transform)) return true;

        Transform owner = c.attachedRigidbody != null ? c.attachedRigidbody.transform
                        : (c is CharacterController ? c.transform : null);
        return owner != null && player.IsChildOf(owner);
    }

    public void UnlockExit(string text = "The vent is open! Get out!")
    {
        if (exitHatch) exitHatch.SetUnlocked(true);
        ShowMessage(text);
    }

    public void TouchHatch(bool unlocked)
    {
        if (state != State.Playing) return;
        if (unlocked) Win();
        else ShowMessage("It's still locked.");
    }

    void OnPlushieDelivered(Transform toy)
    {
        bool isPlayer = IsPlayer(toy) || (player != null && toy != null && player.IsChildOf(toy));
        if (isPlayer) Lose();
    }

    void Win()
    {
        state = State.Won;
        Time.timeScale = 0f;
    }

    void Lose()
    {
        state = State.Lost;
        Time.timeScale = 0f;
    }

    public void ShowMessage(string text)
    {
        message = text;
        messageUntil = Time.unscaledTime + 2.5f;
    }

    void OnGUI()
    {
        GUIStyle big = new GUIStyle(GUI.skin.label) { fontSize = 28, fontStyle = FontStyle.Bold };
        big.normal.textColor = Color.white;

        GUI.Label(new Rect(20, 20, 500, 40), "Coins: " + coins, big);

        if (state == State.Playing && Time.unscaledTime < messageUntil)
            GUI.Label(new Rect(20, 60, 900, 40), message, big);

        if (state == State.Playing)
            InteractPrompt.Draw();

        if (state != State.Playing)
        {
            string title = state == State.Won ? "You escaped!" : "You got won by the claw...";
            GUIStyle center = new GUIStyle(big) { alignment = TextAnchor.MiddleCenter, fontSize = 40 };
            GUI.Label(new Rect(0, Screen.height * 0.35f, Screen.width, 60), title, center);

            if (GUI.Button(new Rect(Screen.width / 2f - 100, Screen.height * 0.35f + 80, 200, 50), "Restart"))
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
        }
    }
}