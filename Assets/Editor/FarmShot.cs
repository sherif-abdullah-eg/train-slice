using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Frames of the farm, taken from the game's own camera in play mode, the same way the train's frames
// are taken: pose and capture in the same tick, so nothing moves between them, and a second capture
// with the screen so the HUD is in the picture.
public static class FarmShot
{
    const string ScenePath = "Assets/Scenes/Farm.unity";

    static int ticks;
    static bool done;

    public static void Run()
    {
        if (UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline == null)
        {
            var urp = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.RenderPipelineAsset>(
                "Assets/Settings/URP-Pipeline.asset");
            if (urp != null)
            {
                UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline = urp;
                QualitySettings.renderPipeline = urp;
                Debug.Log("[FARM] URP pipeline was missing; restored " + urp.name);
            }
        }
        if (!File.Exists(ScenePath))
        {
            Debug.LogError("[FARM] no scene at " + ScenePath);
            EditorApplication.Exit(1);
            return;
        }
        Directory.CreateDirectory("renders");

        string q = System.Environment.GetEnvironmentVariable("PLAY_QUALITY");
        int level;
        if (int.TryParse(q, out level))
        {
            level = Mathf.Clamp(level, 0, 2);
            PlayerPrefs.SetInt("quality", level);
            PlayerPrefs.Save();
            Debug.Log("[FARM] quality level forced to " + level);
        }

        EditorSceneManager.OpenScene(ScenePath);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
        EditorApplication.update += Tick;
        Debug.Log("[FARM] entering play mode");
        EditorApplication.EnterPlaymode();
    }

    static void Tick()
    {
        if (done) return;
        ticks++;
        var game = Object.FindObjectOfType<FarmGame>();
        if (game == null) return;

        // The road, looking north up it: canal and palms on the left, wheat on the right, the house at
        // the end. This is the frame that answers whether it reads as a delta village at dawn.
        if (ticks == 40)
        {
            // One frame that answers "is this rural Egypt": the buffalo ahead on the canal bank, the
            // wheat on the right, the palms and the water on the left, and the village on the horizon.
            game.Teleport(new Vector3(-29f, 0f, 36f), 187f, -4f);
            Capture("play_farm_road");
        }
        // At the field edge, looking down at the wheat: the detail that has to hold at arm's length.
        if (ticks == 46)
        {
            game.Teleport(new Vector3(6f, 0f, 12f), 262f, -18f);
            Capture("play_farm_field");
        }
        // The canal, the buffalo and the palms, with the sun low behind them.
        if (ticks == 52)
        {
            game.Teleport(new Vector3(-27f, 0f, 6f), 288f, -5f);
            Capture("play_farm_canal");
        }
        // The house and its yard from the field side.
        if (ticks == 58)
        {
            game.Teleport(new Vector3(4f, 0f, -26f), 149f, 1f);
            Capture("play_farm_house");
        }
        // Cut some wheat and show the count: the same view before and after, so the change is visible.
        if (ticks == 64)
        {
            game.Teleport(new Vector3(6f, 0f, 12f), 262f, -18f);
            for (int i = 0; i < 6; i++) game.HarvestNearest();
            Capture("play_farm_harvest", true);
        }
        // High and wide, to see the whole layout the way a plan would.
        if (ticks == 72)
        {
            game.FreeCam(new Vector3(-40f, 22f, 44f), new Vector3(8f, 0f, -8f), 55f);
            Capture("play_farm_wide");
        }
        if (ticks == (MinimalRun.On ? 40 : 84)) Finish(0);
        if (ticks > 4000) Finish(1);
    }

    static void Capture(string name, bool withHud = false)
    {
        var cam = Camera.main;
        if (cam == null) { Debug.LogError("[FARM] no camera to capture with"); return; }

        const int width = 1280;
        const int height = 720;
        var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        rt.Create();
        var previous = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        cam.targetTexture = previous;
        File.WriteAllBytes("renders/" + name + ".png", tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        Object.DestroyImmediate(rt);
        Debug.Log("[FARM] wrote renders/" + name + ".png");

        if (!withHud) return;
        try
        {
            var screen = ScreenCapture.CaptureScreenshotAsTexture();
            if (screen != null)
            {
                File.WriteAllBytes("renders/" + name + "_screen.png", screen.EncodeToPNG());
                Object.DestroyImmediate(screen);
                Debug.Log("[FARM] wrote renders/" + name + "_screen.png with the HUD on it");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[FARM] screen capture unavailable: " + e.Message);
        }
    }

    static void Finish(int code)
    {
        done = true;
        EditorApplication.update -= Tick;
        var game = Object.FindObjectOfType<FarmGame>();
        Debug.Log("[FARM] summary: frames " + Time.frameCount
                  + ", fps " + (1f / Mathf.Max(0.0001f, Time.smoothDeltaTime)).ToString("F0")
                  + ", wheat " + (game != null ? game.wheatCount : -1)
                  + ", renderers " + Object.FindObjectsOfType<Renderer>().Length);
        EditorApplication.Exit(code);
    }
}
