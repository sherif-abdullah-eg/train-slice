using UnityEngine;

// The front screen: play, settings, exit, over the game's own station instead of straight into
// the cab. He asked for it after the reference frame he sent, so the shape is his: a title block,
// one large primary button, then the two smaller ones. The background is the live scene with the
// train standing at the platform, not a picture, and the words are ours.
public class MainMenu : MonoBehaviour
{
    public enum Page { Menu, Settings, Playing }

    public TrainDrive drive;
    public TrainCameras cameras;
    public TrainHud hud;

    public static Page Current = Page.Menu;
    public static bool Blocking { get { return Current != Page.Playing; } }

    const float VirtualWidth = 1600f;
    const float VirtualHeight = 900f;

    int quality;                 // 0 low, 1 medium, 2 high
    bool soundOn = true;

    static readonly string[] QualityNames = { "LOW", "MEDIUM", "HIGH" };

    void Start()
    {
        if (drive == null) drive = FindObjectOfType<TrainDrive>();
        if (cameras == null) cameras = FindObjectOfType<TrainCameras>();
        if (hud == null) hud = FindObjectOfType<TrainHud>();

        quality = PlayerPrefs.GetInt("quality", 0);      // low by default: the one that runs
        soundOn = PlayerPrefs.GetInt("sound", 1) == 1;
        ApplyQuality(quality);
        ApplySound(soundOn);
        Show(Page.Menu);
    }

    void Show(Page screen)
    {
        Current = screen;
        bool playing = screen == Page.Playing;
        if (drive != null) drive.enabled = playing;
        if (hud != null) hud.enabled = playing;
        if (cameras != null)
        {
            cameras.enabled = true;      // the menu stands the camera at the platform
            cameras.view = 0;
        }
        Time.timeScale = playing ? 1f : 0f;
    }

    public void Play() { Show(Page.Playing); }

    void ApplyQuality(int level)
    {
        quality = Mathf.Clamp(level, 0, 2);
        PlayerPrefs.SetInt("quality", quality);
        switch (quality)
        {
            case 0:
                // Nine frames a second on his phone was fill rate, not geometry: draw at 60% of
                // the screen and let the phone stretch it.
                ScalableBufferManager.ResizeBuffers(0.6f, 0.6f);
                QualitySettings.shadows = ShadowQuality.Disable;
                QualitySettings.shadowDistance = 0f;
                QualitySettings.globalTextureMipmapLimit = 2;
                QualitySettings.antiAliasing = 0;
                break;
            case 1:
                ScalableBufferManager.ResizeBuffers(0.8f, 0.8f);
                QualitySettings.shadows = ShadowQuality.HardOnly;
                QualitySettings.shadowDistance = 60f;
                QualitySettings.globalTextureMipmapLimit = 1;
                QualitySettings.antiAliasing = 0;
                break;
            default:
                ScalableBufferManager.ResizeBuffers(1f, 1f);
                QualitySettings.shadows = ShadowQuality.All;
                QualitySettings.shadowDistance = 120f;
                QualitySettings.globalTextureMipmapLimit = 0;
                QualitySettings.antiAliasing = 2;
                break;
        }
        QualitySettings.shadowCascades = quality == 2 ? 2 : 1;
        PlayerPrefs.Save();
        Debug.Log("[MENU] quality " + QualityNames[quality] + ": shadows " + QualitySettings.shadows
                  + ", distance " + QualitySettings.shadowDistance + ", texture mip limit "
                  + QualitySettings.globalTextureMipmapLimit);
    }

    void ApplySound(bool on)
    {
        soundOn = on;
        PlayerPrefs.SetInt("sound", on ? 1 : 0);
        AudioListener.volume = on ? 1f : 0f;
        PlayerPrefs.Save();
    }

    void OnGUI()
    {
        if (!Blocking) return;
        float scale = Screen.height / VirtualHeight;
        float offsetX = (Screen.width - VirtualWidth * scale) * 0.5f;
        var previous = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(new Vector3(offsetX, 0f, 0f), Quaternion.identity, new Vector3(scale, scale, 1f));

        // A dark panel down the left, so the words sit on something instead of on the station.
        DrawRect(new Rect(0f, 0f, 620f, VirtualHeight), new Color(0.03f, 0.04f, 0.05f, 0.82f));

        // The name block he asked for: SHIFU, then STUDIO with EG picked out in red, then the
        // game's own name under it. Our type, our spacing; only the shape is his.
        var nameStyle = new GUIStyle(GUI.skin.label) { fontSize = 86, fontStyle = FontStyle.Bold };
        nameStyle.normal.textColor = new Color(1f, 1f, 1f, 0.97f);
        GUI.Label(new Rect(62f, 96f, 540f, 100f), "SHIFU", nameStyle);

        var studioStyle = new GUIStyle(GUI.skin.label) { fontSize = 54, fontStyle = FontStyle.Bold };
        studioStyle.normal.textColor = new Color(0.93f, 0.94f, 0.96f, 0.95f);
        GUI.Label(new Rect(64f, 196f, 540f, 64f), "STUDIO", studioStyle);

        float studioWidth = studioStyle.CalcSize(new GUIContent("STUDIO")).x;
        var egStyle = new GUIStyle(studioStyle);
        egStyle.normal.textColor = new Color(0.88f, 0.16f, 0.12f, 1f);
        GUI.Label(new Rect(64f + studioWidth + 18f, 196f, 200f, 64f), "EG", egStyle);

        var rule = new GUIStyle(GUI.skin.label);
        DrawRect(new Rect(64f, 272f, studioWidth + 120f, 4f), new Color(0.88f, 0.16f, 0.12f, 0.9f));

        var sub = new GUIStyle(GUI.skin.label) { fontSize = 30 };
        sub.normal.textColor = new Color(0.78f, 0.80f, 0.84f, 0.9f);
        GUI.Label(new Rect(66f, 292f, 540f, 40f), "Alexandria Masr  -  Train Slice", sub);

        if (Current == Page.Menu) DrawMain(); else DrawSettings();
        GUI.matrix = previous;
    }

    void DrawMain()
    {
        if (BigButton(new Rect(64f, 380f, 470f, 108f), "PLAY")) Play();
        if (SmallButton(new Rect(64f, 512f, 470f, 86f), "SETTINGS")) Show(Page.Settings);
        if (SmallButton(new Rect(64f, 618f, 470f, 86f), "EXIT")) Quit();
    }

    void DrawSettings()
    {
        var label = new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold };
        label.normal.textColor = new Color(1f, 1f, 1f, 0.95f);
        // Clear of the name block above it: the first layout put GRAPHICS on top of the subtitle.
        GUI.Label(new Rect(64f, 372f, 500f, 40f), "GRAPHICS", label);

        if (SmallButton(new Rect(64f, 424f, 470f, 84f), QualityNames[quality] + "  >"))
            ApplyQuality((quality + 1) % 3);

        if (SmallButton(new Rect(64f, 524f, 470f, 84f), soundOn ? "SOUND  ON" : "SOUND  OFF"))
            ApplySound(!soundOn);

        if (SmallButton(new Rect(64f, 672f, 470f, 84f), "BACK")) Show(Page.Menu);
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    bool BigButton(Rect rect, string text)
    {
        var previous = GUI.backgroundColor;
        GUI.backgroundColor = new Color(0.80f, 0.13f, 0.10f, 1f);
        bool pressed = GUI.Button(rect, text, BigStyle());
        GUI.backgroundColor = previous;
        return pressed;
    }

    bool SmallButton(Rect rect, string text)
    {
        var previous = GUI.backgroundColor;
        GUI.backgroundColor = new Color(0.16f, 0.18f, 0.21f, 1f);
        bool pressed = GUI.Button(rect, text, SmallStyle());
        GUI.backgroundColor = previous;
        return pressed;
    }

    static GUIStyle BigStyle()
    {
        return new GUIStyle(GUI.skin.button)
        {
            fontSize = 44,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = Color.white },
        };
    }

    static GUIStyle SmallStyle()
    {
        return new GUIStyle(GUI.skin.button)
        {
            fontSize = 32,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(0.92f, 0.93f, 0.95f) },
        };
    }

    static void DrawRect(Rect rect, Color colour)
    {
        var previous = GUI.color;
        GUI.color = colour;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }
}
