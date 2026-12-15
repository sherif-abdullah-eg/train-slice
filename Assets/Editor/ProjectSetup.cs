using System;
using System.Threading;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Run once after the project is created: installs URP and assigns a pipeline asset.
public static class ProjectSetup
{
    const string UrpPackage = "com.unity.render-pipelines.universal";
    const string SettingsDir = "Assets/Settings";

    public static void AddUrp()
    {
        try
        {
            AddRequest request = Client.Add(UrpPackage);
            while (!request.IsCompleted) Thread.Sleep(500);

            if (request.Status == StatusCode.Success)
                Debug.Log("[SETUP] URP package resolved: " + request.Result.packageId + " version " + request.Result.version);
            else
                Debug.LogError("[SETUP] URP package add failed: " + request.Error.message);
        }
        catch (Exception e)
        {
            Debug.LogError("[SETUP] URP package add threw: " + e);
        }

        EditorApplication.Exit(0);
    }

    public static void CreateUrpAsset()
    {
        try
        {
            System.IO.Directory.CreateDirectory(SettingsDir);

            var rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(rendererData, SettingsDir + "/URP-Renderer.asset");

            var pipelineAsset = UniversalRenderPipelineAsset.Create(rendererData);
            AssetDatabase.CreateAsset(pipelineAsset, SettingsDir + "/URP-Pipeline.asset");

            GraphicsSettings.defaultRenderPipeline = pipelineAsset;
            QualitySettings.renderPipeline = pipelineAsset;
            AssetDatabase.SaveAssets();

            Debug.Log("[SETUP] URP pipeline asset created and assigned");
        }
        catch (Exception e)
        {
            Debug.LogError("[SETUP] URP asset creation failed, continuing on built-in pipeline: " + e);
        }

        EditorApplication.Exit(0);
    }
}
