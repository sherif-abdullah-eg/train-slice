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
    const string OverlayPath = "Assets/Textures/ui/realmap_overlay.png";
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

            // The consist starts at the station, which is where this frame wants it. The camera is
            // placed here rather than taken from the rig's platform view: that view sits three hundred
            // metres back and the train came out as a black speck in the middle of a grey apron.
            // Three quarters on, from the sun side, with the trainshed behind the locomotive.
            var consist = drive.consist;
            var forward = consist.forward; forward.y = 0f; forward.Normalize();
            var across = Vector3.Cross(Vector3.up, forward).normalized;
            var sunward = Vector3.zero;
            if (RenderSettings.sun != null)
            {
                sunward = -RenderSettings.sun.transform.forward;
                sunward.y = 0f;
                if (sunward.sqrMagnitude > 0.001f) sunward.Normalize();
            }
            // Aimed a little high, at the locomotive's cab, so the trainshed roof is in the frame
            // rather than cut off at the top edge.
            var lookAt = consist.position + Vector3.up * 6.2f;
            var camPos = consist.position + forward * 27f + across * 17f + sunward * 9f + Vector3.up * 10.5f;
            rig.transform.position = camPos;
            rig.transform.rotation = Quaternion.LookRotation((lookAt - camPos).normalized, Vector3.up);
            rig.fieldOfView = 45f;
            Debug.Log("[REALMAP] chainage " + drive.Chainage.ToString("F0") + " m on the OSM running line, consist at "
                      + consist.position.ToString("F1") + ", camera at " + camPos.ToString("F1"));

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
