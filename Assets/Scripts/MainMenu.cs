using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;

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
    bool stationOn = true;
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

    // QualitySettings alone does nothing under URP: shadow distance, cascades, MSAA and render
    // scale all live on the pipeline asset, and the shadow pass is switched on the light itself.
    // That is why setting LOW changed nothing on his phone — the settings were being written
    // somewhere the renderer never read.
    void ApplyQuality(int level)
    {
        quality = Mathf.Clamp(level, 0, 2);
        PlayerPrefs.SetInt("quality", quality);

        float shadowDistance = 0f;
        int cascades = 1;
        int msaa = 1;
        float scale = 0.6f;
        LightShadows shadows = LightShadows.None;
        switch (quality)
        {
            case 0: shadowDistance = 0f; cascades = 1; msaa = 1; scale = 0.6f; shadows = LightShadows.None; break;
            case 1: shadowDistance = 50f; cascades = 1; msaa = 1; scale = 0.8f; shadows = LightShadows.Hard; break;
            default: shadowDistance = 120f; cascades = 2; msaa = 2; scale = 1f; shadows = LightShadows.Soft; break;
        }

        ScalableBufferManager.ResizeBuffers(scale, scale);
        QualitySettings.shadows = shadows == LightShadows.None ? ShadowQuality.Disable : ShadowQuality.All;
        QualitySettings.shadowDistance = shadowDistance;
        QualitySettings.antiAliasing = msaa;

        // The pipeline asset is reached by reflection on purpose: naming the URP types here would
        // tie this script to the render pipeline package at compile time, and the project adds URP
        // after the scripts are first compiled, so that reference does not exist yet.
        var pipeline = GraphicsSettings.currentRenderPipeline;
        if (pipeline != null)
        {
            SetPipeline(pipeline, "shadowDistance", shadowDistance);
            SetPipeline(pipeline, "shadowCascadeCount", cascades);
            SetPipeline(pipeline, "msaaSampleCount", msaa);
            SetPipeline(pipeline, "renderScale", scale);
            // HDR stays on at every level: the ACES tonemapper needs it, and turning it off for
            // LOW is what blew the whole frame out to white in the player while the editor, which
            // kept HDR, looked right.
            SetPipeline(pipeline, "supportsHDR", true);
        }
        else Debug.LogWarning("[MENU] no render pipeline asset to configure; quality is only partly applied");

        int lights = 0;
        foreach (var light in FindObjectsOfType<Light>())
        {
            if (light.type != LightType.Directional) continue;
            light.shadows = shadows;
            lights++;
        }
        ApplyVisualBudget(quality);
        PlayerPrefs.Save();
        Debug.Log("[MENU] quality " + QualityNames[quality] + ": shadows " + shadows + " at " + shadowDistance
                  + " m, cascades " + cascades + ", msaa " + msaa + ", render scale " + scale
                  + ", directional lights set " + lights + ", urp asset " + (pipeline != null));
    }

    // He has given a standing green light to cut visuals for speed, so LOW is a real cut and not
    // only a resolution change: no shadows, no fog, a short far plane, and the glass switched off.
    // The glass is the most expensive thing in the scene — a 300 m transparent roof and every
    // window pane is overdraw, which a phone pays for in fill rate however few vertices there are.
    void ApplyVisualBudget(int level)
    {
        bool low = level == 0;
        RenderSettings.fog = !low;
        foreach (var camera in FindObjectsOfType<Camera>())
            camera.farClipPlane = low ? 1500f : 4000f;

        int glass = 0;
        foreach (var r in FindObjectsOfType<Renderer>())
        {
            if (r == null) continue;
            bool isGlass = false;
            foreach (var m in r.sharedMaterials)
                if (m != null && m.name.ToLowerInvariant().Contains("glass")) { isGlass = true; break; }
            if (!isGlass) continue;
            r.enabled = !low;
            glass++;
        }
        // The editor stills are tonemapped and the player is not, which is why every colour in
        // the player washes out to white. Post processing is switched on the camera's pipeline
        // data component, reached by name because naming the URP types breaks the first compile.
        // The player is lit much harder than the editor render: the same scene that reads properly
        // in a still comes out pale yellow and white on the device. Pull the ambient and the sun
        // back so the colours have somewhere to sit.
        RenderSettings.ambientIntensity = level == 0 ? 0.6f : 0.85f;
        int lights = 0;
        foreach (var light in FindObjectsOfType<Light>())
        {
            if (light.type != LightType.Directional) continue;
            light.intensity = level == 0 ? 0.85f : 1.0f;
            lights++;
        }
        Debug.Log("[MENU] lighting: ambient " + RenderSettings.ambientIntensity + ", directional lights " + lights);

        int postOn = 0;
        foreach (var camera in FindObjectsOfType<Camera>())
        {
            foreach (var component in camera.GetComponents<Component>())
            {
                if (component == null || component.GetType().Name != "UniversalAdditionalCameraData") continue;
                var flag = component.GetType().GetProperty("renderPostProcessing");
                if (flag != null && flag.CanWrite) { flag.SetValue(component, true); postOn++; }
            }
        }
        Debug.Log("[MENU] post processing enabled on " + postOn + " cameras");

        Application.targetFrameRate = 60;
        Debug.Log("[MENU] visual budget " + QualityNames[level] + ": fog " + RenderSettings.fog
                  + ", far plane " + (low ? 1500 : 4000) + ", glass renderers " + glass
                  + (low ? " switched off" : " on"));
    }

    static void SetPipeline(object pipeline, string name, object value)
    {
        var property = pipeline.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
        if (property == null || !property.CanWrite)
        {
            Debug.LogWarning("[MENU] pipeline has no " + name);
            return;
        }
        property.SetValue(pipeline, value);
    }

    // Turning the station off is a measurement switch: if the frame rate jumps with the station
    // hidden, the cost is its geometry and its glass, and if it does not, it is the train.
    public static void ShowStation(bool show)
    {
        var station = GameObject.Find("Alexandria Masr station");
        if (station == null) return;
        foreach (var r in station.GetComponentsInChildren<Renderer>()) r.enabled = show;
        Debug.Log("[MENU] station renderers " + (show ? "on" : "off"));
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

        if (SmallButton(new Rect(64f, 516f, 470f, 76f), soundOn ? "SOUND  ON" : "SOUND  OFF"))
            ApplySound(!soundOn);

        if (SmallButton(new Rect(64f, 624f, 470f, 76f), stationOn ? "STATION  ON" : "STATION  OFF"))
        {
            stationOn = !stationOn;
            ShowStation(stationOn);
        }

        if (SmallButton(new Rect(64f, 716f, 470f, 76f), "BACK")) Show(Page.Menu);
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
