using UnityEngine;

public static class InteractPrompt
{
    static string text = "";
    static float progress = -1f;
    static int frame = -1;

    public static void Show(string message, float progress01 = -1f)
    {
        text = message;
        progress = progress01;
        frame = Time.frameCount;
    }

    public static void Draw()
    {
        if (frame != Time.frameCount || string.IsNullOrEmpty(text)) return;

        float w = 420f;
        float x = (Screen.width - w) / 2f;
        float y = Screen.height - 170f;

        GUIStyle style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 26,
            fontStyle = FontStyle.Bold
        };
        style.normal.textColor = Color.white;
        GUI.Label(new Rect(x, y - 40f, w, 40f), text, style);

        if (progress >= 0f)
        {
            Color old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(new Rect(x, y, w, 22f), Texture2D.whiteTexture);
            GUI.color = Color.Lerp(Color.yellow, Color.green, Mathf.Clamp01(progress));
            GUI.DrawTexture(new Rect(x + 3f, y + 3f, (w - 6f) * Mathf.Clamp01(progress), 16f), Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}

public static class QuickAudio
{
    public static void Play2D(AudioClip clip, float volume = 1f)
    {
        if (clip == null) return;

        GameObject go = new GameObject("QuickAudio");
        AudioSource src = go.AddComponent<AudioSource>();
        src.clip = clip;
        src.volume = Mathf.Clamp01(volume);
        src.spatialBlend = 0f;
        src.Play();
        UnityEngine.Object.Destroy(go, clip.length + 0.1f);
    }
}