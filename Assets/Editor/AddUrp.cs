using System;
using System.Threading;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

// Installs URP. This file deliberately uses no UnityEngine.Rendering.Universal types:
// they do not exist until the package is resolved, and referencing them here would stop
// the whole editor assembly from compiling and block the install itself.
public static class AddUrp
{
    const string UrpPackage = "com.unity.render-pipelines.universal";

    public static void Run()
    {
        try
        {
            AddRequest request = Client.Add(UrpPackage);
            while (!request.IsCompleted) Thread.Sleep(500);

            if (request.Status == StatusCode.Success)
                Debug.Log("[SETUP] URP resolved: " + request.Result.packageId + " version " + request.Result.version);
            else
                Debug.LogError("[SETUP] URP add failed: " + request.Error.message);
        }
        catch (Exception e)
        {
            Debug.LogError("[SETUP] URP add threw: " + e);
        }

        EditorApplication.Exit(0);
    }
}
