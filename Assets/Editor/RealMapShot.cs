using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// The frame that answers "is this the real map": the train standing at a real station, on the real
// line, with the station's real name on the frame and a small map of the real network showing which
// line it is on.
//
// The station is Alexandria Misr, the one he modelled himself, at its own OpenStreetMap position
// (31.193363 N, 29.906759 E). The line under it is the OSM running line the corridor was built from.
// The map is drawn from every railway way and station in Egypt, fetched from Overpass and rendered by
// tools/network_map.py into the overlay this frame is composited with.
public static class RealMapShot
{
    const string ScenePath = "Assets/Scenes/Alexandria.unity";
    const string OverlayPath = "Assets/Textures/ui/overlay_station.png";
    static readonly string[] LabelPaths =
    {
        "Assets/Textures/ui/label_1.png", "Assets/Textures/ui/label_2.png",
        "Assets/Textures/ui/label_3.png", "Assets/Textures/ui/label_4.png",
    };
    const int Width = 1280;
    const int Height = 720;

    public static void Run()
    {
        int exit = 0;
        try
        {
            if (!File.Exists(ScenePath))
            {
                Debug.LogError("[REALMAP] no scene at " + ScenePath);
                EditorApplication.Exit(1);
                return;
            }
            // The capture stages before this one leave the built-in pipeline behind, which draws every
            // URP material magenta. Put the project's own pipeline back first, as the other stages do.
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

            // Quality first. The project is created fresh in the pipeline, so the quality level is
            // whatever Unity ships as default - and at the default level the shadows are off and the
            // shadow distance is short, which is why the station came out as flat grey paving with no
            // shadow under the train at all. This is the same trap the farm frames fell into.
            int top = QualitySettings.names.Length - 1;
            QualitySettings.SetQualityLevel(top, true);
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowDistance = 180f;
            QualitySettings.shadowCascades = 2;
            QualitySettings.shadowResolution = ShadowResolution.High;
            QualitySettings.antiAliasing = 4;
            Debug.Log("[REALMAP] quality " + QualitySettings.names[QualitySettings.GetQualityLevel()]
                      + " (" + QualitySettings.GetQualityLevel() + " of " + top + "), shadows "
                      + QualitySettings.shadows + ", shadow distance " + QualitySettings.shadowDistance
                      + ", cascades " + QualitySettings.shadowCascades);

            var rig = Camera.main;
            if (rig == null)
                foreach (var candidate in UnityEngine.Object.FindObjectsOfType<Camera>()) { rig = candidate; break; }
            var cameras = UnityEngine.Object.FindObjectOfType<TrainCameras>();
            var drive = UnityEngine.Object.FindObjectOfType<TrainDrive>();
            if (rig == null || cameras == null || drive == null)
            {
                Debug.LogError("[REALMAP] the scene needs a camera, a train camera rig and a drive");
                EditorApplication.Exit(1);
                return;
            }
            if (cameras.drive == null) cameras.drive = drive;
            if (cameras.cam == null) cameras.cam = rig;

            // The consist starts 270 m along the line, which is out in the throat past the platforms.
            // For an overview of the station it has to be standing in it, so it is placed at the
            // middle of the platform roads, where the real station's roads run from z 22 to z 144.
            drive.PlaceAt(96f);

            var consist = drive.consist;
            var forward = consist.forward; forward.y = 0f; forward.Normalize();
            var across = Vector3.Cross(Vector3.up, forward).normalized;

            // More trains, standing on the station's own roads. The seven road centrelines are in the
            // station's README: -38.60, -23.35, -10.85, -6.25, +6.25, +10.85, +23.35. The consist
            // stands on +6.25, so copies go on the neighbouring roads, each a little further along so
            // they do not line up like a row of books. Copies only: nothing in the scene changes.
            var trains = new System.Collections.Generic.List<Transform> { consist };
            // The outside roads, not the ones under the trainshed: from any camera above the roof,
            // a train standing inside the shed is a train nobody can see.
            float[] roadX = { -23.35f, -38.60f, 23.35f };
            float[] along = { 12f, -26f, 34f };
            for (int i = 0; i < roadX.Length; i++)
            {
                var copy = UnityEngine.Object.Instantiate(consist.gameObject);
                copy.name = "standing train " + (i + 1);
                float shift = roadX[i] - consist.position.x;
                copy.transform.position = consist.position + across * shift + forward * along[i];
                copy.transform.rotation = consist.rotation;
                trains.Add(copy.transform);
            }
            Debug.Log("[REALMAP] trains standing: " + trains.Count + ", consist at " + consist.position.ToString("F1"));

            // From the throat end, looking back into the station along the platform roads: the shed's
            // open end faces this way, so the sight line passes under the roof and the trains stand in
            // it. The first attempt looked down at 58 m and all it showed was the roof.
            // On the station's own axis, not off to the east: from the side the shed's wall hides every
            // train inside it, and the labels end up hanging in the air with nothing under them. The
            // shed's open end faces +z, so the camera stands there and looks back down the roads.
            var lookAt = new Vector3(0f, 8f, 100f);
            var camPos = new Vector3(10f, 21f, 204f);
            rig.transform.position = camPos;
            rig.transform.rotation = Quaternion.LookRotation((lookAt - camPos).normalized, Vector3.up);
            rig.fieldOfView = 42f;

            // The sky panorama's lower half is brown ground, and with the environment as the ambient
            // source that brown lights the whole scene: the frame came back a sepia wash. The skybox
            // stays for the reflections; the ambient is set by hand instead.
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.58f, 0.65f, 0.75f);
            RenderSettings.ambientEquatorColor = new Color(0.52f, 0.50f, 0.46f);
            RenderSettings.ambientGroundColor = new Color(0.30f, 0.28f, 0.24f);
            RenderSettings.ambientIntensity = 2.0f;
            RenderSettings.fog = false;
            DynamicGI.UpdateEnvironment();

            // A trainshed is a roofed box: the sun never reaches the platforms, and ambient light alone
            // leaves the trains as black shapes on black decks. A real shed is lit from its own lamps,
            // so it gets a run of them down the middle of the roof. No shadows: these are fill.
            for (int i = 0; i < 5; i++)
            {
                var lampGo = new GameObject("shed lamp " + i);
                lampGo.transform.position = new Vector3(0f, 13f, 34f + i * 28f);
                var lamp = lampGo.AddComponent<Light>();
                lamp.type = LightType.Point;
                lamp.range = 52f;
                lamp.intensity = 5f;
                lamp.color = new Color(1f, 0.94f, 0.84f);
                lamp.shadows = LightShadows.None;
            }
            Debug.Log("[REALMAP] shed lamps 5, ambient " + RenderSettings.ambientIntensity.ToString("F2"));

            // The station itself was reading almost black: one directional light at 1.35 with a hand-set
            // ambient is dimmer than the environment-driven ambient it replaced.
            foreach (var light in UnityEngine.Object.FindObjectsOfType<Light>())
            {
                if (light.type != LightType.Directional) continue;
                light.intensity = 2.0f;
                light.color = new Color(1f, 0.95f, 0.88f);
                light.shadows = LightShadows.Soft;
                RenderSettings.sun = light;
                break;
            }
            Debug.Log("[REALMAP] chainage " + drive.Chainage.ToString("F0") + " m on the OSM running line, camera at "
                      + camPos.ToString("F1"));

            Directory.CreateDirectory("renders");

            var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            rt.Create();
            var previous = rig.targetTexture;
            rig.targetTexture = rt;
            rig.Render();

            RenderTexture.active = rt;
            var frame = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            frame.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            frame.Apply();

            // Where each train is in the frame. This has to be asked while the frame is still the
            // camera's target, or the answer comes back in screen pixels and every label lands in
            // the wrong place.
            var labelAt = new Vector3[trains.Count];
            for (int i = 0; i < trains.Count; i++)
                labelAt[i] = rig.WorldToScreenPoint(trains[i].position + Vector3.up * 3.6f);

            RenderTexture.active = null;
            rig.targetTexture = previous;

            var overlay = LoadReadable(OverlayPath);
            int covered = 0;
            if (overlay == null)
            {
                Debug.LogWarning("[REALMAP] no overlay at " + OverlayPath + "; writing the frame without it");
            }
            else
            {
                covered = Composite(frame, overlay);
            }
            // one label per train, sitting just above it
            for (int i = 0; i < LabelPaths.Length && i < labelAt.Length; i++)
            {
                var label = LoadReadable(LabelPaths[i]);
                if (label == null) continue;
                if (labelAt[i].z <= 0f) continue;
                int lx = Mathf.RoundToInt(labelAt[i].x) - label.width / 2;
                int ly = Mathf.RoundToInt(labelAt[i].y) + 8;
                Blit(frame, label, lx, ly);
                UnityEngine.Object.DestroyImmediate(label);
            }

            frame.Apply();
            File.WriteAllBytes("renders/real_map_station.png", frame.EncodeToPNG());

            var pixels = frame.GetPixels();
            int magenta = 0, clipped = 0;
            for (int i = 0; i < pixels.Length; i++)
            {
                var px = pixels[i];
                if (px.r > 0.75f && px.g < 0.25f && px.b > 0.75f) magenta++;
                if (px.r > 0.97f && px.g > 0.97f && px.b > 0.97f) clipped++;
            }
            Debug.Log("[REALMAP] wrote renders/real_map_station.png: magenta "
                      + ((float)magenta / pixels.Length * 100f).ToString("F1") + "%, clipped "
                      + ((float)clipped / pixels.Length * 100f).ToString("F1") + "%, overlay pixels " + covered);

            UnityEngine.Object.DestroyImmediate(frame);
            UnityEngine.Object.DestroyImmediate(rt);
            if (overlay != null) UnityEngine.Object.DestroyImmediate(overlay);
        }
        catch (System.Exception e)
        {
            Debug.LogError("[REALMAP] threw: " + e);
            exit = 1;
        }
        EditorApplication.Exit(exit);
    }

    // The overlay is a PNG in the project, so it has to be imported readable before its pixels can be
    // read at all. A texture imported for display throws on GetPixels32.
    static Texture2D LoadReadable(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            Debug.LogWarning("[REALMAP] no importer for " + path);
            return null;
        }
        // The overlay has to arrive at exactly the frame's size. Unity's default import scales a
        // 1280x720 image down to the nearest power of two, which came out 1024x512 and refused to
        // composite at all.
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
            Debug.Log("[REALMAP] imported " + path + " readable, unscaled, no mipmaps");
        }
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (texture != null)
            Debug.Log("[REALMAP] overlay is " + texture.width + "x" + texture.height
                      + ", frame is " + Width + "x" + Height);
        return texture;
    }

    // A small sprite over the frame at a pixel position, alpha blended, clipped at the edges.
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

    // Alpha over the frame, pixel for pixel: both are the same size, so the overlay lands where it was
    // drawn and nothing has to be scaled or sampled.
    static int Composite(Texture2D frame, Texture2D overlay)
    {
        var top = overlay.GetPixels32();
        var bottom = frame.GetPixels32();
        if (top.Length != bottom.Length)
        {
            Debug.LogWarning("[REALMAP] overlay is " + overlay.width + "x" + overlay.height
                             + " and the frame is " + frame.width + "x" + frame.height + "; not compositing");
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
}
