using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Renders PNG frames from the Main scene without a phone.
// Runs under a virtual display: xvfb-run -a Unity -batchmode -executeMethod RenderShots.RenderAll -force-glcore
public static class RenderShots
{
    const int Width = 1280;
    const int Height = 720;
    const string OutDir = "renders";

    public static void RenderAll()
    {
        int exitCode = 0;
        try
        {
            if (!File.Exists("Assets/Scenes/Main.unity"))
            {
                Debug.LogError("[RENDER] no scene at Assets/Scenes/Main.unity");
                EditorApplication.Exit(1);
                return;
            }

            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
            Directory.CreateDirectory(OutDir);

            Camera cam = Camera.main;
            if (cam == null)
            {
                Debug.LogError("[RENDER] scene has no MainCamera");
                EditorApplication.Exit(1);
                return;
            }

            var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
            rt.Create();
            cam.targetTexture = rt;

            Vector3[] positions =
            {
                new Vector3(-9.4f, 1.95f, -88f),
                new Vector3(5.2f, 2.3f, -46f),
                new Vector3(0f, 9.5f, -148f)
            };
            Vector3[] targets =
            {
                new Vector3(-2.3f, 3.4f, 45f),
                new Vector3(-6.9f, 3.0f, 25f),
                new Vector3(0f, 11.0f, -98f)
            };

            for (int i = 0; i < positions.Length; i++)
            {
                cam.transform.position = positions[i];
                cam.transform.LookAt(targets[i]);
                RenderOnce(cam, rt);

                RenderTexture.active = rt;
                var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                tex.Apply();
                string file = string.Format("{0}/frame_{1:00}.png", OutDir, i);
                File.WriteAllBytes(file, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                RenderTexture.active = null;
                Debug.Log("[RENDER] wrote " + file + " from " + positions[i]);
            }

            cam.targetTexture = null;
            rt.Release();
            Debug.Log("[RENDER] graphics device: " + SystemInfo.graphicsDeviceType + " / " + SystemInfo.graphicsDeviceName);
        }
        catch (Exception e)
        {
            Debug.LogError("[RENDER] threw: " + e);
            exitCode = 1;
        }

        EditorApplication.Exit(exitCode);
    }

    static void RenderOnce(Camera cam, RenderTexture rt)
    {
        if (GraphicsSettings.defaultRenderPipeline != null)
        {
            var request = new UniversalRenderPipeline.SingleCameraRequest();
            request.destination = rt;
            if (RenderPipeline.SupportsRenderRequest(cam, request))
            {
                RenderPipeline.SubmitRenderRequest(cam, request);
                return;
            }
            Debug.LogWarning("[RENDER] URP does not support SingleCameraRequest on this camera");
        }

        cam.targetTexture = rt;
        cam.Render();
    }
}
