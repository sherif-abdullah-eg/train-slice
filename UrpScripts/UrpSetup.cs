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
            pipelineAsset.additionalLightsRenderingMode = LightRenderingMode.PerPixel;
            pipelineAsset.supportsMainLightShadows = true;
            pipelineAsset.supportsAdditionalLightShadows = false;
            AssetDatabase.CreateAsset(pipelineAsset, SettingsDir + "/URP-Pipeline.asset");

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
}
