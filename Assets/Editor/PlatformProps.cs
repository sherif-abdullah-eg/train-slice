using UnityEditor;
using UnityEngine;

public static class PlatformProps
{
    const string Root = "Assets/ThirdParty/PolyHaven/painted_wooden_bench/";
    const string Prefix = "painted_wooden_bench";
    static GameObject bench;
    static Material benchMaterial;

    public static void PrepareBench()
    {
        var path = Root + Prefix + "_1k.fbx";
        bench = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (bench == null) throw new System.InvalidOperationException("Could not import CC0 bench: " + path);
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) throw new System.InvalidOperationException("Cannot bind bench material without URP Lit");
        var normalPath = Root + "textures/" + Prefix + "_nor_gl_1k.exr";
        var importer = AssetImporter.GetAtPath(normalPath) as TextureImporter;
        if (importer != null && importer.textureType != TextureImporterType.NormalMap)
        {
            importer.textureType = TextureImporterType.NormalMap;
            importer.SaveAndReimport();
        }
        var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "textures/" + Prefix + "_diff_1k.jpg");
        var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
        if (albedo == null || normal == null) throw new System.InvalidOperationException("Missing CC0 bench map");
        var matPath = Root + "PlatformBench.mat";
        benchMaterial = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (benchMaterial == null)
        {
            benchMaterial = new Material(shader);
            AssetDatabase.CreateAsset(benchMaterial, matPath);
        }
        benchMaterial.SetTexture("_BaseMap", albedo);
        benchMaterial.SetTexture("_BumpMap", normal);
        benchMaterial.EnableKeyword("_NORMALMAP");
        benchMaterial.SetFloat("_Smoothness", 0.24f);
        EditorUtility.SetDirty(benchMaterial);
        AssetDatabase.SaveAssets();
    }

    public static void PlaceBench(Transform parent, float x, float z, bool reverse)
    {
        var anchor = new GameObject("Painted wooden bench");
        anchor.transform.SetParent(parent, false);
        // Place scales and pivots from imported mesh bounds, not the authoring units.
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(bench);
        instance.transform.SetParent(anchor.transform, false);
        var parts = instance.GetComponentsInChildren<Renderer>();
        if (parts.Length == 0) throw new System.InvalidOperationException("CC0 bench has no renderers");
        var bounds = parts[0].bounds;
        foreach (var part in parts)
        {
            bounds.Encapsulate(part.bounds);
            var mats = part.sharedMaterials;
            for (int k = 0; k < mats.Length; k++) mats[k] = benchMaterial;
            part.sharedMaterials = mats;
        }
        bool longX = bounds.size.x >= bounds.size.z;
        float uniform = 1.75f / Mathf.Max(bounds.size.x, bounds.size.z);
        if (float.IsNaN(uniform) || float.IsInfinity(uniform) || uniform <= 0f) throw new System.InvalidOperationException("Invalid CC0 bench bounds");
        instance.transform.localScale *= uniform;
        instance.transform.localPosition -= uniform * new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        // Long axis follows the platform, keeping the bench away from the track edges.
        anchor.transform.localRotation = Quaternion.Euler(0f, (longX ? 90f : 0f) + (reverse ? 180f : 0f), 0f);
        anchor.transform.localPosition = new Vector3(x, 1.24f, z);
    }
}
