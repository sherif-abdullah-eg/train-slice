using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Frames of the farm, taken from the game's own camera in play mode.
//
// The state is on the frame, not only in the log: the money, the store and the countdown on every
// planted plot are stamped into the captured texture, because Unity's IMGUI HUD does not draw in
// batch mode and because a single frame has to tell him the loop is working without a word.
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

        // The first capture of a run comes back wrong, every time: in an earlier build the palms and
        // the crop were pure white in the first frame and correct in the frames taken seconds later
        // from the same camera. Whatever settles, settles after the first render, so the first capture
        // is thrown away and the real ones come after it.
        if (ticks == 30)
        {
            game.CaptureReset();
            game.CaptureView(new Vector3(14f, 0f, -26f), 38f, 198f, 34f);
            Capture("play_farm_warmup", game);
        }

        // The farm as he opens it: six plots planted, two of them ready, the rest empty and waiting.
        // The countdown over each planted plot and the money in the corner are the whole argument that
        // the game works.
        if (ticks == 40)
        {
            game.CaptureReset();
            game.CapturePlant(0, 44);
            game.CapturePlant(1, 71);
            game.CapturePlant(4, 30);
            game.CapturePlant(5, 96);
            game.CapturePlant(8, 108);
            game.CapturePlant(9, 101);
            game.CaptureView(new Vector3(14f, 0f, -26f), 38f, 198f, 34f);
            Capture("play_farm_home", game);
        }

        // Close on the plots: one still counting down, one with its ready tag up.
        if (ticks == 48)
        {
            game.CaptureView(new Vector3(14f, 0f, -30f), 44f, 194f, 17f);
            Capture("play_farm_plots", game);
        }

        // Harvest the ready ones: the store fills.
        if (ticks == 56)
        {
            game.CaptureView(new Vector3(14f, 0f, -26f), 38f, 198f, 34f);
            game.CaptureHarvestReady();
            Capture("play_farm_harvest", game);
        }

        // Sell: the money goes up and the store empties. That is one turn of the loop, in one frame.
        if (ticks == 64)
        {
            game.Sell();
            Capture("play_farm_sold", game);
        }

        // High and wide: the whole farm with the field, the house, the palms and the village behind it.
        if (ticks == 72)
        {
            game.CaptureView(new Vector3(14f, 0f, -34f), 36f, 198f, 62f);
            Capture("play_farm_wide", game);
        }

        if (ticks == (MinimalRun.On ? 40 : 80)) Finish(0);
        if (ticks > 4000) Finish(1);
    }

    static void Capture(string name, FarmGame game)
    {
        var cam = game != null && game.cam != null ? game.cam : Camera.main;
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

        // The labels are placed from WorldToScreenPoint, which answers in the camera's CURRENT target
        // size. That has to be the frame being captured, not the screen, or every label lands in the
        // wrong place: the first build squeezed all of them into the left edge for exactly this.
        StampHud(tex, cam, game);

        RenderTexture.active = null;
        cam.targetTexture = previous;

        tex.Apply();
        File.WriteAllBytes("renders/" + name + ".png", tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        Object.DestroyImmediate(rt);

        var sunLight = Object.FindObjectOfType<Light>();
        Debug.Log("[FARM] wrote renders/" + name + ".png"
                  + " | sun " + (sunLight != null ? sunLight.intensity.ToString("F2") : "-")
                  + ", ambient " + RenderSettings.ambientIntensity.ToString("F2")
                  + ", money " + (game != null ? game.money : -1)
                  + ", store " + (game != null ? game.wheat : -1) + "/" + (game != null ? game.capacity : -1)
                  + ", plots " + (game != null && game.plots != null ? game.plots.Length : 0)
                  + ", camera " + cam.transform.position.ToString("F1"));
    }

    // ---- the state, drawn into the frame -------------------------------------------------------

    static void StampHud(Texture2D tex, Camera cam, FarmGame game)
    {
        if (game == null) return;
        const int big = 7, small = 5;

        // money, top left
        StampAt(tex, 44, tex.height - 44 - 5 * big, game.money.ToString(), big);
        // the store, top right
        string store = game.wheat + "/" + game.capacity;
        StampAt(tex, tex.width - 44 - store.Length * 4 * big, tex.height - 44 - 5 * big, store, big);

        // the countdown on every planted plot, where the plot is in the frame
        if (game.plots == null) return;
        foreach (var plot in game.plots)
        {
            if (plot == null || plot.state == FarmPlot.Empty) continue;
            var world = plot.transform.position + Vector3.up * 1.9f;
            var sp = cam.WorldToScreenPoint(world);
            if (sp.z <= 0f) continue;
            string label = plot.state == FarmPlot.Ready ? "0" : plot.SecondsLeft(FarmGame.NowTicks()).ToString();
            StampAt(tex, Mathf.RoundToInt(sp.x) - label.Length * 2 * small,
                    Mathf.RoundToInt(sp.y) - 2 * small, label, small);
        }
    }

    // 3x5 digits, drawn into the captured frame.
    static readonly string[] Glyphs =
    {
        "111101101101111", "010110010010111", "111001111100111", "111001111001111",
        "101101111001001", "111100111001111", "111100111101111", "111001001001001",
        "111101111101111", "111101111001111",
    };

    static void StampAt(Texture2D tex, int x0, int y0, string text, int scale)
    {
        int width = text.Length * 4 * scale;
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
                  + ", money " + (game != null ? game.money : -1)
                  + ", store " + (game != null ? game.wheat : -1)
                  + ", renderers " + Object.FindObjectsOfType<Renderer>().Length);
        EditorApplication.Exit(code);
    }
}
