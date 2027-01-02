using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// The frame that answers "is this the real map": the station on the real Cairo to Alexandria line,
// seen from above, with the trains that are standing in it labelled and the real network on the inset.
//
// This runs in PLAY MODE, the same way the train's own stills are taken. In edit mode the station came
// back as black platform decks and no trains: the drive has not started, the rig has not placed the
// camera, and the runtime quality the game sets for itself is not applied. The in-app capture from the
// same build shows the station properly, so this uses that path.
public static class RealMapShot
{
    const string ScenePath = "Assets/Scenes/Alexandria.unity";
    const string OverlayPath = "Assets/Textures/ui/overlay_station.png";
    const int Width = 1280;
    const int Height = 720;
    // The train is 288 m: a 22.89 m locomotive and ten coaches at 26.48 m pitch. The platforms run
    // from z 22 to z 360, so the consist stands with its tail just past the head building and its
    // locomotive near the far end of the platform, and every vehicle is beside a platform edge.
    const float StationChainage = 300f;

    static readonly string[] LabelPaths =
    {
        "Assets/Textures/ui/label_1.png", "Assets/Textures/ui/label_2.png",
        "Assets/Textures/ui/label_3.png", "Assets/Textures/ui/label_4.png",
    };

    static int ticks;
    static bool done;

    public static void Run()
    {
        if (!File.Exists(ScenePath))
        {
            Debug.LogError("[REALMAP] no scene at " + ScenePath);
            EditorApplication.Exit(1);
            return;
        }
        if (UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline == null)
        {
            var urp = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.RenderPipelineAsset>(
                "Assets/Settings/URP-Pipeline.asset");
            if (urp != null)
            {
                UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline = urp;
                QualitySettings.renderPipeline = urp;
                Debug.Log("[REALMAP] URP pipeline was missing; restored " + urp.name);
            }
        }

        EditorSceneManager.OpenScene(ScenePath);
        Directory.CreateDirectory("renders");
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
        EditorApplication.update += Tick;
        Debug.Log("[REALMAP] entering play mode");
        EditorApplication.EnterPlaymode();
    }

    static void Tick()
    {
        if (done) return;
        ticks++;
        var drive = Object.FindObjectOfType<TrainDrive>();
        if (drive == null || drive.consist == null) return;
        var cameras = Object.FindObjectOfType<TrainCameras>();
        var cam = Camera.main;
        if (cam == null) return;

        // One warm-up frame first: the first capture of a run comes back wrong, every time.
        if (ticks == 40)
        {
            Capture("play_realmap_warmup", cam, drive, null, null);
        }

        if (ticks == 50)
        {
            int top = QualitySettings.names.Length - 1;
            QualitySettings.SetQualityLevel(top, true);
            Debug.Log("[REALMAP] quality " + QualitySettings.names[QualitySettings.GetQualityLevel()]);

            drive.PlaceAt(StationChainage);
            if (cameras != null) cameras.enabled = false;

            var consist = drive.consist;
            var forward = consist.forward; forward.y = 0f; forward.Normalize();
            var across = Vector3.Cross(Vector3.up, forward).normalized;

            // The station's own roads, from its README: -38.60, -23.35, -10.85, -6.25, +6.25, +10.85,
            // +23.35. The consist stands on +6.25. Copies go on the others, each a little further along
            // so they do not line up like books on a shelf. Copies only: the scene is not changed.
            var trains = new System.Collections.Generic.List<Transform> { consist };
            float[] roadX = { -6.25f, -10.85f, 10.85f };
            // Staggered a little along the platform, and only northward: the platform starts at z 22
            // and a 288 m train only just fits, so anything placed further back puts the last coach
            // off the end of the platform, which is the fault he pointed at.
            float[] along = { 20f, 40f, 8f };
            for (int i = 0; i < roadX.Length; i++)
            {
                var copy = Object.Instantiate(consist.gameObject);
                copy.name = "standing train " + (i + 1);
                float shift = roadX[i] - consist.position.x;
                copy.transform.position = consist.position + across * shift + forward * along[i];
                copy.transform.rotation = consist.rotation;
                foreach (var td in copy.GetComponentsInChildren<TrainDrive>(true)) td.enabled = false;
                foreach (var tc in copy.GetComponentsInChildren<TrainCameras>(true)) tc.enabled = false;
                trains.Add(copy.transform);
            }

            // High and three quarters on, from the open end, looking back along the platform roads.
            // Pulled back to z 520 and set at 50 m so the whole 338 m of platform is in the frame
            // with a 288 m train on it: at the old stand the platform's north end and the trains on
            // it were behind the camera.
            var lookAt = new Vector3(-20f, 6f, 210f);
            var camPos = new Vector3(100f, 100f, 500f);
            cam.transform.position = camPos;
            cam.transform.rotation = Quaternion.LookRotation((lookAt - camPos).normalized, Vector3.up);
            cam.fieldOfView = 46f;
            Debug.Log("[REALMAP] trains " + trains.Count + ", consist at " + consist.position.ToString("F1")
                      + ", camera at " + camPos.ToString("F1"));

            Capture("real_map_station", cam, drive, trains, null);

            // A second frame, low and along the platform. The overview cannot answer the question he
            // actually asked, which is whether a coach or a locomotive stands clear of the end of the
            // platform; from nine metres up the platform runs away past the trains and that reads.
            // Standing on the third island platform near its north end, looking back down the
            // platform. The first try was off the platform in the trees, which is what the frame
            // came back as: the platform is 12.6 to 21.0 in x, and this stands inside that.
            var closeAt = new Vector3(17f, 7f, 345f);
            var closeLook = new Vector3(4f, 3f, 170f);
            cam.transform.position = closeAt;
            cam.transform.rotation = Quaternion.LookRotation((closeLook - closeAt).normalized, Vector3.up);
            cam.fieldOfView = 50f;
            Capture("real_map_platform", cam, drive, null, null);

            // Kafr El-Dauwar, the first station past Sidi Gaber, where the line has run since the
            // path was extended but nothing stood. Shot from the field on the east side.
            float railY = AlexandriaScene.RailTopStation + AlexandriaPath.RailLift(26900f);
            var kafrAt = AlexandriaPath.At(26900f, 0f, railY + 4f);
            var kafrCam = AlexandriaPath.At(26760f, 78f, railY + 42f);
            cam.transform.position = kafrCam;
            cam.transform.rotation = Quaternion.LookRotation((kafrAt - kafrCam).normalized, Vector3.up);
            cam.fieldOfView = 40f;
            Capture("real_map_kafr", cam, drive, null, null);
        }

        if (ticks == (MinimalRun.On ? 50 : 62)) Finish(0);
        if (ticks > 4000) Finish(1);
    }

    static void Capture(string name, Camera cam, TrainDrive drive,
                        System.Collections.Generic.List<Transform> trains, string unused)
    {
        var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
        rt.Create();
        var previous = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();

        RenderTexture.active = rt;
        var frame = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        frame.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
        frame.Apply();

        // Where each train is in the frame, asked while the frame is still the camera's target.
        Vector3[] labelAt = null;
        if (trains != null)
        {
            labelAt = new Vector3[trains.Count];
            for (int i = 0; i < trains.Count; i++)
                labelAt[i] = cam.WorldToScreenPoint(trains[i].position + Vector3.up * 2.6f);
        }

        RenderTexture.active = null;
        cam.targetTexture = previous;

        if (name == "real_map_station")
        {
            var overlay = LoadReadable(OverlayPath);
            if (overlay != null)
            {
                Composite(frame, overlay);
                Object.DestroyImmediate(overlay);
            }
            if (labelAt != null)
            {
                // Labels are placed on their trains and then pushed apart: two trains on adjacent roads
                // project to almost the same height, and two labels on top of each other cannot be read.
                var placed = new System.Collections.Generic.List<Rect>();
                for (int i = 0; i < LabelPaths.Length && i < labelAt.Length; i++)
                {
                    var label = LoadReadable(LabelPaths[i]);
                    if (label == null) continue;
                    if (labelAt[i].z > 0f)
                    {
                        var rect = new Rect(Mathf.RoundToInt(labelAt[i].x) - label.width / 2,
                                            Mathf.RoundToInt(labelAt[i].y) + 4,
                                            label.width, label.height);
                        for (int guard = 0; guard < 12; guard++)
                        {
                            bool clash = false;
                            foreach (var other in placed)
                                if (rect.Overlaps(other)) { clash = true; break; }
                            if (!clash) break;
                            rect.y += rect.height + 3f;
                        }
                        placed.Add(rect);
                        // A leader from the label down to the train it names. Without it a stack of
                        // pushed-apart labels says which trains are in the station but not which is
                        // which, and the label floats over the shed roof pointing at nothing.
                        int lx0 = Mathf.RoundToInt(rect.center.x), ly0 = Mathf.RoundToInt(rect.y);
                        int lx1 = Mathf.RoundToInt(labelAt[i].x), ly1 = Mathf.RoundToInt(labelAt[i].y);
                        // dark under, amber over: a hairline has to be readable on the dark shed and on
                        // the pale ground, and one colour cannot do both
                        Line(frame, lx0, ly0, lx1, ly1, new Color32(18, 22, 28, 255), 3);
                        Line(frame, lx0, ly0, lx1, ly1, new Color32(240, 186, 74, 255), 1);
                        Blit(frame, label, Mathf.RoundToInt(rect.x), Mathf.RoundToInt(rect.y));
                    }
                    Object.DestroyImmediate(label);
                }
            }
        }

        frame.Apply();
        File.WriteAllBytes("renders/" + name + ".png", frame.EncodeToPNG());

        var pixels = frame.GetPixels();
        int magenta = 0, clipped = 0;
        for (int i = 0; i < pixels.Length; i++)
        {
            var px = pixels[i];
            if (px.r > 0.75f && px.g < 0.25f && px.b > 0.75f) magenta++;
            if (px.r > 0.97f && px.g > 0.97f && px.b > 0.97f) clipped++;
        }
        Debug.Log("[REALMAP] wrote renders/" + name + ".png: magenta "
                  + ((float)magenta / pixels.Length * 100f).ToString("F1") + "%, clipped "
                  + ((float)clipped / pixels.Length * 100f).ToString("F1") + "%");

        Object.DestroyImmediate(frame);
        Object.DestroyImmediate(rt);
    }

    // A leader from a label to the point it names, drawn `width` pixels thick.
    static void Line(Texture2D frame, int x0, int y0, int x1, int y1, Color32 ink, int width)
    {
        int dx = Mathf.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1;
        int dy = -Mathf.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1;
        int err = dx + dy;
        int half = width / 2;
        for (int guard = 0; guard < 4096; guard++)
        {
            for (int oy = -half; oy <= half; oy++)
                for (int ox = -half; ox <= half; ox++)
                    Dot(frame, x0 + ox, y0 + oy, ink);
            if (x0 == x1 && y0 == y1) break;
            int e2 = 2 * err;
            if (e2 >= dy) { err += dy; x0 += sx; }
            if (e2 <= dx) { err += dx; y0 += sy; }
        }
        int r = 2 + half;
        for (int oy = -r; oy <= r; oy++)
            for (int ox = -r; ox <= r; ox++)
                if (ox * ox + oy * oy <= r * r) Dot(frame, x1 + ox, y1 + oy, ink);
    }

    static void Dot(Texture2D frame, int x, int y, Color32 c)
    {
        if (x < 0 || y < 0 || x >= frame.width || y >= frame.height) return;
        frame.SetPixel(x, y, c);
    }

    static Texture2D LoadReadable(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return null;
        if (!importer.isReadable || importer.npotScale != TextureImporterNPOTScale.None
            || importer.maxTextureSize < 2048 || importer.mipmapEnabled)
        {
            importer.isReadable = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 2048;
            importer.mipmapEnabled = false;
            importer.textureType = TextureImporterType.Default;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static void Blit(Texture2D frame, Texture2D sprite, int atX, int atY)
    {
        var src = sprite.GetPixels32();
        var dst = frame.GetPixels32();
        for (int y = 0; y < sprite.height; y++)
        {
            int fy = atY + y;
            if (fy < 0 || fy >= frame.height) continue;
            for (int x = 0; x < sprite.width; x++)
            {
                int fx = atX + x;
                if (fx < 0 || fx >= frame.width) continue;
                var s = src[y * sprite.width + x];
                if (s.a == 0) continue;
                float a = s.a / 255f;
                int d = fy * frame.width + fx;
                dst[d] = new Color32(
                    (byte)(s.r * a + dst[d].r * (1f - a)),
                    (byte)(s.g * a + dst[d].g * (1f - a)),
                    (byte)(s.b * a + dst[d].b * (1f - a)),
                    255);
            }
        }
        frame.SetPixels32(dst);
    }

    static int Composite(Texture2D frame, Texture2D overlay)
    {
        var top = overlay.GetPixels32();
        var bottom = frame.GetPixels32();
        if (top.Length != bottom.Length)
        {
            Debug.LogWarning("[REALMAP] overlay is " + overlay.width + "x" + overlay.height
                             + " and the frame is " + frame.width + "x" + frame.height);
            return 0;
        }
        int touched = 0;
        for (int i = 0; i < top.Length; i++)
        {
            byte a = top[i].a;
            if (a == 0) continue;
            float alpha = a / 255f;
            bottom[i] = new Color32(
                (byte)(top[i].r * alpha + bottom[i].r * (1f - alpha)),
                (byte)(top[i].g * alpha + bottom[i].g * (1f - alpha)),
                (byte)(top[i].b * alpha + bottom[i].b * (1f - alpha)),
                255);
            touched++;
        }
        frame.SetPixels32(bottom);
        return touched;
    }

    static void Finish(int code)
    {
        done = true;
        EditorApplication.update -= Tick;
        Debug.Log("[REALMAP] done");
        EditorApplication.Exit(code);
    }
}
