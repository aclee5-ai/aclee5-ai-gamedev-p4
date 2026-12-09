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

        int dynamicFontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.width * 0.022f), 16, 26);

        GUIStyle style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = dynamicFontSize,
            fontStyle = FontStyle.Bold,
            wordWrap = true
        };
        style.normal.textColor = Color.white;
        style.padding = new RectOffset(8, 8, 8, 8);

        float maxW = Screen.width * 0.9f;
        float boxH = 90f;
        float x = (Screen.width - maxW) / 2f;
        float barY = Screen.height - 90f;
        float labelY = barY - boxH - 6f;

        GUI.Label(new Rect(x, labelY, maxW, boxH), text, style);

        if (progress >= 0f)
        {
            float barW = Mathf.Min(420f, Screen.width * 0.6f);
            float barX = (Screen.width - barW) / 2f;
            Color old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(new Rect(barX, barY, barW, 22f), Texture2D.whiteTexture);
            GUI.color = Color.Lerp(Color.yellow, Color.green, Mathf.Clamp01(progress));
            GUI.DrawTexture(new Rect(barX + 3f, barY + 3f, (barW - 6f) * Mathf.Clamp01(progress), 16f), Texture2D.whiteTexture);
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