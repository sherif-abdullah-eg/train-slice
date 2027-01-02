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

            // The consist starts at the station, which is where this frame wants it: the platform
            // view looks along the train from the platform it is standing at.
            cameras.view = 0;
            cameras.Place();
            Debug.Log("[REALMAP] chainage " + drive.Chainage.ToString("F0") + " m on the OSM running line, view "
                      + cameras.ViewName + ", camera at " + rig.transform.position.ToString("F1"));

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
        if (!importer.isReadable)
        {
            importer.isReadable = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
            Debug.Log("[REALMAP] imported " + path + " readable");
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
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
