using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Renders one frame of the game scene with the game's own materials and the URP pipeline, then
// counts magenta. Flat magenta is Unity's missing-shader colour, so a frame that comes out
// magenta is the fault the phone showed, and this catches it before a build is shipped rather
// than after he has downloaded it.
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

            // Frame the train the way the game's platform view does, so the proof frame shows
            // what he will see rather than an empty platform.
            var consist = GameObject.Find("Consist");
            if (consist != null)
            {
                var p = consist.transform.position;
                var view = p + new Vector3(34f, 7.5f, -16f);
                var aim = p + Vector3.up * 1.5f;
                var rig = Camera.main;
                if (rig != null)
                {
                    rig.transform.position = view;
                    rig.transform.rotation = Quaternion.LookRotation((aim - view).normalized, Vector3.up);
                    Debug.Log("[SHOT] framed the consist at " + p.ToString("F1") + " from " + view.ToString("F1"));
                }
            }

            var cam = Camera.main;
            if (cam == null)
            {
                foreach (var c in UnityEngine.Object.FindObjectsOfType<Camera>()) { cam = c; break; }
            }
            if (cam == null)
            {
                Debug.LogError("[SHOT] the scene has no camera");
                EditorApplication.Exit(1);
                return;
            }

            // Same anti-aliasing the player asks for, so the frame matches what he will see.
            var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            rt.Create();
            var previous = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = previous;

            Directory.CreateDirectory("renders");
            File.WriteAllBytes("renders/station_urp.png", tex.EncodeToPNG());

            var pixels = tex.GetPixels();
            int magenta = 0;
            for (int i = 0; i < pixels.Length; i++)
            {
                var p = pixels[i];
                if (p.r > 0.75f && p.g < 0.25f && p.b > 0.75f) magenta++;
            }
            float fraction = pixels.Length > 0 ? (float)magenta / pixels.Length : 1f;
            Debug.Log("[SHOT] rendered " + Width + "x" + Height + " from " + cam.name
                      + ", magenta " + (fraction * 100f).ToString("F1") + "% (" + magenta + " pixels), shader of the first material "
                      + DescribeFirstMaterial());

            int clipped = 0;
            for (int i = 0; i < pixels.Length; i++)
            {
                var p = pixels[i];
                if (p.r > 0.97f && p.g > 0.97f && p.b > 0.97f) clipped++;
            }
            float clipFraction = pixels.Length > 0 ? (float)clipped / pixels.Length : 1f;
            Debug.Log("[SHOT] clipped to white " + (clipFraction * 100f).ToString("F1") + "%");

            if (fraction > 0.02f)
            {
                Debug.LogError("[SHOT] FAIL: the frame is magenta, the shaders are not in the build");
                exit = 1;
            }
            else if (clipFraction > 0.25f)
            {
                Debug.LogError("[SHOT] FAIL: the frame is blown out, more than a quarter of it is pure white");
                exit = 1;
            }
            else
            {
                Debug.Log("[SHOT] PASS: the scene renders with its own materials, not the missing-shader colour");
            }
            UnityEngine.Object.DestroyImmediate(rt);
        }
        catch (System.Exception e)
        {
            Debug.LogError("[SHOT] threw: " + e);
            exit = 1;
        }
        EditorApplication.Exit(exit);
    }

    static string DescribeFirstMaterial()
    {
        foreach (var r in UnityEngine.Object.FindObjectsOfType<Renderer>())
        {
            var m = r.sharedMaterial;
            if (m != null && m.shader != null) return r.gameObject.name + " -> " + m.shader.name;
        }
        return "none found";
    }
}
