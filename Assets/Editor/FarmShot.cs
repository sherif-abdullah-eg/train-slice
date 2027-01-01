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

        // The first capture of a run comes back wrong, every time. In the build before this one the
        // palms, the verge and the buffalo were pure white in the first frame and correct in the
        // frames taken seconds later from the same camera. Whatever settles - the sky's own
        // reflection, the first shadow cascade, the shader variants - settles after the first render,
        // so the first capture is thrown away and the real one is taken after it.
        if (ticks == 30)
        {
            game.Teleport(new Vector3(-19f, 0f, 28f), 203f, -4f);
            Capture("play_farm_warmup");
        }

        // The road, looking north up it: canal and palms on the left, wheat on the right, the house at
        // the end. This is the frame that answers whether it reads as a delta village at dawn.
        if (ticks == 40)
        {
            // One frame that answers "is this rural Egypt": the buffalo ahead on the canal bank, the
            // wheat on the right, the palms and the water on the left, and the village on the horizon.
            game.Teleport(new Vector3(-19f, 0f, 28f), 203f, -4f);
            Capture("play_farm_road");

            var sun = Object.FindObjectOfType<Light>();
            var cam = Camera.main;
            Debug.Log("[FARM] probe: sun shadows " + (sun != null ? sun.shadows.ToString() : "no light")
                      + ", intensity " + (sun != null ? sun.intensity.ToString("F2") : "-")
                      + ", shadowDistance " + QualitySettings.shadowDistance
                      + ", cascades " + QualitySettings.shadowCascades
                      + ", quality shadows " + QualitySettings.shadows
                      + ", ambient " + RenderSettings.ambientIntensity.ToString("F2")
                      + ", fog " + RenderSettings.fogDensity.ToString("F4")
                      + ", camera at " + (cam != null ? cam.transform.position.ToString("F1") : "-"));
            if (sun != null)
            {
                var keep = sun.shadows;
                sun.shadows = LightShadows.None;
                Capture("play_farm_road_noshadow");
                sun.shadows = keep;
                Capture("play_farm_road_again");

                // Bisect: if the black near ground is a shadow, one of these stops it. The wheat is
                // first because it is the largest set of casters anywhere near this camera.
                var tiles = Object.FindObjectsOfType<WheatTile>();
                foreach (var tile in tiles)
                    foreach (var r in tile.GetComponentsInChildren<Renderer>())
                        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                Capture("play_farm_road_nowheatcast");
                foreach (var tile in tiles)
                    foreach (var r in tile.GetComponentsInChildren<Renderer>())
                        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }
        }
        // At the field edge, looking down at the wheat: the detail that has to hold at arm's length.
        if (ticks == 46)
        {
            game.Teleport(new Vector3(6f, 0f, 12f), 262f, -26f);
            Capture("play_farm_field");
        }
        // The field at eye height, looking across it rather than down at it: this is the frame that
        // says whether the crop reads as wheat standing in a field or as a golden surface.
        if (ticks == 50)
        {
            game.Teleport(new Vector3(6f, 0f, 12f), 262f, -6f);
            Capture("play_farm_field_eye");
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
        // Straight up at the dawn, with the palm crowns in it: whether the sky is a photograph or a
        // white sheet is decided here, and it is the one frame that shows clipping on its own.
        if (ticks == 70)
        {
            game.FreeCam(new Vector3(6f, 1.7f, 12f), new Vector3(14f, 22f, 30f), 60f);
            Capture("play_farm_sky");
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
        // The count has to be in the picture, not only in the log. ScreenCapture returns nothing in
        // batch mode, so the digits are stamped into the captured texture here, in the same 3x5 font
        // shape the phone draws with IMGUI.
        if (withHud)
        {
            var game = Object.FindObjectOfType<FarmGame>();
            if (game != null) Stamp(tex, game.wheatCount + "/" + game.wheatSheaves);
        }
        tex.Apply();
        File.WriteAllBytes("renders/" + name + ".png", tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        Object.DestroyImmediate(rt);
        Debug.Log("[FARM] wrote renders/" + name + ".png");
        // The exposure travels with the frame: a frame that is too bright or too dark then answers
        // itself from the log instead of costing another build to diagnose.
        var sunLight = Object.FindObjectOfType<Light>();
        var volume = Object.FindObjectOfType<UnityEngine.Rendering.Volume>();
        Debug.Log("[FARM] " + name
                  + ": sun " + (sunLight != null ? sunLight.intensity.ToString("F2") : "-")
                  + ", ambient " + RenderSettings.ambientIntensity.ToString("F2")
                  + ", post " + (volume != null && volume.profile != null ? volume.profile.name : "none")
                  + ", camera " + cam.transform.position.ToString("F1"));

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

    // 3x5 digits, drawn into the captured frame.
    static readonly string[] Glyphs =
    {
        "111101101101111", "010110010010111", "111001111100111", "111001111001111",
        "101101111001001", "111100111001111", "111100111101111", "111001001001001",
        "111101111101111", "111101111001111",
    };

    static void Stamp(Texture2D tex, string text)
    {
        const int scale = 7;
        int width = text.Length * 4 * scale;
        int x0 = 44, y0 = tex.height - 44 - 5 * scale;
        for (int y = y0 - scale; y < y0 + 6 * scale; y++)
            for (int x = x0 - scale; x < x0 + width + scale; x++)
                if (x >= 0 && y >= 0 && x < tex.width && y < tex.height)
                    tex.SetPixel(x, y, new Color(0f, 0f, 0f, 0.55f));

        int cx = x0;
        foreach (char c in text)
        {
            if (c == '/')
            {
                foreach (var p in new[] { new Vector2Int(1, 4), new Vector2Int(1, 3), new Vector2Int(1, 2), new Vector2Int(0, 1), new Vector2Int(0, 0) })
                    Block(tex, cx + p.x * scale, y0 + (4 - p.y) * scale, scale);
                cx += 4 * scale;
                continue;
            }
            if (c < '0' || c > '9') { cx += 4 * scale; continue; }
            var g = Glyphs[c - '0'];
            for (int row = 0; row < 5; row++)
                for (int col = 0; col < 3; col++)
                    if (g[row * 3 + col] == '1')
                        Block(tex, cx + col * scale, y0 + (4 - row) * scale, scale);
            cx += 4 * scale;
        }
    }

    static void Block(Texture2D tex, int x, int y, int size)
    {
        for (int dy = 0; dy < size; dy++)
            for (int dx = 0; dx < size; dx++)
            {
                int px = x + dx, py = y + dy;
                if (px >= 0 && py >= 0 && px < tex.width && py < tex.height)
                    tex.SetPixel(px, py, new Color(1f, 0.97f, 0.90f));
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
