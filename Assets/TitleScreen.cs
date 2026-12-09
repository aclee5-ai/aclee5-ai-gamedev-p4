using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class TitleScreen : MonoBehaviour
{
    public string gameTitle = "CLAW-STROPHOBIA";
    public string subtitle = "Collect coins, jam the gears, and escape the machine!";
    public string controlsHint = "WASD: Move   |   Hold E: Interact   |   Mash A/D: Escape Claw   |   ESC: Quit";
    public Texture2D backgroundImage;

    [Header("Optional")]
    public IntroCutscene introCutscene;

    public static bool IsOpen { get; private set; }
    bool started;

    void Awake()
    {
        IsOpen = true;
        started = false;
        UnlockCursor();
    }

    void OnEnable()
    {
        IsOpen = true;
        started = false;
        UnlockCursor();
    }

    void OnDisable()
    {
        IsOpen = false;
    }

    void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus && !started)
            UnlockCursor();
    }

    void UnlockCursor()
    {
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void Update()
    {
        if (started) return;

        UnlockCursor();

        bool startPressed = false;
        bool quitPressed = false;

#if ENABLE_INPUT_SYSTEM
        Keyboard kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) startPressed = true;
            if (kb.escapeKey.wasPressedThisFrame) quitPressed = true;
        }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space)) startPressed = true;
        if (Input.GetKeyDown(KeyCode.Escape)) quitPressed = true;
#endif

        if (startPressed) StartGame();
        if (quitPressed) QuitGame();
    }

    void StartGame()
    {
        started = true;
        IsOpen = false;
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (introCutscene == null)
            introCutscene = FindFirstObjectByType<IntroCutscene>();
        if (introCutscene != null)
            introCutscene.Play();
    }

    void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void OnGUI()
    {
        if (started) return;

        GUI.depth = -100;

        Color old = GUI.color;
        if (backgroundImage != null)
        {
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), backgroundImage, ScaleMode.ScaleAndCrop);
            GUI.color = new Color(0f, 0f, 0f, 0.55f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        }
        else
        {
            GUI.color = new Color(0.08f, 0.08f, 0.12f, 0.95f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        }
        GUI.color = old;

        int titleSize = Mathf.Clamp(Mathf.RoundToInt(Screen.width * 0.055f), 32, 64);
        int subSize = Mathf.Clamp(Mathf.RoundToInt(Screen.width * 0.022f), 16, 26);

        GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = titleSize,
            fontStyle = FontStyle.Bold,
            wordWrap = true
        };
        titleStyle.normal.textColor = Color.white;

        GUIStyle subStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = subSize,
            wordWrap = true
        };
        subStyle.normal.textColor = new Color(0.9f, 0.9f, 0.9f);

        GUIStyle btnStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 28,
            fontStyle = FontStyle.Bold
        };

        float w = Screen.width * 0.85f;
        float x = (Screen.width - w) / 2f;

        GUI.Label(new Rect(x, Screen.height * 0.22f, w, 90f), gameTitle, titleStyle);
        GUI.Label(new Rect(x, Screen.height * 0.36f, w, 70f), subtitle, subStyle);

        if (GUI.Button(new Rect(Screen.width / 2f - 120f, Screen.height * 0.52f, 240f, 65f), "PLAY", btnStyle))
            StartGame();

        GUI.Label(new Rect(x, Screen.height - 90f, w, 60f), controlsHint, subStyle);
    }
}
