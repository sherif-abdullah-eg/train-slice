using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Makes the player build carry the shaders the scene actually uses.
//
// The phone showed flat magenta, which is Unity's missing-shader colour: the scene loaded and
// every material drew with nothing behind it. Two things have to be true for a URP build, and
// this pass makes both true and then says so in the log:
//   1. the URP pipeline asset is the render pipeline for the player, on every quality level;
//   2. the shaders the materials use are in the build, either because a scene material
//      references them or because they are listed as always included. Relying on the first is
//      what failed, so they are listed.
public static class PlayerShaders
{
    const string PipelinePath = "Assets/Settings/URP-Pipeline.asset";

    static readonly string[] Shaders =
    {
        "Universal Render Pipeline/Lit",
        "Universal Render Pipeline/Simple Lit",
        "Universal Render Pipeline/Unlit",
        "Universal Render Pipeline/Baked Lit",
        "Universal Render Pipeline/Particles/Lit",
        "Universal Render Pipeline/Particles/Unlit",
        "Universal Render Pipeline/Terrain/Lit",
        "Universal Render Pipeline/Decal",
        "Skybox/Procedural",
        "Skybox/Cubemap",
        "Sprites/Default",
        "UI/Default",
        "Hidden/Universal Render Pipeline/FallbackError",
    };

    public static void Run()
    {
        int exit = 0;
        try
        {
            var pipeline = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(PipelinePath);
            if (pipeline == null)
            {
                Debug.LogError("[SHADERS] no pipeline asset at " + PipelinePath);
                exit = 1;
            }
            else
            {
                GraphicsSettings.defaultRenderPipeline = pipeline;
                int levels = QualitySettings.names.Length;
                int current = QualitySettings.GetQualityLevel();
                for (int i = 0; i < levels; i++)
                {
                    QualitySettings.SetQualityLevel(i, false);
                    QualitySettings.renderPipeline = pipeline;
                }
                QualitySettings.SetQualityLevel(current, false);
                Debug.Log("[SHADERS] pipeline assigned to graphics settings and " + levels + " quality levels: " + pipeline.name);
            }

            // Always included shaders live in ProjectSettings/GraphicsSettings.asset.
            var settings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (settings == null || settings.Length == 0)
            {
                Debug.LogError("[SHADERS] could not open GraphicsSettings.asset");
                exit = 1;
            }
            else
            {
                var so = new SerializedObject(settings[0]);
                var list = so.FindProperty("m_AlwaysIncludedShaders");
                if (list == null)
                {
                    Debug.LogError("[SHADERS] no m_AlwaysIncludedShaders in GraphicsSettings");
                    exit = 1;
                }
                else
                {
                    int added = 0;
                    foreach (var name in Shaders)
                    {
                        var shader = Shader.Find(name);
                        if (shader == null)
                        {
                            Debug.LogWarning("[SHADERS] shader not found: " + name);
                            continue;
                        }
                        bool present = false;
                        for (int i = 0; i < list.arraySize; i++)
                            if (list.GetArrayElementAtIndex(i).objectReferenceValue == shader) { present = true; break; }
                        if (present) continue;
                        list.InsertArrayElementAtIndex(list.arraySize);
                        list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = shader;
                        added++;
                    }
                    so.ApplyModifiedProperties();
                    AssetDatabase.SaveAssets();
                    Debug.Log("[SHADERS] always included: " + list.arraySize + " shaders (" + added + " added now)");
                }
            }

            // What the scene's materials are actually using, so a mismatch shows up here rather
            // than on his phone.
            var used = new System.Collections.Generic.HashSet<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets" }))
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (mat != null && mat.shader != null) used.Add(mat.shader.name);
            }
            Debug.Log("[SHADERS] shaders used by materials in the project: " + string.Join(", ", new System.Collections.Generic.List<string>(used).ToArray()));
        }
        catch (System.Exception e)
        {
            Debug.LogError("[SHADERS] threw: " + e);
            exit = 1;
        }
        EditorApplication.Exit(exit);
    }
}
