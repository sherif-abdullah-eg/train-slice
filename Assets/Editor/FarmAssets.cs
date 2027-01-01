using System.IO;
using UnityEditor;
using UnityEngine;

// Real assets, imported and turned into materials and terrain layers.
//
// Everything the farm is built from that is not geometry lives here: the PBR texture sets, the HDRI
// sky, and the terrain layers painted with them. Each set is a CC0 download, recorded with its
// source and licence in LICENSES.md at the root of the repository, because the repository is public
// while this is being built.
public static class FarmAssets
{
    public const string PbrDir = "Assets/Textures/pbr";
    public const string SkyPath = "Assets/Textures/sky/dawn_field.hdr";

    // Import settings, applied once per texture. The colour map is sRGB; the normal and roughness
    // maps are data and must not be, or every normal on the farm is bent by a gamma curve.
    public static void ImportSettings()
    {
        foreach (var set in new[] { "mud", "drygrass", "cracked" })
        {
            SetTexture(PbrDir + "/" + set + "/Color.jpg", true, false);
            SetTexture(PbrDir + "/" + set + "/NormalGL.jpg", false, true);
            SetTexture(PbrDir + "/" + set + "/Roughness.jpg", false, false);
        }
        var sky = AssetImporter.GetAtPath(SkyPath) as TextureImporter;
        if (sky != null)
        {
            sky.textureShape = TextureImporterShape.Texture2D;
            sky.sRGBTexture = false;
            sky.wrapMode = TextureWrapMode.Clamp;
            sky.mipmapEnabled = true;
            sky.maxTextureSize = 2048;
            sky.textureCompression = TextureImporterCompression.Uncompressed;
            sky.SaveAndReimport();
            Debug.Log("[ASSETS] sky import set: latlong HDRI, linear, clamped");
        }
        else Debug.LogWarning("[ASSETS] no HDRI at " + SkyPath);
    }

    static void SetTexture(string path, bool srgb, bool normal)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) { Debug.LogWarning("[ASSETS] missing " + path); return; }
        importer.sRGBTexture = srgb;
        importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.mipmapEnabled = true;
        importer.maxTextureSize = 1024;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
        importer.SaveAndReimport();
    }

    // A URP Lit material from a PBR set. Roughness becomes smoothness, which is what URP's Lit reads.
    public static Material Material(string set, Vector2 tiling, float smoothnessScale = 1f, Color? tint = null)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var material = new Material(shader) { name = "farm " + set };

        var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(PbrDir + "/" + set + "/Color.jpg");
        var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(PbrDir + "/" + set + "/NormalGL.jpg");
        var rough = AssetDatabase.LoadAssetAtPath<Texture2D>(PbrDir + "/" + set + "/Roughness.jpg");
        if (albedo == null) Debug.LogWarning("[ASSETS] no colour map for " + set);

        if (albedo != null)
        {
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", albedo);
            if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", albedo);
            if (material.HasProperty("_BaseMap")) material.SetTextureScale("_BaseMap", tiling);
        }
        if (normal != null)
        {
            if (material.HasProperty("_BumpMap")) material.SetTexture("_BumpMap", normal);
            if (material.HasProperty("_BumpMap")) material.SetTextureScale("_BumpMap", tiling);
            material.EnableKeyword("_NORMALMAP");
            if (material.HasProperty("_BumpScale")) material.SetFloat("_BumpScale", 1f);
        }
        // URP reads smoothness from the alpha of the metallic map, or from the slider when there is
        // none. A roughness map is the inverse of a smoothness map, so it goes in as the slider's
        // middle value and the map does the work where the shader supports it.
        if (rough != null && material.HasProperty("_MetallicGlossMap"))
        {
            material.SetTexture("_MetallicGlossMap", rough);
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
        }
        float smoothness = 0.55f * smoothnessScale;
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
        if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", smoothness);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
        if (tint.HasValue)
        {
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", tint.Value);
            if (material.HasProperty("_Color")) material.SetColor("_Color", tint.Value);
        }
        return material;
    }

    // A plant card material: the drawn plant with its own alpha, cut out rather than blended, and
    // double sided so a crossed card is lit from whichever side the camera is on.
    public static Material Card(string name, bool doubleSided = true)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var material = new Material(shader) { name = "farm card " + name };
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/plants/" + name + ".png");
        if (texture == null) Debug.LogWarning("[ASSETS] no plant card " + name);
        if (texture != null)
        {
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
            if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", texture);
        }
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.12f);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
        if (material.HasProperty("_AlphaClip")) material.SetFloat("_AlphaClip", 1f);
        if (material.HasProperty("_Cutoff")) material.SetFloat("_Cutoff", 0.42f);
        if (material.HasProperty("_Cull")) material.SetFloat("_Cull", doubleSided ? 0f : 2f);
        material.EnableKeyword("_ALPHATEST_ON");
        material.renderQueue = 2450;
        return material;
    }

    // Import settings for the cards: alpha is transparency, and the colour is sRGB.
    public static void CardImportSettings()
    {
        foreach (var name in new[] { "wheat_a", "wheat_b", "wheat_c", "grass_a", "grass_b", "frond_a" })
        {
            var importer = AssetImporter.GetAtPath("Assets/Textures/plants/" + name + ".png") as TextureImporter;
            if (importer == null) { Debug.LogWarning("[ASSETS] no plant card " + name); continue; }
            importer.textureType = TextureImporterType.Default;
            importer.alphaIsTransparency = true;
            importer.sRGBTexture = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = true;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.maxTextureSize = 1024;
            importer.SaveAndReimport();
        }
    }

    // The dawn sky: a real photograph of a sunrise over open fields, mapped as a latlong panorama.
    public static Material Sky()
    {
        var hdri = AssetDatabase.LoadAssetAtPath<Texture>(SkyPath);
        var shader = Shader.Find("Skybox/Panoramic");
        if (hdri == null || shader == null)
        {
            Debug.LogWarning("[ASSETS] no HDRI or no panoramic skybox shader; the sky stays as it was");
            return null;
        }
        var material = new Material(shader) { name = "farm dawn sky (HDRI)" };
        material.SetTexture("_MainTex", hdri);
        material.SetFloat("_Mapping", 1f);       // latitude-longitude
        material.SetFloat("_Exposure", 0.62f);
        material.SetFloat("_Rotation", 0f);
        return material;
    }

    public static TerrainLayer Layer(string set, float metresPerTile, Color tint)
    {
        // TerrainLayer is not a ScriptableObject in this Unity, so CreateInstance<TerrainLayer>() does
        // not compile. It has its own constructor.
        var layer = new TerrainLayer();
        layer.name = "farm layer " + set;
        layer.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(PbrDir + "/" + set + "/Color.jpg");
        var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(PbrDir + "/" + set + "/NormalGL.jpg");
        if (normal != null) layer.normalMapTexture = normal;
        layer.tileSize = new Vector2(metresPerTile, metresPerTile);
        layer.metallic = 0f;
        layer.smoothness = 0.18f;
        layer.diffuseRemapMin = Vector4.zero;
        layer.diffuseRemapMax = Color.white;
        // A TerrainLayer has to be a real asset: one made in memory is dropped when the scene saves,
        // and the terrain then has no layers at all.
        string path = "Assets/Scenes/FarmLayer_" + set + ".asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(layer, path);
        return layer;
    }
}
