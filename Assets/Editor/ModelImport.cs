using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Import path for user-supplied 3D models (GLB / GLTF / FBX).
// Drop files into Assets/Models and run:
//   Unity -batchmode -quit -projectPath <p> -executeMethod ModelImport.ImportAll
// Each model is imported, its material set to keep imported textures, and placed in the
// Main scene in a row so it can be inspected on the phone.
public static class ModelImport
{
    const string ModelsDir = "Assets/Models";
    static readonly string[] Extensions = { ".glb", ".gltf", ".fbx", ".obj" };

    public static void ImportAll()
    {
        int exitCode = 0;
        try
        {
            Directory.CreateDirectory(ModelsDir);
            var paths = new List<string>();
            foreach (string file in Directory.GetFiles(ModelsDir, "*.*", SearchOption.AllDirectories))
            {
                string ext = Path.GetExtension(file).ToLowerInvariant();
                if (Array.IndexOf(Extensions, ext) >= 0) paths.Add(file.Replace('\\', '/'));
            }

            if (paths.Count == 0)
            {
                Debug.Log("[MODELS] no models found in " + ModelsDir);
                EditorApplication.Exit(0);
                return;
            }

            foreach (string path in paths)
            {
                AssetImporter importer = AssetImporter.GetAtPath(path);
                if (importer is ModelImporter modelImporter)
                {
                    modelImporter.globalScale = 1f;
                    modelImporter.importCameras = false;
                    modelImporter.importLights = false;
                    modelImporter.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                    modelImporter.SaveAndReimport();
                    Debug.Log("[MODELS] imported " + path);
                }
            }

            if (File.Exists("Assets/Scenes/Main.unity"))
            {
                var scene = EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
                float x = -6f;
                foreach (string path in paths)
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (prefab == null) continue;
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                    instance.name = Path.GetFileNameWithoutExtension(path);
                    instance.transform.position = new Vector3(x, 0f, 4f);
                    x += 6f;
                    Debug.Log("[MODELS] placed " + instance.name + " at " + instance.transform.position);
                }
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            AssetDatabase.SaveAssets();
        }
        catch (Exception e)
        {
            Debug.LogError("[MODELS] import threw: " + e);
            exitCode = 1;
        }

        EditorApplication.Exit(exitCode);
    }
}
