using System.Collections.Generic;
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

        // Every stage after the built-in frame capture has to put the project's URP pipeline back,
        // or the game's own materials all render magenta.
        if (UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline == null)
        {
            var urp = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.RenderPipelineAsset>(
                "Assets/Settings/URP-Pipeline.asset");
            if (urp != null)
            {
                UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline = urp;
                QualitySettings.renderPipeline = urp;
                Debug.Log("[PLAY] URP pipeline was missing; restored " + urp.name);
            }
            else Debug.LogWarning("[PLAY] URP pipeline missing and no asset to restore it from");
        }
        if (!File.Exists(ScenePath))
        {
            Debug.LogError("[PLAY] no scene at " + ScenePath);
            EditorApplication.Exit(1);
            return;
        }
        Directory.CreateDirectory("renders");

        // Which quality level the frames are rendered at. Every frame judged so far came out of the
        // game's default, LOW: no shadows, no fog, no glass, and the buffer upscaled from 0.6, which
        // is a different picture from the one the realism work is supposed to produce. PLAY_QUALITY
        // renders the same run at the level asked for, so a frame can be judged at the level the
        // phone will run and the two can be compared on the same view.
        {
            string q = System.Environment.GetEnvironmentVariable("PLAY_QUALITY");
            int level;
            if (int.TryParse(q, out level))
            {
                level = Mathf.Clamp(level, 0, 2);
                PlayerPrefs.SetInt("quality", level);
                PlayerPrefs.Save();
                Debug.Log("[PLAY] quality level forced to " + level);
            }
        }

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
        if (ticks == 258)
        {
            // The follow-behind view looks at the train from 330 m back, which puts the station in
            // the frame behind it: the one game frame that shows the five pieces and the ground
            // where the black apron used to be.
            Capture("play_behind");
            Debug.Log("[PLAY] captured the station behind the train");
        }
        // A frame aimed at the station from a known place, with the camera rig switched off so
        // nothing moves it: this is the frame that shows him the five pieces in the scene. The
        // station's own bounds are logged with it, so a frame that should contain the station and
        // does not is a fact in the log rather than a guess about framing.
        if (ticks == 310)
        {
            var cameras = Object.FindObjectOfType<TrainCameras>();
            if (cameras != null) cameras.enabled = false;
            var cam = Camera.main;
            if (cam != null)
            {
                cam.transform.position = new Vector3(90f, 35f, 235f);
                cam.transform.LookAt(new Vector3(0f, 8f, 80f));
                var station = GameObject.Find("Alexandria Masr station");
                string where = "MISSING";
                if (station != null)
                {
                    var b = new Bounds();
                    bool first = true;
                    foreach (var r in station.GetComponentsInChildren<Renderer>())
                    {
                        if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds);
                    }
                    where = "bounds " + b.min.ToString("F1") + " .. " + b.max.ToString("F1")
                            + ", " + station.GetComponentsInChildren<Renderer>().Length + " renderers";
                }
                Debug.Log("[PLAY] station frame: camera at 90,35,235 looking at 0,8,80; station " + where);
            }
        }
        if (ticks == 315)
        {
            Capture("play_station");
            Debug.Log("[PLAY] captured the station frame");
        }
        // Close-ups of the two outer platforms, from outside the shed at eye level, so a platform
        // that is untextured, empty or on the wrong side is a picture and not a discussion.
        if (ticks == 320)
        {
            var cam = Camera.main;
            if (cam != null)
            {
                // Eye level at the forecourt end, looking down the outer platform on the plus side,
                // so its deck, its edge and whatever stands on it are all in one frame.
                cam.transform.position = new Vector3(31f, 5f, 30f);
                cam.transform.LookAt(new Vector3(17f, 1.2f, 120f));
            }
        }
        if (ticks == 325)
        {
            Capture("play_outer_a");
            Debug.Log("[PLAY] captured the outer platform on the plus side");
        }
        if (ticks == 330)
        {
            var cam = Camera.main;
            if (cam != null)
            {
                cam.transform.position = new Vector3(-45f, 5f, 30f);
                cam.transform.LookAt(new Vector3(-31f, 1.2f, 120f));
            }
        }
        if (ticks == 335)
        {
            Capture("play_outer_b");
            Debug.Log("[PLAY] captured the outer platform on the minus side");
            var cameras = Object.FindObjectOfType<TrainCameras>();
            if (cameras != null) cameras.enabled = true;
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
        // The corridor itself, from above the station looking down the line toward Sidi Gaber.
        if (ticks == 340)
        {
            // The rig is a component on the camera and it rewrites the camera's transform every
            // LateUpdate, so a position set here survives only until the next frame. The station
            // frame switched it off for exactly this reason; without the same switch the corridor
            // and Sidi Gaber frames came out as byte-identical copies of the orbit frame.
            var rig = Object.FindObjectOfType<TrainCameras>();
            if (rig != null) rig.enabled = false;
            var cam = Camera.main;
            if (cam != null)
            {
                cam.transform.position = new Vector3(45f, 85f, 30f);
                cam.transform.LookAt(new Vector3(-60f, 5f, 1400f));
                Debug.Log("[PLAY] corridor view: camera at 45,85,30 looking down the line");
            }
        }
        if (ticks == 345) { Capture("play_corridor"); Debug.Log("[PLAY] captured the corridor"); }
        // Sidi Gaber at the far end, from 300 m out and 70 m up.
        if (ticks == 350)
        {
            var cam = Camera.main;
            if (cam != null)
            {
                cam.transform.position = new Vector3(-1127.8f, 80f, 3865.4f);
                cam.transform.LookAt(new Vector3(-1208.6f, 10f, 4154.3f));
                Debug.Log("[PLAY] Sidi Gaber view: camera at -1127.8,80,3865.4 looking at -1208.6,10,4154.3");
            }
        }
        if (ticks == 355) { Capture("play_sidigaber"); Debug.Log("[PLAY] captured Sidi Gaber"); }
        // Close to the station's near end and low down, so its seat on the ground and whatever
        // stands on its platforms are seen at an angle that can answer for them. The station root
        // is at -1352.6, 4711.8 on heading -12.2 degrees, its long axis runs 150 m back down the
        // line from there, so this camera stands 120 m short of that end at 25 m.
        if (ticks == 360)
        {
            var cam = Camera.main;
            if (cam != null)
            {
                cam.transform.position = new Vector3(-1135.9f, 25f, 3894.3f);
                cam.transform.LookAt(new Vector3(-1168.2f, 10f, 4009.8f));
                Debug.Log("[PLAY] Sidi Gaber near view: camera at -1135.9,25,3894.3 looking at the near end");
            }
        }
        if (ticks == 365) { Capture("play_sidi_near"); Debug.Log("[PLAY] captured Sidi Gaber's near end"); }
        // From high above the station looking down, which is the only view that shows whether the
        // four roads sit between the platforms or beside them.
        if (ticks == 370)
        {
            var cam = Camera.main;
            if (cam != null)
            {
                cam.transform.position = new Vector3(-1168.6f, 500f, 3994.3f);
                cam.transform.LookAt(new Vector3(-1208.6f, 0f, 4154.3f));
                Debug.Log("[PLAY] Sidi Gaber air view: camera at -1168.6,500,3994.3 looking down at the station");
            }
        }
        if (ticks == 375) { Capture("play_sidi_air"); Debug.Log("[PLAY] captured Sidi Gaber from above"); }
        // The corridor's bridges, underpasses and crossings, each framed from 70 m back down the
        // line at 8 m, which is the height of a cab looking at the thing it is about to pass under.
        if (ticks == 380)
        {
            var cam = Camera.main;
            if (cam != null)
            {
                cam.transform.position = new Vector3(41.0f, 26f, 889.6f);
                cam.transform.LookAt(new Vector3(4.4f, 2f, 1018.3f));
                Debug.Log("[PLAY] underpass side view at s=1015");
            }
        }
        if (ticks == 385) { Capture("play_underpass"); Debug.Log("[PLAY] captured the motorway underpass"); }
        if (ticks == 390)
        {
            var cam = Camera.main;
            if (cam != null)
            {
                cam.transform.position = new Vector3(92.2f, 26f, 1694.3f);
                cam.transform.LookAt(new Vector3(41.3f, 2f, 1818.1f));
                Debug.Log("[PLAY] road bridge side view at s=1815.9");
            }
        }
        if (ticks == 395) { Capture("play_bridge"); Debug.Log("[PLAY] captured the road bridge over the line"); }
        if (ticks == 400)
        {
            var cam = Camera.main;
            if (cam != null)
            {
                cam.transform.position = new Vector3(-358.1f, 26f, 2881.9f);
                cam.transform.LookAt(new Vector3(-465.5f, 2f, 2961.7f));
                Debug.Log("[PLAY] level crossing side view at s=3088");
            }
        }
        if (ticks == 405) { Capture("play_level"); Debug.Log("[PLAY] captured the level crossing"); }
        // Night, with the locomotive's headlight on and then off, from beside the nose looking down
        // the rails. These two are the proof of the headlight: the track ahead has to be lit in the
        // first and dark in the second, with nothing else changed between them.
        if (ticks == 408)
        {
            var night = Object.FindObjectOfType<NightMode>();
            var drive = Object.FindObjectOfType<TrainDrive>();
            if (night != null) { night.SetNight(true); night.SetHeadlight(true); }
            var cam = Camera.main;
            if (cam != null && drive != null && drive.consist != null)
            {
                // Up and to the side, looking down the line the train is about to run, so the two
                // beam shapes are on the ground in front of the camera instead of running away
                // from it: the wide short fan at the nose and the long narrow wedge beyond it.
                var p = drive.consist.position;
                // Behind and to the side of the locomotive, looking down the line it is about to
                // run: the locomotive sits in the near part of the frame and the two beam shapes
                // are on the ground between it and the far end of the lit track. The first attempt
                // put the camera ahead of the locomotive and the locomotive was out of frame.
                cam.transform.position = p + new Vector3(16f, 10f, -22f);
                cam.transform.LookAt(p + new Vector3(0f, 0.5f, 25f));
                Debug.Log("[PLAY] night view from above the line at " + p.ToString("F1"));
            }
            if (night != null)
                Debug.Log("[PLAY] night mode on, headlight on, sun " + (night.sun != null ? night.sun.intensity.ToString("F2") : "-"));
        }
        if (ticks == 412) { Capture("play_night_light_on"); Debug.Log("[PLAY] captured night with the headlight on"); }
        if (ticks == 413)
        {
            var cam = Camera.main;
            if (cam != null)
            {
                probePose = cam.transform.position;
                probeRotation = cam.transform.rotation;
                probeFov = cam.fieldOfView;
                Debug.Log("[PLAY] kept the night camera pose " + probePose.ToString("F1") + " for the blue line probes");
            }
        }
        if (ticks == 415)
        {
            var night = Object.FindObjectOfType<NightMode>();
            if (night != null) night.SetHeadlight(false);
        }
        if (ticks == 418) { Capture("play_night_light_off"); Debug.Log("[PLAY] captured night with the headlight off"); }
        // Probes for the two thin blue lines that run along the rails at night. They are the same in
        // the headlight-on and headlight-off frames, and they survived neutralising the sun, the fog,
        // the background and switching environment reflections off on all 611 materials, so they are
        // geometry or a texture on one layer. Each probe hides one layer and keeps the camera at 412.
        if (ticks == 420) { ToggleNamed("his track", false); Debug.Log("[PLAY] probe: his swept section off"); }
        if (ticks == 421) { Capture("play_probe_nohis"); ToggleNamed("his track", true); Debug.Log("[PLAY] probe captured without his section"); }
        if (ticks == 422) { ToggleNamed("plain track", false); Debug.Log("[PLAY] probe: our plain track off"); }
        if (ticks == 423) { Capture("play_probe_noplain"); ToggleNamed("plain track", true); Debug.Log("[PLAY] probe captured without our plain track"); }
        if (ticks == 424) { ToggleNamed("Lighting poles", false); Debug.Log("[PLAY] probe: poles off"); }
        if (ticks == 425) { Capture("play_probe_nopoles"); ToggleNamed("Lighting poles", true); Debug.Log("[PLAY] probe captured without the poles"); }
        // Hiding our plain track took the blue lines away completely (0 blue pixels against 444),
        // so they are on one of its five submeshes. Each of these tints one of them magenta in turn:
        // whichever frame turns the blue line magenta names the material.
        if (ticks == 432) { TintPlain(2, Color.magenta); Debug.Log("[PLAY] probe: rail steel magenta"); }
        if (ticks == 433) { Capture("play_probe_rails"); TintPlain(2, null); Debug.Log("[PLAY] probe captured with the rail steel magenta"); }
        if (ticks == 434) { TintPlain(0, Color.magenta); Debug.Log("[PLAY] probe: ballast magenta"); }
        if (ticks == 435) { Capture("play_probe_ballast"); TintPlain(0, null); Debug.Log("[PLAY] probe captured with the ballast magenta"); }
        if (ticks == 436) { TintPlain(3, Color.magenta); Debug.Log("[PLAY] probe: sleepers magenta"); }
        if (ticks == 437) { Capture("play_probe_sleepers"); TintPlain(3, null); Debug.Log("[PLAY] probe captured with the sleepers magenta"); }
        // The frame he will actually judge the lamps by: head on to the front face from platform
        // distance, the way his photograph of 2675 is framed, once with the lamps lit and once dark.
        // The camera for it is set at 420, so the lights are switched back on here and the two
        // captures land either side of the switch.
        if (ticks == 419)
        {
            var night = Object.FindObjectOfType<NightMode>();
            if (night != null) night.SetHeadlight(true);
            Debug.Log("[PLAY] headlight back on for the head on night pair");
        }
        if (ticks == 421) { Capture("play_night_head_on"); Debug.Log("[PLAY] captured the face head on, the model's two lamps lit"); }
        if (ticks == 422)
        {
            var night = Object.FindObjectOfType<NightMode>();
            if (night != null) night.SetHeadlight(false);
        }
        if (ticks == 423) { Capture("play_night_head_on_off"); Debug.Log("[PLAY] captured the face head on, lamps dark"); }
        // The same camera again with the upper pair switched on, so he chooses by looking: one
        // frame with only the lamps his mesh carries, one with the pair he says the real locomotive
        // has above the windscreen. Nothing else changes between the two.
        if (ticks == 424)
        {
            var night = Object.FindObjectOfType<NightMode>();
            if (night != null) { night.SetHeadlight(true); night.SetUpperLamps(true); }
            Debug.Log("[PLAY] upper pair on for the second head on frame");
        }
        if (ticks == 425) { Capture("play_night_head_on_upper"); Debug.Log("[PLAY] captured the face head on with the upper pair"); }
        if (ticks == 426)
        {
            var night = Object.FindObjectOfType<NightMode>();
            if (night != null) night.SetUpperLamps(false);
        }
        // The locomotive's own lamps, close up in daylight, so where they are on the model is a
        // picture rather than a guess: the headlight has to come out of them, not out of a point
        // somebody picked.
        if (ticks == 420)
        {
            var drive = Object.FindObjectOfType<TrainDrive>();
            var cam = Camera.main;
            if (cam != null && drive != null && drive.consist != null)
            {
                // Head on, from in front of the nose, so the headlamps are the subject rather than
                // the locomotive's flank. Night stays on here: the two head on night frames are
                // captured at 421 and 423, and this is the camera they are taken from.
                var p = drive.consist.position;
                float bestS = 0f;
                float bestD = float.MaxValue;
                for (float q = 0f; q <= AlexandriaPath.Length; q += 20f)
                {
                    var point = AlexandriaPath.At(q, 0f, 0f);
                    float dx = point.x - p.x;
                    float dz = point.z - p.z;
                    float d = dx * dx + dz * dz;
                    if (d < bestD) { bestD = d; bestS = q; }
                }
                var forward = Quaternion.Euler(0f, AlexandriaPath.Heading(bestS), 0f) * Vector3.forward;
                // Platform distance, high enough to see the whole nose and the ground in front of
                // it, which is the framing of his photograph.
                cam.transform.position = p + forward * 30f + Vector3.up * 3.4f;
                cam.transform.LookAt(p + forward * 2f + Vector3.up * 2.4f);
                Debug.Log("[PLAY] locomotive head on from " + p.ToString("F1"));
            }
        }
        // The white bed under the locomotive has cost three builds and three wrong guesses, so it
        // gets written down instead of argued about. This probe reports every renderer whose
        // world bounds intersect the road at the station, including inactive ones and every
        // material slot on each, with the shader, the base map, the colour and any property
        // block. It also takes one capture with the camera cleared to black, because a strip that
        // turns black there is not a white material at all: nothing is drawn at those pixels.
        if (ticks == 427)
        {
            // Night ends here, after the head on frames, so the nose frame at 428 is daylight again.
            var night = Object.FindObjectOfType<NightMode>();
            if (night != null) night.SetNight(false);
            var lines = new List<string>();
            var test = new Bounds(new Vector3(6.25f, 2f, 20f), new Vector3(60f, 60f, 400f));
            lines.Add("probe of the running road at the station, test bounds "
                      + test.min.ToString("F1") + " .. " + test.max.ToString("F1"));
            int n = 0;
            foreach (var r in Resources.FindObjectsOfTypeAll<Renderer>())
            {
                if (r == null || r.gameObject == null) continue;
                if (!r.gameObject.scene.IsValid()) continue;
                if (!r.bounds.Intersects(test)) continue;
                n++;
                string path = r.gameObject.name;
                var t = r.transform.parent;
                while (t != null) { path = t.name + "/" + path; t = t.parent; }
                var mf = r.GetComponent<MeshFilter>();
                int subs = mf != null && mf.sharedMesh != null ? mf.sharedMesh.subMeshCount : -1;
                var mats = r.sharedMaterials;
                lines.Add("--- " + path + " | bounds " + r.bounds.min.ToString("F1") + " .. " + r.bounds.max.ToString("F1")
                          + " | subMeshes " + subs + " | slots " + mats.Length
                          + " | enabled " + r.enabled + " active " + r.gameObject.activeInHierarchy
                          + " visible " + r.isVisible + " layer " + r.gameObject.layer);
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    var mpb = new MaterialPropertyBlock();
                    r.GetPropertyBlock(mpb);
                    if (m == null) { lines.Add("      slot " + i + " NULL"); continue; }
                    lines.Add("      slot " + i + " " + m.name
                              + " | shader " + (m.shader != null ? m.shader.name : "none")
                              + " | baseMap " + (m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") != null ? m.GetTexture("_BaseMap").name : "NULL")
                              + " | colour " + (m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor").ToString("F3") : "n/a")
                              + " | metallic " + (m.HasProperty("_Metallic") ? m.GetFloat("_Metallic").ToString("F2") : "n/a")
                              + " | smooth " + (m.HasProperty("_Smoothness") ? m.GetFloat("_Smoothness").ToString("F2") : "n/a")
                              + " | block " + (mpb.isEmpty ? "none" : "set"));
                }
            }
            lines.Add("end of probe, " + n + " renderers over the road");
            File.WriteAllText("renders/probe.txt", string.Join("\n", lines.ToArray()));
            // The CI only copies play_*.png out of renders/, so the file never reaches the branch.
            // Every line goes to the log as well, and the log is published.
            foreach (var line in lines) Debug.Log("[PROBE] " + line);

            var probeCam = Camera.main;
            if (probeCam != null)
            {
                var flags = probeCam.clearFlags;
                var bg = probeCam.backgroundColor;
                probeCam.clearFlags = CameraClearFlags.SolidColor;
                probeCam.backgroundColor = Color.black;
                Capture("play_probe_black");
                probeCam.clearFlags = flags;
                probeCam.backgroundColor = bg;
                lines.Add("black-clear capture written as play_probe_black.png");
                File.WriteAllText("renders/probe.txt", string.Join("\n", lines.ToArray()));
            }
            Debug.Log("[PROBE] wrote renders/probe.txt with " + n + " renderers");
        }
        if (ticks == 428) { Capture("play_loco_nose"); Debug.Log("[PLAY] captured the locomotive's nose"); }
        // The lineside he filmed: the track, the wide green field, the barrel roofed workshop and the
        // stadium masts behind it, from above the line looking across.
        // The lineside frame carries a dashed white run standing in the sky over the left-hand
        // mast. This lists everything within 400 m of that camera that starts above head height,
        // so the owner of that run is named instead of guessed.
        // He reports blocks standing in the middle of the track. This walks the running line in
        // 25 m steps and names every renderer whose bounds cover the centreline between rail
        // level and three metres up, so the object on the track is named instead of guessed.
        if (ticks == 430)
        {
            var all = Resources.FindObjectsOfTypeAll<Renderer>();
            var named = new List<string>();
            for (float s = 0f; s < AlexandriaPath.Length; s += 25f)
            {
                var p = AlexandriaPath.At(s, 0f, 0f);
                float rad = AlexandriaPath.Heading(s) * Mathf.Deg2Rad;
                var across = new Vector3(Mathf.Cos(rad), 0f, -Mathf.Sin(rad));
                // The clearance envelope: nothing static within three metres of the running line
                // either side, not only on the centreline, because a corner reaching the rail is
                // as wrong as a building across it.
                var probes = new[] { p - across * 3f, p, p + across * 3f };
                foreach (var r in all)
                {
                    bool inEnvelope = false;
                    foreach (var pt in probes)
                    {
                        var b0 = r.bounds;
                        if (pt.x < b0.min.x || pt.x > b0.max.x) continue;
                        if (pt.z < b0.min.z || pt.z > b0.max.z) continue;
                        if (b0.max.y < 0.1f || b0.min.y > 3f) continue;
                        inEnvelope = true;
                        break;
                    }
                    if (!inEnvelope) continue;
                    if (r == null || r.gameObject == null) continue;
                    if (!r.gameObject.scene.IsValid()) continue;
                    if (r.gameObject.name == "plain track mesh") continue;
                    var b = r.bounds;
                    string entry = r.gameObject.name + " | y " + b.min.y.ToString("F1") + ".." + b.max.y.ToString("F1")
                                   + " | x " + b.min.x.ToString("F0") + ".." + b.max.x.ToString("F0")
                                   + " | z " + b.min.z.ToString("F0") + ".." + b.max.z.ToString("F0")
                                   + " | material " + (r.sharedMaterials.Length > 0 && r.sharedMaterials[0] != null ? r.sharedMaterials[0].name : "none")
                                   + " | first seen at " + s.ToString("F0") + " m";
                    if (!named.Contains(entry)) named.Add(entry);
                }
            }
            foreach (var line in named) Debug.Log("[ONTRACK] " + line);
            Debug.Log("[ONTRACK] " + named.Count + " renderers stand over the running line");
        }
        if (ticks == 431)
        {
            var near = new Bounds(new Vector3(40f, 20f, 636f), new Vector3(500f, 120f, 500f));
            int m = 0;
            foreach (var r in Resources.FindObjectsOfTypeAll<Renderer>())
            {
                if (r == null || r.gameObject == null) continue;
                if (!r.gameObject.scene.IsValid()) continue;
                if (!r.bounds.Intersects(near)) continue;
                if (r.bounds.min.y < 5f) continue;
                m++;
                var mm = r.sharedMaterials.Length > 0 ? r.sharedMaterials[0] : null;
                Debug.Log("[PROBE2] " + r.gameObject.name + " | y " + r.bounds.min.y.ToString("F1") + ".." + r.bounds.max.y.ToString("F1")
                          + " | x " + r.bounds.min.x.ToString("F0") + ".." + r.bounds.max.x.ToString("F0")
                          + " | z " + r.bounds.min.z.ToString("F0") + ".." + r.bounds.max.z.ToString("F0")
                          + " | material " + (mm != null ? mm.name : "none"));
            }
            Debug.Log("[PROBE2] " + m + " renderers above 5 m within 400 m of the lineside camera");
        }
        if (ticks == 432)
        {
            var cam = Camera.main;
            if (cam != null)
            {
                cam.transform.position = new Vector3(40f, 42f, 636f);
                cam.transform.LookAt(new Vector3(-110f, 8f, 700f));
                Debug.Log("[PLAY] lineside view at 692 m, looking across at the shed and the masts");
            }
        }
        if (ticks == 436) { Capture("play_lineside"); Debug.Log("[PLAY] captured the lineside, the shed and the stadium masts"); }
        // What the line is actually made of, read back from the live renderer instead of assumed:
        // the shader, whether his photograph reached the material, and whether the mesh is on screen
        // at all. A band of colour where track should be is either a missing texture or a mesh facing
        // the ground, and this says which.
        if (ticks == 438)
        {
            var trackGo = GameObject.Find("his track");
            if (trackGo == null) Debug.Log("[TRACKPROBE] no object named 'his track' in the scene");
            else
            {
                var mr = trackGo.GetComponent<MeshRenderer>();
                var mat = mr != null ? mr.sharedMaterial : null;
                var tex = mat != null && mat.HasProperty("_BaseMap") ? mat.GetTexture("_BaseMap") : null;
                var mesh = trackGo.GetComponent<MeshFilter>() != null
                    ? trackGo.GetComponent<MeshFilter>().sharedMesh : null;
                var urpLit = Shader.Find("Universal Render Pipeline/Lit");
                var std = Shader.Find("Standard");
                Debug.Log("[TRACKPROBE] Shader.Find URP/Lit " + (urpLit == null ? "NULL" : urpLit.name)
                          + ", Standard " + (std == null ? "NULL" : std.name));
                Debug.Log("[TRACKPROBE] shader " + (mat != null ? mat.shader.name : "none")
                          + ", texture " + (tex == null ? "NULL" : tex.name + " " + tex.width + "x" + tex.height)
                          + ", vertices " + (mesh != null ? mesh.vertexCount : 0)
                          + ", visible " + (mr != null && mr.isVisible));
            }
        }
        // Close on the rail itself, where the picture in his section photograph is one sleeper pitch
        // wide. Nothing else in the set can prove his texture is what the line is made of. This aims
        // on 437 and fires on 439, between the lineside frame and the workshop camera on 440.
        if (ticks == 437)
        {
            var cam = Camera.main;
            if (cam != null)
            {
                var p = AlexandriaPath.At(1500f, 0f, 0f);
                float h = AlexandriaPath.Heading(1500f) * Mathf.Deg2Rad;
                var across = new Vector3(Mathf.Cos(h), 0f, -Mathf.Sin(h));
                var along = new Vector3(Mathf.Sin(h), 0f, Mathf.Cos(h));
                // Standing in the palms at 7 m put the camera inside a leaf. From the verge, well
                // above the billboards, the line itself is what fills the frame.
                cam.transform.position = p + across * 20f + Vector3.up * 9.0f - along * 20f;
                cam.transform.LookAt(p + across * 0.5f + Vector3.up * 0.4f + along * 25f);
                Debug.Log("[PLAY] close on his track section at s=1500");
            }
        }
        if (ticks == 439) { Capture("play_track_close"); Debug.Log("[PLAY] captured his track section close up"); }
        // The blue diesel workshop he named by hand, with its own siding and the fence between it and
        // the main line, from across the track so the siding and the shed are both in the picture.
        if (ticks == 440)
        {
            var cam = Camera.main;
            if (cam != null)
            {
                // From 30 m up the siding was a hairline on grey and the shed hid it. This stands
                // beside the running line and looks down the siding itself at the shed, so the
                // road he asked for, the fence and the blue shed are all in one picture.
                // The shed stands at its mapped spot, 46 m off the line at 2,075 m, so the camera
                // aims at that point instead of at a guessed offset, and it stands over the
                // running line 100 m back so the siding leads out of the picture to the shed.
                // The shed is placed by hand at its own world position, and LineExtension's
                // chainage is not that frame: asking it for 1,975 m put the camera 1,045 m away
                // in empty field. So the camera stands in the same frame as the shed, 110 m back
                // and low, where the siding and the fence run across the foreground.
                var shed = new Vector3(53.3f, 6f, 2075.4f);
                cam.transform.position = new Vector3(-40f, 10f, 1990f);
                cam.transform.LookAt(shed);
                Debug.Log("[PLAY] workshop view from " + cam.transform.position.ToString("F1")
                          + " at the blue shed at " + shed.ToString("F1") + ", " + Vector3.Distance(cam.transform.position, shed).ToString("F0") + " m apart");
            }
        }
        if (ticks == 444) { Capture("play_workshop"); Debug.Log("[PLAY] captured the blue workshop, its siding and its fence"); }
        // The whole line has to be drawn in the player, not only near the station. These three
        // frames stand on the alignment at 1,000 m, 2,500 m and 4,400 m and look along it, so a
        // mesh that stops drawing part way is visible as rails that end in open ground.
        if (ticks == 446 || ticks == 449 || ticks == 452)
        {
            var cam = Camera.main;
            float s = ticks == 446 ? 1000f : (ticks == 449 ? 2500f : 4400f);
            if (cam != null)
            {
                var p0 = AlexandriaPath.At(s, 0f, 0f);
                var p1 = AlexandriaPath.At(Mathf.Min(s + 220f, AlexandriaPath.Length - 1f), 0f, 0f);
                cam.transform.position = new Vector3(p0.x, 9f, p0.z);
                cam.transform.LookAt(new Vector3(p1.x, 3f, p1.z));
                Debug.Log("[PLAY] corridor check at " + s.ToString("F0") + " m, looking ahead 220 m");
            }
        }
        if (ticks == 447) { Capture("play_check_1000"); Debug.Log("[PLAY] captured the corridor at 1,000 m"); }
        if (ticks == 450) { Capture("play_check_2500"); Debug.Log("[PLAY] captured the corridor at 2,500 m"); }
        if (ticks == 453) { Capture("play_check_4400"); Debug.Log("[PLAY] captured the corridor at 4,400 m"); }
        // His Mohassan car, standing beside the station: the proof that his own stock is in the
        // game with his own pictures on it.
        if (ticks == 456)
        {
            var cam = Camera.main;
            // Framed from the car's own measured bounds, so the frame follows the car wherever it
            // stands instead of pointing at a coordinate that was right in one build.
            var car = GameObject.Find("Mohassan car");
            if (cam != null && car != null)
            {
                var b = new Bounds(car.transform.position, Vector3.one);
                foreach (var r in car.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
                cam.transform.position = new Vector3(b.center.x + 19f, b.center.y + 5f, b.center.z - 17f);
                cam.transform.LookAt(new Vector3(b.center.x, b.center.y, b.center.z));
                Debug.Log("[PLAY] his car view, bounds " + b.min.ToString("F1") + " .. " + b.max.ToString("F1"));
            }
        }
        if (ticks == 457) { Capture("play_his_coach"); Debug.Log("[PLAY] captured his own car"); }
        // Al-Hadra, the station and the workshops from the reference video: the approach along the
        // line toward the blue shed, the way the video is framed, then a wide view of the whole place
        // from above the bank, and the platforms themselves.
        if (ticks == 458)
        {
            var cam = Camera.main;
            if (cam != null)
            {
                // Looking the way the train runs, so the bank is on the left and the shed ahead on
                // the right, which is the video's framing. The first attempt looked back down the
                // line and had the whole station behind the camera.
                var at = HadraPoint(1955f, 0f, 0f);
                var look = HadraPoint(2140f, 12f, 5f);
                cam.transform.position = at + Vector3.up * 7f;
                cam.transform.LookAt(look);
                Debug.Log("[PLAY] Hadra approach from " + cam.transform.position.ToString("F1"));
            }
        }
        if (ticks == 460) { Capture("play_hadra_approach"); Debug.Log("[PLAY] captured the Hadra approach"); }
        if (ticks == 461)
        {
            var cam = Camera.main;
            if (cam != null)
            {
                var at = HadraPoint(2320f, -58f, 0f);
                var look = HadraPoint(2100f, 35f, 7f);
                cam.transform.position = at + Vector3.up * 42f;
                cam.transform.LookAt(look);
                Debug.Log("[PLAY] Hadra wide from " + cam.transform.position.ToString("F1"));
            }
        }
        if (ticks == 463) { Capture("play_hadra_wide"); Debug.Log("[PLAY] captured the Hadra wide view"); }
        if (ticks == 464)
        {
            var cam = Camera.main;
            if (cam != null)
            {
                // Along the platform, not across at the bank: the first one filled the frame with
                // the cut face.
                var at = HadraPoint(2395f, 5.6f, 0f);
                var look = HadraPoint(2505f, 4.6f, 1.2f);
                cam.transform.position = at + Vector3.up * 2.6f;
                cam.transform.LookAt(look);
                Debug.Log("[PLAY] Hadra platforms from " + cam.transform.position.ToString("F1"));
            }
        }
        if (ticks == 466) { Capture("play_hadra_platform"); Debug.Log("[PLAY] captured the Hadra platforms"); }
        // The signal head on its own, built to his photograph of the Egyptian signal: framed from the
        // line side and a little below it the way he photographed it, then straight on so the three
        // lenses and their hoods can be counted.
        if (ticks == 467)
        {
            var cam = Camera.main;
            var sig = Object.FindObjectOfType<Signals>();
            if (cam != null && sig != null)
            {
                var c = sig.HeadCentre(1527f);
                if (c == Vector3.zero) Debug.LogWarning("[PLAY] no signal head at 1527 m to frame");
                else
                {
                    var eye = HadraPoint(1527f - 7.5f, -6.6f, 0f);
                    cam.transform.position = new Vector3(eye.x, c.y - 1.30f, eye.z);
                    cam.transform.LookAt(c);
                    // Name what is lying on the ground either side of the line here. Two flat grey
                    // slabs showed up in the head frames and they have to be named rather than
                    // guessed at: a ray through the pixels they occupy, against every renderer's
                    // bounds, prints the object and its material.
                    ProbeGround(cam);
                    Debug.Log("[PLAY] signal head from " + cam.transform.position.ToString("F1")
                              + " looking at " + c.ToString("F1"));
                }
            }
        }
        if (ticks == 468) { Capture("play_signal_head"); Debug.Log("[PLAY] captured the signal head"); }
        // The same camera with the sun's shadows off. The two grey slabs on the ground either side of
        // the line are either something standing there or the shadow of something standing there, and
        // a frame without shadows settles which in one look instead of another guess.
        if (ticks == 468)
        {
            Light sun = null;
            foreach (var l in Object.FindObjectsOfType<Light>())
                if (l.type == LightType.Directional) { sun = l; break; }
            if (sun != null)
            {
                var was = sun.shadows;
                sun.shadows = LightShadows.None;
                Capture("play_signal_head_noshadow");
                sun.shadows = was;
                Debug.Log("[PLAY] captured the same view with shadows off");
            }
        }
        if (ticks == 469)
        {
            var cam = Camera.main;
            var sig = Object.FindObjectOfType<Signals>();
            if (cam != null && sig != null)
            {
                var c = sig.HeadCentre(1527f);
                if (c != Vector3.zero)
                {
                    var eye = HadraPoint(1527f - 5.5f, -4.6f, 0f);
                    cam.transform.position = new Vector3(eye.x, c.y + 0.15f, eye.z);
                    cam.transform.LookAt(c);
                    Debug.Log("[PLAY] signal head face on from " + cam.transform.position.ToString("F1"));
                }
            }
        }
        if (ticks == 470) { Capture("play_signal_head_face"); Debug.Log("[PLAY] captured the signal head face on"); }
        // The station and the yard behind it, which he asked to complete at 04:52. Both frames are
        // taken from inside the station's own frame of reference, not the corridor's.
        if (ticks == 471)
        {
            var cam = Camera.main;
            if (cam != null)
            {
                // Down the five roads from the station end, high enough to see the rails and the
                // buffer stops in the same frame: the earlier shot was level with the road and
                // caught only the stops.
                cam.transform.position = new Vector3(0f, 26f, -34f);
                cam.transform.LookAt(new Vector3(0f, 1f, -250f));
                Debug.Log("[PLAY] yard down the five roads from behind the station");
            }
        }
        if (ticks == 472) { Capture("play_station_yard"); Debug.Log("[PLAY] captured the yard behind the station"); }
        if (ticks == 473)
        {
            var cam = Camera.main;
            if (cam != null)
            {
                cam.transform.position = new Vector3(0f, 7f, 210f);
                cam.transform.LookAt(new Vector3(0f, 3f, -60f));
                Debug.Log("[PLAY] station down the platforms toward the throat");
            }
        }
        if (ticks == 474)
        {
            // Why the station's face reads black. Everything that decides it is said out loud once:
            // the ambient, the sun, and the material of every renderer standing at the station.
            Debug.Log("[LIGHT] ambient mode " + RenderSettings.ambientMode + " colour "
                      + RenderSettings.ambientLight.ToString("F2") + " intensity "
                      + RenderSettings.ambientIntensity.ToString("F2") + " skybox "
                      + (RenderSettings.skybox != null ? RenderSettings.skybox.name : "none")
                      + " fog " + RenderSettings.fog);
            foreach (var light in Object.FindObjectsOfType<Light>())
                if (light.type == LightType.Directional)
                    Debug.Log("[LIGHT] sun " + light.name + " intensity " + light.intensity.ToString("F2")
                              + " colour " + light.color.ToString("F2") + " rotation "
                              + light.transform.eulerAngles.ToString("F0") + " shadows " + light.shadows);
            int said = 0;
            // The station's own parts first: the last run filled the list with the coaches and the
            // platform fittings and never reached the face whose colour is the question.
            var station = GameObject.Find("Alexandria Masr station");
            var stationParts = station != null
                ? station.GetComponentsInChildren<Renderer>(true)
                : new Renderer[0];
            Debug.Log("[LIGHT] the station has " + stationParts.Length + " renderers");
            foreach (var r in stationParts)
            {
                var mat = r.sharedMaterial;
                string colour = mat != null && mat.HasProperty("_BaseColor")
                    ? mat.GetColor("_BaseColor").ToString("F2") : "n/a";
                Debug.Log("[LIGHT] station part: " + r.name + " material "
                          + (mat != null ? mat.name : "none") + " shader "
                          + (mat != null && mat.shader != null ? mat.shader.name : "none")
                          + " colour " + colour + " at " + r.bounds.center.ToString("F0")
                          + " size " + r.bounds.size.ToString("F0"));
                if (++said > 40) break;
            }
            said = 0;
            foreach (var r in Object.FindObjectsOfType<Renderer>())
            {
                var p = r.bounds.center;
                if (p.z < 0f || p.z > 220f || Mathf.Abs(p.x) > 40f) continue;
                var mat = r.sharedMaterial;
                string colour = mat != null && mat.HasProperty("_BaseColor")
                    ? mat.GetColor("_BaseColor").ToString("F2") : "n/a";
                Debug.Log("[LIGHT] at the station: " + r.name + " material "
                          + (mat != null ? mat.name : "none") + " shader "
                          + (mat != null && mat.shader != null ? mat.shader.name : "none")
                          + " colour " + colour + " at " + p.ToString("F0"));
                if (++said > 24) break;
            }
            Capture("play_station");
            Debug.Log("[PLAY] captured the station");
        }
        // The same frame a moment later. The station's glazing lost twenty per cent of its
        // brightness and its blue cast between two builds while the sky and the stone wall beside
        // it did not move, and a specular sheen that sensitive is the sun's angle. If these two
        // frames differ in the same build, that is what it is; if they are identical, it is not.
        if (ticks == 481)
        {
            var cam = Camera.main;
            if (cam != null)
            {
                cam.transform.position = new Vector3(0f, 7f, 210f);
                cam.transform.LookAt(new Vector3(0f, 3f, -60f));
            }
        }
        if (ticks == 482) { Capture("play_station_later"); Debug.Log("[PLAY] captured the station a moment later"); }
        // The first nine hundred metres of the line to Kafr El-Dauwar: the end of what was built
        // last night is at 6,435 m and the corridor now runs to 7,350, so this is the join and the
        // plain line beyond it, from the cab's height on the track.
        if (ticks == 483)
        {
            var cam = Camera.main;
            if (cam != null)
            {
                // On the bank itself, past the top of the climb, so the frame shows the line
                // running high over the fields rather than at their level.
                var at = HadraPoint(7700f, 0f, 0f);
                var look = HadraPoint(8300f, 0f, 0f);
                cam.transform.position = at + Vector3.up * (4.2f + AlexandriaPath.EmbankmentTop);
                cam.transform.LookAt(look + Vector3.up * (2.2f + AlexandriaPath.EmbankmentTop));
                Debug.Log("[PLAY] the line on its bank from 7,700 m");
            }
        }
        if (ticks == 484) { Capture("play_kafr_line"); Debug.Log("[PLAY] captured the line on its bank"); }
        // The relay building on its own, at Misr, from the track side, which is the side its doors and
        // windows are on. The first attempt stood 62 m out on the far side and photographed the back
        // wall from nine metres, so this one is placed by the geometry: the face is 35.5 m from the
        // track centre and the camera stands 22 m on the track side of it, far enough back along the
        // line that the corner at the low-chainage end shows as projecting.
        if (ticks == 485)
        {
            var cam = Camera.main;
            if (cam != null)
            {
                cam.fieldOfView = 46f;
                cam.transform.position = HadraPoint(292f, -12f, 0f) + Vector3.up * 6.2f;
                cam.transform.LookAt(HadraPoint(301f, -40f, 0f) + Vector3.up * 6.0f);
                Debug.Log("[PLAY] the relay building from in front of it at " + cam.transform.position.ToString("F1"));
            }
        }
        if (ticks == 486) { Capture("play_relay_building"); Debug.Log("[PLAY] captured the relay building"); }
        // The same building where it stands, with the yard, the cabinet beside it and the platform, so
        // the frame says where in the station it is rather than only what it looks like.
        if (ticks == 487)
        {
            var cam = Camera.main;
            if (cam != null)
            {
                cam.fieldOfView = 50f;
                cam.transform.position = HadraPoint(332f, -11f, 0f) + Vector3.up * 8f;
                cam.transform.LookAt(HadraPoint(300f, -42f, 0f) + Vector3.up * 4f);
                Debug.Log("[PLAY] the relay building in place at Misr from " + cam.transform.position.ToString("F1"));
            }
        }
        if (ticks == 488) { Capture("play_relay_building_wide"); Debug.Log("[PLAY] captured the relay building in place"); }
        // From the field, below and to one side, which is the view that shows whether the bank
        // reads as an embankment or as a wall.
        if (ticks == 489)
        {
            var cam = Camera.main;
            if (cam != null)
            {
                cam.fieldOfView = 60f;
                // Close to the toe of the bank and low: from fifty metres out a 3.5 m bank is one
                // degree of skyline and reads as nothing. The slope runs from 7 m half width at the
                // crest to 14 m at the toe, so the camera stands just beyond the toe.
                var at = HadraPoint(7900f, 19f, 0f);
                var look = HadraPoint(7975f, 0f, 0f);
                cam.transform.position = at + Vector3.up * 1.6f;
                cam.transform.LookAt(look + Vector3.up * AlexandriaPath.EmbankmentTop * 0.75f);
                Debug.Log("[PLAY] the bank from the field at 7,900 m");
            }
        }
        if (ticks == 490) { Capture("play_kafr_bank"); Debug.Log("[PLAY] captured the bank from the field"); }
        // The relay building from far back and low, along the line rather than across it, so the
        // ground between it and the ballast is the subject: he looked at the close frame and read the
        // building as standing on the track, and a frame taken down in the gap is the one that answers
        // that. Nothing is moved by this; it is a different viewpoint on the same geometry.
        if (ticks == 491)
        {
            var cam = Camera.main;
            if (cam != null)
            {
                // Above the verge trees, which stood in the middle of the first attempt, and angled
                // down the line so the ground between the ballast and the apron is the floor of the
                // frame rather than a strip squeezed at the bottom of it.
                // Off the platform end and along the line: at 352 m a tree stood square in front of the
                // building, and the frame is no good if the thing it is about is behind a tree.
                cam.fieldOfView = 44f;
                cam.transform.position = HadraPoint(366f, -9f, 0f) + Vector3.up * 5.5f;
                cam.transform.LookAt(HadraPoint(300f, -40f, 0f) + Vector3.up * 4f);
                Debug.Log("[PLAY] the ground between the building and the track from " + cam.transform.position.ToString("F1"));
            }
        }
        if (ticks == 492) { Capture("play_relay_ground"); Debug.Log("[PLAY] captured the gap between the building and the track"); }
        // The building at Kafr El-Dauwar, where the station stands on the 3.5 m bank and the building
        // is 26 m out, past the toe of it. From the field below, low, so the terrace it stands on and
        // the ground it meets are both in the frame.
        if (ticks == 493)
        {
            var cam = Camera.main;
            if (cam != null)
            {
                // Further out in the field and higher: from 52 m the crest of the slope hid the foot
                // of the building and it read as floating.
                // Far enough out and high enough to see over the crest of the bank's side slope, which
                // cut the foot of the building off and made it read as floating.
                cam.fieldOfView = 45f;
                cam.transform.position = HadraPoint(26845f, -96f, 0f) + Vector3.up * 8f;
                cam.transform.LookAt(HadraPoint(26900f, -30f, 0f) + Vector3.up * 4f);
                Debug.Log("[PLAY] the Kafr El-Dauwar building from the field at " + cam.transform.position.ToString("F1"));
            }
        }
        if (ticks == 494) { Capture("play_relay_kafr"); Debug.Log("[PLAY] captured the Kafr El-Dauwar building from the field"); }
        // The same question from the far side of the track: the rails in the foreground, the building
        // beyond them, and the bare ground in between, which is the view that settles whether it
        // stands on the track or beside it.
        if (ticks == 495)
        {
            var cam = Camera.main;
            if (cam != null)
            {
                cam.fieldOfView = 45f;
                cam.transform.position = HadraPoint(330f, 26f, 0f) + Vector3.up * 4.5f;
                cam.transform.LookAt(HadraPoint(300f, -38f, 0f) + Vector3.up * 4f);
                Debug.Log("[PLAY] across the track at the building from " + cam.transform.position.ToString("F1"));
            }
        }
        // The train standing at the Sidi Gaber platform, seen from the track side at eye height: the
        // gap between the coach side and the platform edge is the thing he says is wrong, so it is
        // photographed where it can be measured rather than argued about.
        if (ticks == 497)
        {
            var cam = Camera.main;
            var drive = Object.FindObjectOfType<TrainDrive>();
            if (cam != null && drive != null)
            {
                drive.distance = 4723f - 270f;
                cam.fieldOfView = 40f;
                cam.transform.position = HadraPoint(4790f, 9f, 0f) + Vector3.up * 2.6f;
                cam.transform.LookAt(HadraPoint(4700f, -1f, 0f) + Vector3.up * 2.4f);
                Debug.Log("[PLAY] the train at the Sidi Gaber platform, distance set to " + drive.distance.ToString("F0"));
            }
        }
        if (ticks == 498) { Capture("play_sidi_train"); Debug.Log("[PLAY] captured the train at the Sidi Gaber platform"); }
        // From inside the cab, at the driver's eye: the first look at whether the inside reads as a
        // cab or as a box, and which way round it is on the locomotive.
        if (ticks == 499)
        {
            var cam = Camera.main;
            var loco = GameObject.Find("Egyptian diesel");
            if (cam != null && loco != null)
            {
                cam.fieldOfView = 62f;
                LocoCab.ShowExterior(false);
                // At the driver's eye over the seat, not against the glass: 0.75 m forward of the
                // cab centre put the camera's nose on the windscreen and the frame was all glass.
                // The eye has to clear the instrument panel, which stands 1.51 m above the cab floor
                // 0.75 m in front of the seat: at 1.35 m the frame was the back of that panel and
                // nothing else. At 1.65 m the panel is the bottom of the frame and the line ahead is
                // through the windscreen.
                // Raised again: at 1.65 m the panel still took the bottom half of the frame. At 1.80 m
                // it is a strip along the bottom and the line ahead has the frame.
                var seat = loco.transform.TransformPoint(new Vector3(-0.75f, LocoCab.FloorY + 1.80f, LocoCab.CabZ - 0.42f));
                var look = loco.transform.TransformPoint(new Vector3(-0.62f, LocoCab.FloorY + 1.52f, LocoCab.CabZ + 8f));
                cam.transform.position = seat;
                cam.transform.LookAt(look);
                Debug.Log("[PLAY] the cab from the driver's seat at " + seat.ToString("F1"));
            }
        }
        if (ticks == 500) { Capture("play_cab_inside"); LocoCab.ShowExterior(true); Debug.Log("[PLAY] captured the inside of the cab"); }
        // The first village on the line, from above the track: the frontage wall, the yard behind it
        // and the houses set back, which is the thing he says was wrong.
        if (ticks == 501)
        {
            var cam = Camera.main;
            if (cam != null)
            {
                cam.fieldOfView = 58f;
                cam.transform.position = HadraPoint(660f, 0f, 0f) + Vector3.up * 9f;
                cam.transform.LookAt(HadraPoint(760f, 0f, 0f) + Vector3.up * 2f);
                Debug.Log("[PLAY] the first village from above the line");
            }
        }
        if (ticks == 502) { Capture("play_village"); Debug.Log("[PLAY] captured the village frontage"); }
        // Straight down on the station roads: whether every road has ballast under its sleepers is a
        // question a plan view answers and a side view does not.
        if (ticks == 503)
        {
            var cam = Camera.main;
            if (cam != null)
            {
                // Along the station roads from outside them, low: from above, the canopy roof was all
                // that could be seen.
                // High and outside the station building, which is 27.6 m tall, so the sight line clears
                // it and every road is seen at once with its ballast.
                cam.fieldOfView = 42f;
                cam.transform.position = HadraPoint(10f, 62f, 0f) + Vector3.up * 44f;
                cam.transform.LookAt(HadraPoint(150f, 0f, 0f) + Vector3.up * 0f);
                Debug.Log("[PLAY] along the station roads from outside them");
            }
        }
        if (ticks == 504) { Capture("play_station_plan"); Debug.Log("[PLAY] captured the station roads from above"); }
        if (ticks == 496)
        {
            // He spotted a pale translucent shape standing in the sky at the right of this frame, with
            // a ragged edge. Rather than guess what it is, the frame names what is under those pixels.
            ProbePixels("the pale shape in the across frame", new[]
            {
                new Vector3(0.58f, 0.62f, 0f), new Vector3(0.64f, 0.63f, 0f), new Vector3(0.70f, 0.62f, 0f),
                new Vector3(0.76f, 0.61f, 0f), new Vector3(0.82f, 0.60f, 0f), new Vector3(0.88f, 0.63f, 0f)
            });
            Capture("play_relay_across");
            Debug.Log("[PLAY] captured the building from across the track");
        }
        // The five-road yard past Sidi Gaber and the turnout that brings a train out of it onto the
        // running line, which he asked for at 04:52.
        if (ticks == 475)
        {
            var cam = Camera.main;
            if (cam != null)
            {
                // From outside the yard on its own side and well above it: the first attempt stood
                // inside a building and the frame was a wall.
                var at = HadraPoint(4560f, 90f, 0f);
                var look = HadraPoint(5000f, 16f, 0f);
                cam.transform.position = at + Vector3.up * 55f;
                cam.transform.LookAt(look);
                Debug.Log("[PLAY] the yard past Sidi Gaber from " + cam.transform.position.ToString("F1"));
            }
        }
        if (ticks == 476) { Capture("play_yard_kafr"); Debug.Log("[PLAY] captured the five road yard and its turnout"); }
        // Both roads' signals in one frame, from between the two roads: the one on the left facing
        // the camera, the one on the right facing away, which is what he asked for at 04:49.
        if (ticks == 477)
        {
            var cam = Camera.main;
            if (cam != null)
            {
                var at = HadraPoint(1505f, 0f, 0f);
                var look = HadraPoint(1527f, 0f, 0f);
                cam.transform.position = at + Vector3.up * 5.6f;
                cam.transform.LookAt(look + Vector3.up * 5.6f);
                Debug.Log("[PLAY] both roads' signals from between the roads");
            }
        }
        if (ticks == 478) { Capture("play_signal_pair"); Debug.Log("[PLAY] captured the two roads' signals together"); }
        // The exhaust as it actually renders. He saw grey squares while the train was moving, so the
        // throttle is held down here and the frame is taken after the plume has had three seconds to
        // build, with the camera riding beside the stack instead of standing still on the ground.
        // The pair on the right-hand platforms at Sidi Gaber, straight down: the two roads must
        // stand between platform 2 and platform 3 with a platform face on each side of them.
        // The pair on the right-hand platforms, from beyond the end of them looking back along the
        // line: straight down was useless, the canopy roof covers the platforms and the tracks
        // underneath it. Past the platform end there is no canopy, so both faces and both roads are
        // in the clear.
        if (ticks == 505)
        {
            var cam = Camera.main;
            if (cam != null)
            {
                // Standing between the two roads in the six-foot, looking back along them: the two
                // rails on either side and a platform face beyond each pair. That is the frame that
                // answers which platforms the pair serves, and it needs no canopy to be seen through.
                // Across the pair from platform 2 to platform 3, at standing height on the platform:
                // the platform face under the camera, the two roads, and the far platform face. There
                // is nothing to read wrong in that.
                // Standing in the six-foot between the two roads and looking back along them: the
                // platform face on each side, the pair between, and the train ahead. The camera is
                // 6 m up so the two faces read together, and the canopy columns sit at the platform
                // edges, either side of the middle of the frame, not across it.
                cam.fieldOfView = 60f;
                cam.transform.position = HadraPoint(4720f, 14.8f, 0f) + Vector3.up * 6.0f;
                cam.transform.LookAt(HadraPoint(4300f, 14.8f, 0f) + Vector3.up * 0.6f);
                Debug.Log("[PLAY] along the pair at Sidi Gaber, a platform face on each side");
            }
        }
        if (ticks == 506) { Capture("play_sidi_pair"); Debug.Log("[PLAY] captured the pair between the right-hand platforms"); }
        if (ticks == 507)
        {
            var cam = Camera.main;
            if (cam != null)
            {
                // The shed is hidden for this one frame. The platforms at Sidi Gaber are under a roof
                // 18.6 m up, so every view of them from outside is a view of the roof: the only way to
                // show that the pair runs between two platform faces is to take the roof off for the
                // frame. Across the station from 62 m out and 40 m up, so the three platforms and the
                // two roads between them are a cross-section.
                var shed = GameObject.Find("Sidi Gaber building");
                if (shed != null) shed.SetActive(false);
                cam.fieldOfView = 50f;
                cam.transform.position = HadraPoint(4450f, 62f, 0f) + Vector3.up * 40f;
                cam.transform.LookAt(HadraPoint(4450f, 10f, 0f) + Vector3.up * 1.0f);
                Debug.Log("[PLAY] Sidi Gaber across the platforms, shed hidden: " + (shed != null ? "found" : "NOT FOUND") + ", to show the pair between them");
            }
        }
        if (ticks == 508)
        {
            Capture("play_sidi_pair_above");
            var shed = FindDeep("Sidi Gaber building");
            if (shed != null) shed.SetActive(true);
            Debug.Log("[PLAY] captured the platforms and the pair between them, shed back on");
        }
        if (ticks == 513)
        {
            var drive = Object.FindObjectOfType<TrainDrive>();
            if (drive != null)
            {
                drive.KeyPressed(KeyCode.UpArrow);
                Debug.Log("[PLAY] throttle held down for the exhaust frame");
            }
        }
        // The rebuilt cab, from the two places a person actually looks at it from: over the seat at
        // the desk, and from the rear corner where the seat, the desk and the console are all in one
        // frame. Both are lit by the two ceiling lamps inside a closed shell.
        if (ticks == 509)
        {
            var cam = Camera.main;
            var loco = GameObject.Find("Egyptian diesel");
            if (cam != null && loco != null)
            {
                LocoCab.ShowExterior(false);
                cam.fieldOfView = 62f;
                cam.transform.position = loco.transform.TransformPoint(new Vector3(-0.72f, LocoCab.FloorY + 1.64f, LocoCab.CabZ - 1.05f));
                cam.transform.LookAt(loco.transform.TransformPoint(new Vector3(0.05f, LocoCab.FloorY + 1.06f, LocoCab.CabZ + 0.50f)));
                Debug.Log("[PLAY] the rebuilt cab from over the seat, at the desk");
            }
        }
        if (ticks == 510) { Capture("play_cab_desk"); Debug.Log("[PLAY] captured the desk and console"); }
        if (ticks == 511)
        {
            var cam = Camera.main;
            var loco = GameObject.Find("Egyptian diesel");
            if (cam != null && loco != null)
            {
                LocoCab.ShowExterior(false);
                cam.fieldOfView = 66f;
                cam.transform.position = loco.transform.TransformPoint(new Vector3(1.08f, LocoCab.FloorY + 1.58f, LocoCab.CabZ - 1.02f));
                cam.transform.LookAt(loco.transform.TransformPoint(new Vector3(-0.35f, LocoCab.FloorY + 1.02f, LocoCab.CabZ + 0.42f)));
                Debug.Log("[PLAY] the rebuilt cab from its rear right corner, seat and desk together");
            }
        }
        if (ticks == 512) { Capture("play_cab_seat"); LocoCab.ShowExterior(true); Debug.Log("[PLAY] captured the seat and desk together"); }

        // Three cameras posed to match his three photographs, so the comparison frame puts his picture
        // and ours side by side at the same angle instead of two views that cannot be compared.
        //   a  58629: at the seat, eye about 1.28 m, wide, the desk edge low in frame and both screens
        //   b  58628: further back and to the right, higher, the desk filling the lower half
        //   c  58627: low and close at the driver's shoulder, the desk across the lower left
        // The desk frames sit at 511-512, so the exhaust camera starts after them: this block
        // overrides the camera every tick and would otherwise have replaced the desk view.
        if (ticks > 513 && ticks < 701)
        {
            var cam = Camera.main;
            var loco = GameObject.Find("Egyptian diesel");
            if (cam != null && loco != null)
            {
                var stack = loco.transform.TransformPoint(new Vector3(0f, 3.3f, 0.8f));
                cam.fieldOfView = 48f;
                cam.transform.position = loco.transform.TransformPoint(new Vector3(15f, 8.5f, 11f));
                cam.transform.LookAt(stack + Vector3.up * 2.6f);
            }
        }
        if (ticks == 701) { Capture("play_exhaust"); Debug.Log("[PLAY] captured the exhaust at speed"); }
        // The Sidi Gaber views from outside are taken at the end of the run, after the exhaust frame:
        // anywhere between 513 and 701 the exhaust camera takes the camera every tick, and everywhere
        // earlier the ticks are already spoken for.
        // Four aerial candidates for Sidi Gaber in one build, because the frame he judges is the frame
        // he sees. c (45 m up, 30 out, 50 degree lens) was the first that read as a station at all, so
        // these four are that camera with a longer lens and a lower stand: the platforms and the two
        // roads have to fill the frame, not sit in the middle of it. The shed is off for all four.
        if (ticks == 702) { PlanSetup("e", 4420f, 30f, 45f, 4500f, 8f, 0f, 38f); }
        if (ticks == 703) { Capture("play_plan_e"); Debug.Log("[PLAY] captured plan e"); }
        if (ticks == 704) { PlanSetup("f", 4400f, 35f, 40f, 4500f, 6f, 0f, 34f); }
        if (ticks == 705) { Capture("play_plan_f"); Debug.Log("[PLAY] captured plan f"); }
        if (ticks == 706) { PlanSetup("g", 4440f, 26f, 38f, 4520f, 10f, 0f, 40f); }
        if (ticks == 707) { Capture("play_plan_g"); Debug.Log("[PLAY] captured plan g"); }
        if (ticks == 708) { PlanSetup("h", 4460f, 30f, 30f, 4530f, 8f, 0f, 45f); }
        if (ticks == 709) { Capture("play_plan_h"); Debug.Log("[PLAY] captured plan h"); }
        // The edge frames. Standing in the middle of platform 2 is 3.7 m from either edge, which is
        // the stand-off he asked for, but the first two aimed down the platform and showed nothing but
        // deck and canopy. These four aim at the edge itself, two each way, because the deck tiles put
        // the camera on a platform whose edge is not the lateral number I assumed.
        // The edge frame: standing on the platform at eye height, 1.3 m back from the edge, looking
        // down past the edge at the rail. The four earlier attempts were 3.7 m back and level, which
        // put the platform's own face between the camera and the rail, so the rail was never in the
        // frame. These four walk the stand-off out across the deck, because the deck's own lateral
        // numbers are not the ones the model file gives after the platform was bent onto the line.
        if (ticks == 710)
        {
            var shed = FindDeep("Sidi Gaber building");
            if (shed != null) shed.SetActive(true);
            EdgeShot("deck 18.0", 4440f, 18.0f, 4448f, 21.0f, 0.15f, 2.70f);
        }
        if (ticks == 711) { Capture("play_edge_18"); Debug.Log("[PLAY] captured the edge from lateral 18"); }
        if (ticks == 712) { EdgeShot("deck 19.5", 4440f, 19.5f, 4448f, 22.5f, 0.15f, 2.70f); }
        if (ticks == 713) { Capture("play_edge_19"); Debug.Log("[PLAY] captured the edge from lateral 19.5"); }
        if (ticks == 714) { EdgeShot("deck 21.0", 4440f, 21.0f, 4448f, 24.0f, 0.15f, 2.70f); }
        if (ticks == 715) { Capture("play_edge_21"); Debug.Log("[PLAY] captured the edge from lateral 21"); }
        if (ticks == 716) { EdgeShot("deck 22.5", 4440f, 22.5f, 4448f, 25.5f, 0.15f, 2.70f); }
        if (ticks == 717) { Capture("play_edge_22"); Debug.Log("[PLAY] captured the edge from lateral 22.5"); }
        if (ticks == 718)
        {
            // The probes used to ride the consist, which by this tick has driven to Sidi Gaber, so the
            // camera looked at a different stretch of track from the one where the blue lines show.
            // The pose is the one the night frame at 412 was taken from, where they do show.
            var night = Object.FindObjectOfType<NightMode>();
            if (night != null) { night.SetNight(true); night.SetHeadlight(true); }
            var cam = Camera.main;
            if (cam != null)
            {
                cam.transform.position = probePose;
                cam.transform.rotation = probeRotation;
                cam.fieldOfView = probeFov;
                Debug.Log("[PLAY] probe night view back at the night camera " + probePose.ToString("F1"));
            }
        }
        if (ticks == 719) { Capture("play_probe_base"); Debug.Log("[PLAY] probe baseline"); }
        if (ticks == 720)
        {
            ProbePixels("blue line", new Vector3[] {
                new Vector3(0.292f, 0.050f, 0f), new Vector3(0.745f, 0.065f, 0f),
                new Vector3(0.231f, 0.047f, 0f), new Vector3(0.330f, 0.108f, 0f),
                new Vector3(0.802f, 0.060f, 0f), new Vector3(0.308f, 0.150f, 0f) });
        }
        // Each of the five submeshes of our plain track flattened to matte magenta in turn. Matte,
        // because at 0.9 metallic the shader shows the reflection and the paint never reached the
        // frame - which is why the earlier magenta probes came back with no magenta in them.
        if (ticks == 721) { TintPlain(2, Color.magenta); Debug.Log("[PLAY] probe: rails matte magenta"); }
        if (ticks == 722) { Capture("play_probe_rails"); TintPlain(2, null); Debug.Log("[PLAY] probe captured with the rails matte magenta"); }
        if (ticks == 723) { TintPlain(0, Color.magenta); Debug.Log("[PLAY] probe: ballast matte magenta"); }
        if (ticks == 724) { Capture("play_probe_ballast"); TintPlain(0, null); Debug.Log("[PLAY] probe captured with the ballast matte magenta"); }
        if (ticks == 725) { TintPlain(3, Color.magenta); Debug.Log("[PLAY] probe: sleepers matte magenta"); }
        if (ticks == 726) { Capture("play_probe_sleepers"); TintPlain(3, null); Debug.Log("[PLAY] probe captured with the sleepers matte magenta"); }
        if (ticks == 727) { TintPlain(1, Color.magenta); Debug.Log("[PLAY] probe: concrete matte magenta"); }
        if (ticks == 728) { Capture("play_probe_concrete"); TintPlain(1, null); Debug.Log("[PLAY] probe captured with the concrete matte magenta"); }
        if (ticks == 729) { TintPlain(4, Color.magenta); Debug.Log("[PLAY] probe: rusty rails matte magenta"); }
        if (ticks == 730) { Capture("play_probe_rusty"); TintPlain(4, null); Debug.Log("[PLAY] probe captured with the rusty rails matte magenta"); }
        if (ticks == 731)
        {
            var night = Object.FindObjectOfType<NightMode>();
            if (night != null) night.SetNight(false);
        }
        // What the dark green patches on the platform are, and what the grey slab hanging in the sky
        // above the canopy is. Hiding one candidate at a time and comparing the frames names them,
        // which a picture alone cannot do.
        if (ticks == 732) { PlanSetup("diag", 4420f, 30f, 45f, 4520f, 10f, 0f, 50f); }
        if (ticks == 733) { Capture("play_diag_plan"); Debug.Log("[PLAY] diagnostic plan baseline"); }
        if (ticks == 734) { ToggleNamed("corridor verges", false); Debug.Log("[PLAY] diag: corridor verges off"); }
        if (ticks == 735) { Capture("play_diag_noverges"); ToggleNamed("corridor verges", true); Debug.Log("[PLAY] diag captured without the corridor verges"); }
        if (ticks == 736) { ToggleNamed("verge weeds", false); Debug.Log("[PLAY] diag: verge weeds off"); }
        if (ticks == 737) { Capture("play_diag_noweeds"); ToggleNamed("verge weeds", true); Debug.Log("[PLAY] diag captured without the verge weeds"); }
        if (ticks == 738) { EdgeShot("diag", 4440f, 14.6f, 4452f, 9.0f, 0.40f); }
        if (ticks == 739) { Capture("play_diag_edge"); Debug.Log("[PLAY] diagnostic edge baseline"); }
        if (ticks == 740)
        {
            var shed = FindDeep("Sidi Gaber building");
            if (shed != null) shed.SetActive(false);
            Debug.Log("[PLAY] diag: the Sidi Gaber building piece off, to see whether the slab in the sky and the two canopies are his");
        }
        if (ticks == 741) { Capture("play_diag_edge_noshed"); Debug.Log("[PLAY] diag captured without the building piece"); }
        if (ticks == 742)
        {
            var shed = FindDeep("Sidi Gaber building");
            if (shed != null) shed.SetActive(true);
        }
        // What the grey slabs hanging in the sky are. They survived hiding his building, so they are
        // something of ours, and a name is worth more than a guess at the shape.
        if (ticks == 743) { EdgeShot("slabs", 4440f, 14.6f, 4452f, 9.0f, 0.40f); }
        if (ticks == 744)
        {
            ProbePixels("slab in the sky", new Vector3[] {
                new Vector3(0.77f, 0.94f, 0f), new Vector3(0.77f, 0.85f, 0f),
                new Vector3(0.77f, 0.74f, 0f), new Vector3(0.36f, 0.82f, 0f),
                new Vector3(0.20f, 0.86f, 0f) });
        }
        // The cab cameras. These sat at 520-529, which is inside the exhaust block's range: that block
        // takes the camera every tick from 514 to 701, so every one of those frames came back as the
        // exhaust shot from outside the locomotive. They live at the end of the run now, after the
        // exhaust frame and after the night probes, where nothing else writes the camera.
        // Pose and capture in the same tick. They used to be a tick apart, and the locomotive moves
        // between ticks, so the camera stayed where it was put while the cab slid forward round it:
        // two of these frames came back as the inside of the rear door instead of the desk. Capturing
        // in the same tick leaves no gap for the train to move through.
        if (ticks == 746) { CabShot("reference", 0.02f, 1.60f, -0.80f, 0.00f, 1.02f, 1.10f, 60f); Capture("play_cab_ref"); Debug.Log("[PLAY] captured the cab from his reference angle"); }
        if (ticks == 748) { CabShot("reference wide", 0.02f, 1.56f, -0.72f, 0.00f, 1.02f, 1.10f, 68f); Capture("play_cab_ref_wide"); Debug.Log("[PLAY] captured the cab from a wider reference angle"); }
        if (ticks == 750) { CabShot("a", -0.62f, 1.28f, -0.35f, 0.10f, 1.12f, 1.20f, 68f); Capture("play_cmp_a"); Debug.Log("[PLAY] captured the cab for photo a"); }
        if (ticks == 752) { CabShot("b", 0.22f, 1.34f, -0.94f, -0.30f, 1.02f, 1.10f, 64f); Capture("play_cmp_b"); Debug.Log("[PLAY] captured the cab for photo b"); }
        // From the driver's own eye, looking down at his feet: the angle that shows whether the
        // console is a body standing on the floor or a panel hanging off the desk, and the one he
        // would actually look at. Between the two seats at knee height photographed the underside
        // of the desk and two seat pedestals, which reads as a black hole rather than a footwell.
        // Between the two seats, below the desk top and looking forward at the front of the console.
        // The first attempt sat behind the secondman's seat back and photographed the back of the seat.
        if (ticks == 756) { CabShot("footwell", -0.62f, 1.50f, -0.52f, -0.34f, 0.58f, 0.66f, 70f); Capture("play_cab_footwell"); Debug.Log("[PLAY] captured the console front and the footwell"); }
        if (ticks == 754) { CabShot("c", 0.05f, 1.15f, -0.20f, -0.45f, 1.02f, 1.15f, 72f); Capture("play_cmp_c"); LocoCab.ShowExterior(true); Debug.Log("[PLAY] captured the cab for photo c"); }
        if (ticks == (MinimalRun.On ? 430 : 760)) Finish(0);
        if (ticks > 4000) Finish(1);
    }

    // ScreenCapture writes nothing in batch mode, so the frame is taken the way the still
    // renderer takes its own: the game camera renders into a texture and the file is written
    // here. The screen capture is tried as well, because that one would carry the HUD strip with
    // the frame times on it.
    // A point at Hadra: s metres along the corridor, lateral metres to the right of it, height above
    // the rail base. The same frame the station builder uses.
    static readonly System.Collections.Generic.Dictionary<Material, float> tintSmooth =
        new System.Collections.Generic.Dictionary<Material, float>();
    static readonly System.Collections.Generic.Dictionary<Material, float> tintMetal =
        new System.Collections.Generic.Dictionary<Material, float>();

    static Vector3 probePose;
    static Quaternion probeRotation;
    static float probeFov = 60f;

    static Vector3 HadraPoint(float s, float lateral, float height)
    {
        var origin = AlexandriaPath.At(300f, 0f, 0f);
        var p = AlexandriaPath.At(s, lateral, height);
        return new Vector3(p.x + (8.55f - origin.x), p.y, p.z + (300f - origin.z));
    }

    // What is on the ground under a few pixels: the object, its material and how far away it is.
    // What object and material sit under a set of viewport points, nearest first.
    static void ProbePixels(string what, Vector3[] points)
    {
        var cam = Camera.main;
        if (cam == null) return;
        var renderers = Object.FindObjectsOfType<Renderer>();
        for (int i = 0; i < points.Length; i++)
        {
            var ray = cam.ViewportPointToRay(points[i]);
            string best = "nothing";
            float bestDistance = float.MaxValue;
            foreach (var r in renderers)
            {
                if (r == null) continue;
                if (r.bounds.Contains(cam.transform.position)) continue;
                float distance;
                if (r.bounds.IntersectRay(ray, out distance) && distance < bestDistance)
                {
                    bestDistance = distance;
                    best = r.name + " / " + (r.sharedMaterial != null ? r.sharedMaterial.name : "no material")
                         + " / shader " + (r.sharedMaterial != null && r.sharedMaterial.shader != null
                                           ? r.sharedMaterial.shader.name : "none");
                }
            }
            Debug.Log("[PROBE] " + what + " at " + points[i].x.ToString("F2") + "," + points[i].y.ToString("F2")
                      + ": " + best + (bestDistance < float.MaxValue ? " at " + bestDistance.ToString("F0") + " m" : ""));
        }
    }

    static void ProbeGround(Camera cam)
    {
        // Read off the frame itself, not guessed: the grey patch on the left of the face-on shot
        // sits between x 0.22 and 0.36 and y 0.29 and 0.36 of the view, and the one on the right
        // around x 0.83 to 0.89 at the same height.
        var pixels = new[]
        {
            new Vector3(0.234f, 0.333f, 0f), new Vector3(0.273f, 0.306f, 0f), new Vector3(0.328f, 0.319f, 0f),
            new Vector3(0.859f, 0.333f, 0f), new Vector3(0.250f, 0.350f, 0f), new Vector3(0.300f, 0.290f, 0f),
            new Vector3(0.350f, 0.340f, 0f), new Vector3(0.845f, 0.310f, 0f), new Vector3(0.870f, 0.355f, 0f),
            new Vector3(0.240f, 0.310f, 0f), new Vector3(0.310f, 0.345f, 0f), new Vector3(0.860f, 0.290f, 0f)
        };
        var renderers = Object.FindObjectsOfType<Renderer>();
        for (int i = 0; i < pixels.Length; i++)
        {
            var ray = cam.ViewportPointToRay(pixels[i]);
            string best = "nothing";
            float bestDistance = float.MaxValue;
            foreach (var r in renderers)
            {
                if (r == null || r.sharedMaterial == null) continue;
                // A box that contains the camera says nothing about what the pixel is pointing at:
                // the horizon ridge spans the whole corridor, so it used to win every ray with a
                // negative distance and name itself as everything on the ground.
                if (r.bounds.Contains(cam.transform.position)) continue;
                float distance;
                if (!r.bounds.IntersectRay(ray, out distance)) continue;
                if (distance < 0f) continue;
                if (distance >= bestDistance) continue;
                bestDistance = distance;
                string parent = r.transform.parent != null ? r.transform.parent.name : "no parent";
                best = r.name + " | " + r.sharedMaterial.name + " | under " + parent;
            }
            // Where the ray meets the ground itself, worked out rather than hit: the ground is flat
            // enough that a plane at y=0 answers it, and a dark pixel whose ground point is empty is
            // a shadow on the ground, not an object standing there.
            string ground = "off the ground";
            // A ray that points at or above the horizon still passes over ground, so when the
            // straight-down plane maths has no answer, drop a plumb line from a point out along the
            // same bearing. Without this the probe reported "off the ground" for every pixel in a
            // frame taken level, which is most of them.
            var probePt = Vector3.zero;
            bool haveProbe = false;
            if (ray.direction.y < -0.001f)
            {
                float t2 = (0f - ray.origin.y) / ray.direction.y;
                if (t2 > 0f && t2 < 3000f) { probePt = ray.origin + ray.direction * t2; haveProbe = true; }
            }
            if (!haveProbe)
            {
                var ahead = ray.origin + ray.direction * 40f + Vector3.up * 60f;
                if (Physics.Raycast(ahead, Vector3.down, out var drop, 200f, ~0, QueryTriggerInteraction.Ignore))
                { probePt = drop.point; haveProbe = true; }
            }
            if (haveProbe)
                {
                    var pt = probePt;
                    var origin2 = AlexandriaPath.At(300f, 0f, 0f);
                    var local = new Vector3(pt.x - (8.55f - origin2.x), 0f, pt.z - (300f - origin2.z));
                    float bestS = 0f, bestLateral = 0f, bestD = float.MaxValue;
                    for (float ss = 300f; ss <= AlexandriaPath.Length; ss += 5f)
                    {
                        var q = AlexandriaPath.At(ss, 0f, 0f);
                        var qw = new Vector3(q.x + (8.55f - origin2.x), 0f, q.z + (300f - origin2.z));
                        float d2 = (qw - local).magnitude;
                        if (d2 < bestD) { bestD = d2; bestS = ss; }
                    }
                    float hd = AlexandriaPath.Heading(bestS) * Mathf.Deg2Rad;
                    var across2 = new Vector3(Mathf.Cos(hd), 0f, -Mathf.Sin(hd));
                    var onLine = AlexandriaPath.At(bestS, 0f, 0f);
                    var onLineW = new Vector3(onLine.x + (8.55f - origin2.x), 0f, onLine.z + (300f - origin2.z));
                    bestLateral = Vector3.Dot(local - onLineW, across2);
                    ground = "ground at " + bestS.ToString("F0") + " m, " + bestLateral.ToString("F1") + " m to the right";
                }
            Debug.Log("[GROUND] pixel " + pixels[i].x.ToString("F2") + "," + pixels[i].y.ToString("F2")
                      + " -> " + best + " at " + (bestDistance == float.MaxValue ? "no hit" : bestDistance.ToString("F1") + " m")
                      + " | " + ground);
        }
    }

    // Hide or show every object whose name starts with the prefix, so a probe can take one layer
    // out of the frame and put it back.
    // GameObject.Find only sees active objects, and the station is deactivated whenever the run has
    // carried the train past it, so the shed was still standing in the frame after being told to go.
    // One aerial candidate: a point along the corridor to stand at, a point to look at, and a lens.
    static void PlanSetup(string tag, float camS, float camLat, float camH,
                          float lookS, float lookLat, float lookH, float fov)
    {
        var cam = Camera.main;
        if (cam == null) return;
        var shed = FindDeep("Sidi Gaber building");
        if (shed != null) shed.SetActive(false);
        cam.fieldOfView = fov;
        cam.transform.position = HadraPoint(camS, camLat, 0f) + Vector3.up * camH;
        cam.transform.LookAt(HadraPoint(lookS, lookLat, 0f) + Vector3.up * lookH);
        Debug.Log("[PLAY] plan " + tag + ": camera at s=" + camS.ToString("F0") + " lateral "
                  + camLat.ToString("F0") + " up " + camH.ToString("F0") + ", lens " + fov.ToString("F0")
                  + ", shed " + (shed != null ? "hidden" : "NOT FOUND"));
    }

    // A frame from the middle of platform 2, 3.7 m from either edge, at 1.55 m, aimed at a point
    // on the edge so the rail beyond it and the paving edge are in the same picture.
    // A camera inside the cab at a point given in cab-local metres (x right, y up from the cab floor,
    // z forward), looking at another such point. The cab sits at FloorY above the locomotive origin
    // and CabZ forward of it, which is the frame LocoCab builds in.
    static void CabShot(string tag, float x, float y, float z, float lx, float ly, float lz, float fov)
    {
        var cam = Camera.main;
        var loco = GameObject.Find("Egyptian diesel");
        if (cam == null || loco == null) return;
        LocoCab.ShowExterior(false);
        cam.fieldOfView = fov;
        cam.transform.position = loco.transform.TransformPoint(new Vector3(x, LocoCab.FloorY + y, LocoCab.CabZ + z));
        cam.transform.LookAt(loco.transform.TransformPoint(new Vector3(lx, LocoCab.FloorY + ly, LocoCab.CabZ + lz)));
        Debug.Log("[PLAY] cab camera " + tag + ": eye (" + x.ToString("F2") + ", " + y.ToString("F2") + ", "
                  + z.ToString("F2") + ") lens " + fov.ToString("F0"));
    }

    static void EdgeShot(string tag, float s, float lat, float targetS, float targetLat, float targetH)
    {
        EdgeShot(tag, s, lat, targetS, targetLat, targetH, 1.55f);
    }

    static void EdgeShot(string tag, float s, float lat, float targetS, float targetLat, float targetH, float eye)
    {
        var cam = Camera.main;
        if (cam == null) return;
        cam.fieldOfView = 58f;
        cam.transform.position = HadraPoint(s, lat, 0f) + Vector3.up * eye;
        cam.transform.LookAt(HadraPoint(targetS, targetLat, 0f) + Vector3.up * targetH);
        Debug.Log("[PLAY] edge " + tag + ": from lateral " + lat.ToString("F1") + " at s=" + s.ToString("F0")
                  + " looking at lateral " + targetLat.ToString("F0") + " from " + eye.ToString("F2") + " m");
    }

    static GameObject FindDeep(string name)
    {
        foreach (var t in Object.FindObjectsOfType<Transform>(true))
            if (t != null && t.name == name) return t.gameObject;
        return null;
    }

    static void ToggleNamed(string prefix, bool enabled)
    {
        var seen = new System.Collections.Generic.HashSet<GameObject>();
        foreach (var renderer in Object.FindObjectsOfType<Renderer>(true))
        {
            if (renderer == null) continue;
            var go = renderer.gameObject;
            if (!go.name.StartsWith(prefix)) continue;
            if (!seen.Add(go)) continue;
            go.SetActive(enabled);
        }
    }

    static readonly System.Collections.Generic.Dictionary<Material, Color> tintOriginal =
        new System.Collections.Generic.Dictionary<Material, Color>();

    // Tint one submesh of the plain track magenta, or put it back with null.
    static void TintPlain(int submesh, Color? tint)
    {
        foreach (var renderer in Object.FindObjectsOfType<Renderer>())
        {
            if (renderer == null || !renderer.gameObject.name.StartsWith("plain track")) continue;
            var mats = renderer.materials;
            if (submesh >= mats.Length) continue;
            var material = mats[submesh];
            if (material == null) continue;
            if (tint.HasValue)
            {
                if (!tintOriginal.ContainsKey(material))
                {
                    tintOriginal[material] = material.color;
                    if (material.HasProperty("_Smoothness")) tintSmooth[material] = material.GetFloat("_Smoothness");
                    if (material.HasProperty("_Metallic")) tintMetal[material] = material.GetFloat("_Metallic");
                }
                material.color = tint.Value;
                if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", tint.Value);
                // Painted magenta is not enough on a metallic surface: at 0.9 metallic the shader
                // shows the reflection and the base colour barely reaches the frame. Flatten it too,
                // so the frame answers whether this submesh owns the blue line.
                if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.05f);
                if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
            }
            else if (tintOriginal.ContainsKey(material))
            {
                material.color = tintOriginal[material];
                if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", tintOriginal[material]);
                float v;
                if (material.HasProperty("_Smoothness") && tintSmooth.TryGetValue(material, out v)) material.SetFloat("_Smoothness", v);
                if (material.HasProperty("_Metallic") && tintMetal.TryGetValue(material, out v)) material.SetFloat("_Metallic", v);
            }
        }
    }

    static void Capture(string name)
    {
        // In the minimal scene only the two head-on lamp frames are wanted; every other capture is
        // skipped rather than rendered, which is most of where the time goes.
        if (MinimalRun.On && name != "play_night_head_on" && name != "play_night_head_on_upper")
        {
            Debug.Log("[PLAY] minimal run: skipped " + name);
            return;
        }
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
