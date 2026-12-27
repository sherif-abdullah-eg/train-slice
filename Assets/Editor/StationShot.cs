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

            // The three views the camera button cycles, plus the same platform view pulled back,
            // chosen from Blender previews rather than guessed.
            var views = new[]
            {
                // The platform view was 14 m ahead of the locomotive's nose and 8.5 m to the
                // side, which put the whole train outside the frame: the still showed the
                // station and empty rails. Backed off to a front three-quarter, the framing his
                // own reference frame uses, so the locomotive and the coaches behind it are in
                // shot with the station beyond them.
                new object[] { "platform", centre + new Vector3(15f, 5.2f, 44f), centre + new Vector3(0f, 2.4f, 4f) },
                new object[] { "cab", centre + new Vector3(0f, 3.6f, 12.2f), centre + new Vector3(0f, 2.2f, 70f) },
                new object[] { "behind", centre + new Vector3(0f, 13f, -330f), centre + Vector3.up * 2.5f },
                // Alongside a coach, close and low: the bogies and the eight wheels are what he
                // judges the running gear by, and no other view shows them.
                new object[] { "coach_side", centre + new Vector3(9f, 1.9f, -60f), centre + new Vector3(0f, 1.3f, -62f) },
                new object[] { "three_quarter", centre + new Vector3(20f, 6f, 40f), centre + new Vector3(0f, 2.5f, -40f) },
            };

            Directory.CreateDirectory("renders");
            int failed = 0;
            foreach (var v in views)
            {
                string name = (string)v[0];
                Vector3 from = (Vector3)v[1];
                Vector3 at = (Vector3)v[2];
                rig.transform.position = from;
                rig.transform.rotation = Quaternion.LookRotation((at - from).normalized, Vector3.up);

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

            if (failed == views.Length)
            {
                Debug.LogError("[SHOT] FAIL: every view is magenta or blown out");
                exit = 1;
            }
            else
            {
                Debug.Log("[SHOT] PASS: " + (views.Length - failed) + " of " + views.Length + " views render properly");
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
