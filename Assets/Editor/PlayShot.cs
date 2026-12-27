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
            ScreenCapture.CaptureScreenshot("renders/play_menu.png");
        }
        if (ticks == 90)
        {
            var menu = Object.FindObjectOfType<MainMenu>();
            if (menu != null) { menu.Play(); Debug.Log("[PLAY] pressed PLAY"); }
            else Debug.LogError("[PLAY] no menu in the scene");
        }
        if (ticks == 180)
        {
            ScreenCapture.CaptureScreenshot("renders/play_platform.png");
            Debug.Log("[PLAY] captured the platform view");
        }
        if (ticks == 190)
        {
            var cameras = Object.FindObjectOfType<TrainCameras>();
            if (cameras != null) { cameras.view = 3; Debug.Log("[PLAY] switched to the coach view"); }
        }
        if (ticks == 240)
        {
            ScreenCapture.CaptureScreenshot("renders/play_coach.png");
            Debug.Log("[PLAY] captured the coach view");
        }
        if (ticks == 300) Finish(0);
        if (ticks > 4000) Finish(1);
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
