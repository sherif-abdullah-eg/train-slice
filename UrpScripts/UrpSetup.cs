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
            // Shadows are the difference between a place and a drawing, and they were not reaching the
            // frame at all. Set by name rather than by type, because a property that is missing in this
            // URP version would be a compile error in the one stage that has to succeed for the whole
            // build to have a pipeline at all. The log says which of them existed.
            SetProp(pipelineAsset, "supportsMainLightShadows", true);
            SetProp(pipelineAsset, "mainLightShadowmapResolution", 2048);
            SetProp(pipelineAsset, "supportsSoftShadows", true);
            SetProp(pipelineAsset, "supportsAdditionalLightShadows", true);
            SetProp(pipelineAsset, "shadowCascadeCount", 2);
            SetProp(pipelineAsset, "shadowDepthBias", 1.0f);
            SetProp(pipelineAsset, "shadowNormalBias", 1.0f);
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

    static void SetProp(object target, string name, object value)
    {
        var type = target.GetType();
        var prop = type.GetProperty(name, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
        if (prop == null || !prop.CanWrite)
        {
            Debug.LogWarning("[SETUP] this URP has no writable " + name);
            return;
        }
        prop.SetValue(target, value);
        Debug.Log("[SETUP] URP " + name + " = " + prop.GetValue(target));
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
