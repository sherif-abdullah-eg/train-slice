using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Renders the game scene with the game's own materials and the URP pipeline, from four
// candidate viewpoints, and judges each frame: magenta means the shaders are missing, and a
// frame that is mostly pure white means the tonemapper is not running. Four views are rendered
// because choosing a camera by guessing costs a twenty-minute build each time.
public static class StationShot
{
    const string ScenePath = "Assets/Scenes/Alexandria.unity";
    const int Width = 960;
    const int Height = 540;

    public static void Run()
    {
        int exit = 0;
        try
        {
            if (!File.Exists(ScenePath))
            {
                Debug.LogError("[SHOT] no scene at " + ScenePath);
                EditorApplication.Exit(1);
                return;
            }
            // The frame capture stage before this one renders on the built-in pipeline and writes
            // the pipeline setting as null, which makes every URP material in this stage magenta.
            // Put the project's own pipeline back before anything is drawn.
            if (UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline == null)
            {
                var urp = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.RenderPipelineAsset>(
                    "Assets/Settings/URP-Pipeline.asset");
                if (urp != null)
                {
                    UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline = urp;
                    QualitySettings.renderPipeline = urp;
                    Debug.Log("[SHOT] URP pipeline was missing; restored " + urp.name);
                }
                else Debug.LogWarning("[SHOT] URP pipeline missing and no asset to restore it from");
            }

            EditorSceneManager.OpenScene(ScenePath);

            var rig = Camera.main;
            if (rig == null)
            {
                foreach (var candidate in UnityEngine.Object.FindObjectsOfType<Camera>()) { rig = candidate; break; }
            }
            if (rig == null)
            {
                Debug.LogError("[SHOT] the scene has no camera");
                EditorApplication.Exit(1);
                return;
            }

            var consist = GameObject.Find("Consist");
            Vector3 centre = consist != null ? consist.transform.position : Vector3.zero;
            Debug.Log("[SHOT] consist at " + centre.ToString("F1") + ", camera " + rig.name);

            // The frame is taken with the game's own camera code: the same component, the same
            // placement method the player's camera button drives. A second copy of the numbers
            // here is what let a still show an empty station while the train stood in front of it.
            var trainCameras = UnityEngine.Object.FindObjectOfType<TrainCameras>();
            if (trainCameras == null)
            {
                Debug.LogError("[SHOT] the scene has no train camera rig");
                EditorApplication.Exit(1);
                return;
            }
            if (trainCameras.drive == null) trainCameras.drive = UnityEngine.Object.FindObjectOfType<TrainDrive>();
            if (trainCameras.cam == null) trainCameras.cam = rig;
            if (trainCameras.drive == null || trainCameras.drive.consist == null)
            {
                Debug.LogError("[SHOT] the camera rig has no consist to look at: the frames would all be the same empty view");
                EditorApplication.Exit(1);
                return;
            }
            int viewCount = 4;

            Directory.CreateDirectory("renders");
            int failed = 0;
            for (int vi = 0; vi < viewCount; vi++)
            {
                trainCameras.view = vi;
                trainCameras.Place();
                string name = trainCameras.ViewName;
                var viewport = rig.WorldToViewportPoint(centre + Vector3.up * 2f);
                Debug.Log("[SHOT] view " + name + ": camera at " + rig.transform.position.ToString("F1")
                          + " looking " + rig.transform.forward.ToString("F2")
                          + ", consist centre projects to (" + viewport.x.ToString("F2") + ", "
                          + viewport.y.ToString("F2") + ", z " + viewport.z.ToString("F1") + ")"
                          + (viewport.z > 0 && viewport.x > 0 && viewport.x < 1 && viewport.y > 0 && viewport.y < 1
                             ? " INSIDE the frame" : " OUTSIDE the frame"));

                var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                rt.Create();
                var previous = rig.targetTexture;
                rig.targetTexture = rt;
                rig.Render();

                RenderTexture.active = rt;
                var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                rig.targetTexture = previous;

                File.WriteAllBytes("renders/station_" + name + ".png", tex.EncodeToPNG());

                var pixels = tex.GetPixels();
                int magenta = 0, clipped = 0;
                for (int i = 0; i < pixels.Length; i++)
                {
                    var px = pixels[i];
                    if (px.r > 0.75f && px.g < 0.25f && px.b > 0.75f) magenta++;
                    if (px.r > 0.97f && px.g > 0.97f && px.b > 0.97f) clipped++;
                }
                float m = (float)magenta / pixels.Length;
                float cl = (float)clipped / pixels.Length;
                bool ok = m <= 0.02f && cl <= 0.25f;
                if (!ok) failed++;
                Debug.Log("[SHOT] " + name + ": magenta " + (m * 100f).ToString("F1") + "%, clipped "
                          + (cl * 100f).ToString("F1") + "%, " + (ok ? "PASS" : "FAIL"));

                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(tex);
            }

            if (failed == viewCount)
            {
                Debug.LogError("[SHOT] FAIL: every view is magenta or blown out");
                exit = 1;
            }
            else
            {
                Debug.Log("[SHOT] PASS: " + (viewCount - failed) + " of " + viewCount + " views render properly");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError("[SHOT] threw: " + e);
            exit = 1;
        }
        EditorApplication.Exit(exit);
    }
}
