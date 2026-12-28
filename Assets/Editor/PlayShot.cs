using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// The frame has to come from the game, not from a renderer with its own camera.
//
// This opens the scene, enters play mode and lets the game's own components run: the track guard
// builds the game's track, the menu comes up, the camera rig places itself. Then it asks the
// screen for an image. Whatever this captures is what the phone shows, because it is the same
// code path, the same components and the same camera.
public static class PlayShot
{
    const string ScenePath = "Assets/Scenes/Alexandria.unity";
    static int ticks;
    static bool done;

    public static void Run()
    {
        if (!File.Exists(ScenePath))
        {
            Debug.LogError("[PLAY] no scene at " + ScenePath);
            EditorApplication.Exit(1);
            return;
        }
        Directory.CreateDirectory("renders");
        EditorSceneManager.OpenScene(ScenePath);

        // Entering play mode normally reloads the domain, which would clear the tick counter and
        // the update callback that is doing the capturing. Turning the reload off keeps this
        // script alive across the transition, which is the whole trick behind capturing frames.
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;

        EditorApplication.update += Tick;
        Debug.Log("[PLAY] entering play mode");
        EditorApplication.EnterPlaymode();
    }

    static void Tick()
    {
        if (done) return;
        if (!EditorApplication.isPlaying)
        {
            ticks++;
            if (ticks > 3000) { Debug.LogError("[PLAY] play mode never started"); Finish(1); }
            return;
        }
        ticks++;

        if (ticks == 40)
        {
            Debug.Log("[PLAY] menu up, capturing");
            Capture("play_menu");
        }
        if (ticks == 90)
        {
            var menu = Object.FindObjectOfType<MainMenu>();
            if (menu != null) { menu.Play(); Debug.Log("[PLAY] pressed PLAY"); }
            else Debug.LogError("[PLAY] no menu in the scene");
        }
        if (ticks == 180)
        {
            Capture("play_platform");
            Debug.Log("[PLAY] captured the platform view");
        }
        if (ticks == 190)
        {
            var cameras = Object.FindObjectOfType<TrainCameras>();
            if (cameras != null) { cameras.view = 3; Debug.Log("[PLAY] switched to the coach view"); }
        }
        if (ticks == 240)
        {
            Capture("play_coach");
            Debug.Log("[PLAY] captured the coach view");
        }
        // The orbit is tested in the view he was actually in when he reported it frozen: view 2,
        // the follow-behind preset, so a preset that keeps re-applying its own transform shows up
        // here instead of only on his phone.
        if (ticks == 255)
        {
            var cameras = Object.FindObjectOfType<TrainCameras>();
            if (cameras != null)
            {
                cameras.view = 2;
                Debug.Log("[CAM] before the drag: " + cameras.CameraState + " | " + cameras.DebugState);
            }
        }
        if (ticks == 272)
        {
            var cameras = Object.FindObjectOfType<TrainCameras>();
            if (cameras != null) Debug.Log("[CAM] after the drag: " + cameras.CameraState + " | " + cameras.DebugState);
        }
        if (ticks >= 260 && ticks <= 268)
        {
            var cameras = Object.FindObjectOfType<TrainCameras>();
            var hud = Object.FindObjectOfType<TrainHud>();
            if (cameras != null && hud != null)
            {
                // A finger on the middle of the screen, away from every control, dragged
                // sideways: this goes through the same FeedPointer the touch events use, so the
                // frame it produces proves the HUD path and not just the camera maths.
                var start = new Vector2(Screen.width * 0.42f, Screen.height * 0.45f);
                if (ticks == 260) hud.FeedPointer(TrainHud.PointerKind.Down, start, Vector2.zero);
                else
                {
                    int step = ticks - 260;
                    hud.FeedPointer(TrainHud.PointerKind.Drag, start + new Vector2(step * 30f, 0f), new Vector2(30f, 0f));
                }
                if (ticks == 268) hud.FeedPointer(TrainHud.PointerKind.Up, start + new Vector2(240f, 0f), Vector2.zero);
            }
        }
        if (ticks == 300)
        {
            Capture("play_orbit");
            Debug.Log("[PLAY] captured after the HUD-fed drag");
        }
        if (ticks == 360) Finish(0);
        if (ticks > 4000) Finish(1);
    }

    // ScreenCapture writes nothing in batch mode, so the frame is taken the way the still
    // renderer takes its own: the game camera renders into a texture and the file is written
    // here. The screen capture is tried as well, because that one would carry the HUD strip with
    // the frame times on it.
    static void Capture(string name)
    {
        var cam = Camera.main;
        if (cam == null) { Debug.LogError("[PLAY] no camera to capture with"); return; }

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
        Debug.Log("[PLAY] wrote renders/" + name + ".png from the game camera");

        try
        {
            var screen = ScreenCapture.CaptureScreenshotAsTexture();
            if (screen != null)
            {
                File.WriteAllBytes("renders/" + name + "_screen.png", screen.EncodeToPNG());
                Object.DestroyImmediate(screen);
                Debug.Log("[PLAY] wrote renders/" + name + "_screen.png with the HUD on it");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[PLAY] screen capture unavailable: " + e.Message);
        }
    }

    static void Finish(int code)
    {
        done = true;
        EditorApplication.update -= Tick;

        var built = GameObject.Find("Track (built by the game)");
        int renderers = built != null ? built.GetComponentsInChildren<Renderer>().Length : 0;
        var hud = Object.FindObjectOfType<TrainHud>();
        var drive = Object.FindObjectOfType<TrainDrive>();
        var cameras = Object.FindObjectOfType<TrainCameras>();
        Debug.Log("[PLAY] summary: game-built track renderers " + renderers
                  + ", frames " + Time.frameCount
                  + ", fps " + (1f / Mathf.Max(0.0001f, Time.smoothDeltaTime)).ToString("F0")
                  + ", hud " + (hud != null && hud.enabled)
                  + ", drive " + (drive != null && drive.enabled)
                  + ", camera " + (cameras != null ? cameras.ViewName : "none")
                  + ", track guard imported " + TrackGuard.Imported + " of which visible "
                  + TrackGuard.ImportedVisible + (TrackGuard.Rebuilt ? ", own track built" : ""));

        if (EditorApplication.isPlaying) EditorApplication.ExitPlaymode();
        EditorApplication.Exit(code);
    }
}
