using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Creates and assigns a URP pipeline asset with 4x MSAA and HDR, the baseline for a
// realistic mobile look. Copied into the project only after URP is installed.
public static class UrpSetup
{
    const string SettingsDir = "Assets/Settings";

    public static void CreateUrpAsset()
    {
        int exitCode = 0;
        try
        {
            System.IO.Directory.CreateDirectory(SettingsDir);

            var rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(rendererData, SettingsDir + "/URP-Renderer.asset");

            var pipelineAsset = UniversalRenderPipelineAsset.Create(rendererData);
            pipelineAsset.msaaSampleCount = 4;
            pipelineAsset.supportsHDR = true;
            pipelineAsset.renderScale = 1f;
            pipelineAsset.shadowDistance = 220f;
            pipelineAsset.maxAdditionalLightsCount = 8;
            AssetDatabase.CreateAsset(pipelineAsset, SettingsDir + "/URP-Pipeline.asset");

            PlayerSettings.colorSpace = ColorSpace.Linear;
            GraphicsSettings.defaultRenderPipeline = pipelineAsset;
            QualitySettings.renderPipeline = pipelineAsset;
            AssetDatabase.SaveAssets();

            Debug.Log("[SETUP] URP pipeline asset created: MSAA " + pipelineAsset.msaaSampleCount + ", HDR " + pipelineAsset.supportsHDR);
        }
        catch (Exception e)
        {
            Debug.LogError("[SETUP] URP asset creation failed: " + e);
            exitCode = 1;
        }

        EditorApplication.Exit(exitCode);
    }

    // Puts the URP pipeline back after a stage that ran on the built-in pipeline. The capture
    // stage sets GraphicsSettings.defaultRenderPipeline and QualitySettings.renderPipeline to null
    // so it can render with Standard materials, and the editor writes those project settings on
    // quit. Everything after it then renders with no pipeline at all: URP shaders come out magenta
    // while the skybox, which is built in, still looks right. This is the undo for that.
    public static void Restore()
    {
        int exitCode = 0;
        try
        {
            var asset = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(SettingsDir + "/URP-Pipeline.asset");
            if (asset == null)
            {
                Debug.LogError("[SETUP] no URP pipeline asset at " + SettingsDir + "/URP-Pipeline.asset");
                exitCode = 1;
            }
            else
            {
                GraphicsSettings.defaultRenderPipeline = asset;
                QualitySettings.renderPipeline = asset;
                AssetDatabase.SaveAssets();
                Debug.Log("[SETUP] URP pipeline restored: " + asset.name
                          + ", default " + (GraphicsSettings.defaultRenderPipeline == null ? "NULL" : "set")
                          + ", quality " + (QualitySettings.renderPipeline == null ? "NULL" : "set"));
            }
        }
        catch (Exception e)
        {
            Debug.LogError("[SETUP] URP restore failed: " + e);
            exitCode = 1;
        }

        EditorApplication.Exit(exitCode);
    }
}
