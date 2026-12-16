using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Builds PBR materials from real CC0 texture sets downloaded by scripts/fetch-textures.sh
// (ambientCG), with a procedural fallback if a set is missing. Variants are cached per
// texture tiling so a 200 m rail and a 2 m bench do not share one stretched map.
public static class MaterialLibrary
{
    const string MatDir = "Assets/Materials";
    const string TexDir = "Assets/Textures";

    class Surface
    {
        public string TextureId;
        public Color Tint;
        public float Smoothness;
        public float Metallic;
        public Vector2 DefaultTiling;
    }

    static readonly Dictionary<string, Surface> surfaces = new Dictionary<string, Surface>
    {
        { "Concrete",     new Surface { TextureId = "Concrete034",     Tint = new Color(0.62f, 0.61f, 0.59f),                    Smoothness = 0.35f, Metallic = 0.0f,  DefaultTiling = new Vector2(2f, 30f) } },
        { "Ballast",      new Surface { TextureId = "Gravel023",       Tint = new Color(0.20f, 0.18f, 0.16f),                    Smoothness = 0.15f, Metallic = 0.0f,  DefaultTiling = new Vector2(1f, 1.6f) } },
        { "YellowSteel",  new Surface { TextureId = "PaintedMetal004", Tint = new Color(1f, 0.79f, 0.075f), Smoothness = 0.42f, Metallic = 0.05f, DefaultTiling = new Vector2(1f, 6f) } },
        { "RailSteel",    new Surface { TextureId = "Metal027",        Tint = new Color(0.62f, 0.62f, 0.64f), Smoothness = 0.55f, Metallic = 0.35f,  DefaultTiling = new Vector2(1f, 40f) } },
        { "Timber",       new Surface { TextureId = "Planks009",       Tint = new Color(0.75f, 0.55f, 0.38f), Smoothness = 0.3f,  Metallic = 0.0f,  DefaultTiling = new Vector2(1f, 1f) } },
        { "CreamWall",    new Surface { TextureId = "Plaster001",      Tint = new Color(0.95f, 0.91f, 0.82f), Smoothness = 0.25f, Metallic = 0.0f,  DefaultTiling = new Vector2(6f, 3f) } },
        { "Ground",       new Surface { TextureId = "Ground037",       Tint = new Color(0.27f, 0.25f, 0.22f), Smoothness = 0.06f, Metallic = 0.0f,  DefaultTiling = new Vector2(90f, 90f) } },
        { "BareGround",   new Surface { TextureId = "Ground037",       Tint = new Color(0.54f, 0.47f, 0.37f), Smoothness = 0.05f, Metallic = 0.0f,  DefaultTiling = new Vector2(26f, 26f) } },
        { "TrainRed",     new Surface { TextureId = "PaintedMetal004", Tint = new Color(0.86f, 0.16f, 0.12f), Smoothness = 0.45f, Metallic = 0.05f,  DefaultTiling = new Vector2(2f, 8f) } },
        { "TrainSilver",  new Surface { TextureId = "Metal027",        Tint = new Color(0.90f, 0.91f, 0.92f), Smoothness = 0.4f,  Metallic = 0.25f, DefaultTiling = new Vector2(2f, 8f) } },
        { "DarkGlass",    new Surface { TextureId = null,              Tint = new Color(0.07f, 0.10f, 0.14f), Smoothness = 0.9f,  Metallic = 0.0f,  DefaultTiling = Vector2.one } },
        { "GableAmber", new Surface { Tint = new Color(0.94f,0.71f,0.14f,0.70f), Smoothness=0.75f, DefaultTiling=Vector2.one } },
        { "GableBlue", new Surface { Tint = new Color(0.16f,0.44f,0.72f,0.65f), Smoothness=0.75f, DefaultTiling=Vector2.one } },
        { "GableDeepBlue", new Surface { Tint = new Color(0.075f,0.31f,0.67f,0.85f), Smoothness=0.75f, DefaultTiling=Vector2.one } },
        { "RoofGlass",    new Surface { TextureId = null,              Tint = new Color(0.66f, 0.82f, 0.92f, 0.20f), Smoothness = 0.92f, Metallic = 0.0f, DefaultTiling = new Vector2(4f, 30f) } },
        { "LampGlow",     new Surface { TextureId = null,              Tint = new Color(1f, 0.95f, 0.85f),   Smoothness = 0.5f,  Metallic = 0.0f,  DefaultTiling = Vector2.one } },
        { "Skin",      new Surface { TextureId = null, Tint = new Color(0.72f, 0.55f, 0.44f), Smoothness = 0.3f, Metallic = 0.0f, DefaultTiling = Vector2.one } },
        { "Trousers",  new Surface { TextureId = "Planks009", Tint = new Color(0.22f, 0.23f, 0.27f), Smoothness = 0.2f, Metallic = 0.0f, DefaultTiling = Vector2.one } },
        { "CoatNavy",  new Surface { TextureId = "Planks009", Tint = new Color(0.14f, 0.18f, 0.30f), Smoothness = 0.2f, Metallic = 0.0f, DefaultTiling = Vector2.one } },
        { "CoatGrey",  new Surface { TextureId = "Planks009", Tint = new Color(0.45f, 0.46f, 0.48f), Smoothness = 0.2f, Metallic = 0.0f, DefaultTiling = Vector2.one } },
        { "CoatWhite", new Surface { TextureId = "Planks009", Tint = new Color(0.82f, 0.82f, 0.80f), Smoothness = 0.2f, Metallic = 0.0f, DefaultTiling = Vector2.one } },
        { "CoatOlive", new Surface { TextureId = "Planks009", Tint = new Color(0.28f, 0.30f, 0.22f), Smoothness = 0.2f, Metallic = 0.0f, DefaultTiling = Vector2.one } },
        { "Hazard",    new Surface { TextureId = "PaintedMetal004", Tint = new Color(0.95f, 0.80f, 0.10f), Smoothness = 0.4f, Metallic = 0.05f, DefaultTiling = new Vector2(4f, 1f) } },
        { "BlueEnamel",   new Surface { TextureId = "PaintedMetal004", Tint = new Color(0.16f, 0.36f, 0.72f), Smoothness = 0.4f,  Metallic = 0.05f,  DefaultTiling = new Vector2(1f, 4f) } },
        { "BrickWall",    new Surface { TextureId = "Plaster001",      Tint = new Color(0.58f, 0.36f, 0.30f), Smoothness = 0.18f, Metallic = 0.0f,  DefaultTiling = new Vector2(4f, 3f) } },
        { "FenceGreen",   new Surface { TextureId = "PaintedMetal004", Tint = new Color(0.13f, 0.45f, 0.28f), Smoothness = 0.25f, Metallic = 0.05f, DefaultTiling = new Vector2(3f, 1f) } },
        { "RoofBlue",     new Surface { TextureId = "PaintedMetal004", Tint = new Color(0.15f, 0.34f, 0.60f), Smoothness = 0.35f, Metallic = 0.10f, DefaultTiling = new Vector2(6f, 6f) } },
        { "BrickPale",    new Surface { TextureId = "Plaster001",      Tint = new Color(0.72f, 0.54f, 0.44f), Smoothness = 0.18f, Metallic = 0.0f,  DefaultTiling = new Vector2(4f, 3f) } },
        { "BrickDark",    new Surface { TextureId = "Plaster001",      Tint = new Color(0.40f, 0.25f, 0.21f), Smoothness = 0.18f, Metallic = 0.0f,  DefaultTiling = new Vector2(4f, 3f) } },
        { "TreeLeaf",     new Surface { TextureId = "Planks009",       Tint = new Color(0.21f, 0.26f, 0.14f), Smoothness = 0.12f, Metallic = 0.0f,  DefaultTiling = new Vector2(3f, 3f) } },
        { "BallastEdge",  new Surface { TextureId = "Gravel023",       Tint = new Color(0.285f, 0.270f, 0.245f), Smoothness = 0.10f, Metallic = 0.0f, DefaultTiling = new Vector2(1f, 1.6f) } },
        { "SleeperConcrete", new Surface { TextureId = "Concrete034",   Tint = new Color(0.170f, 0.170f, 0.165f), Smoothness = 0.16f, Metallic = 0.0f, DefaultTiling = new Vector2(1f, 1f) } },
        { "RailRust",     new Surface { TextureId = "Rust004",        Tint = new Color(0.30f, 0.28f, 0.26f), Smoothness = 0.28f, Metallic = 0.25f, DefaultTiling = new Vector2(1f, 12f) } },
        { "PostGrey",     new Surface { TextureId = "Concrete034",     Tint = new Color(0.34f, 0.34f, 0.35f), Smoothness = 0.25f, Metallic = 0.15f, DefaultTiling = new Vector2(1f, 4f) } },
        { "RailHead",     new Surface { TextureId = "Metal027",        Tint = new Color(0.97f, 0.97f, 0.98f), Smoothness = 0.92f, Metallic = 0.15f, DefaultTiling = new Vector2(1f, 60f) } },
        { "SleeperTimber", new Surface { TextureId = "Concrete034",    Tint = new Color(0.205f, 0.195f, 0.180f), Smoothness = 0.12f, Metallic = 0.0f, DefaultTiling = new Vector2(1f, 1f) } },
        { "Weed",         new Surface { TextureId = "Planks009",       Tint = new Color(0.29f, 0.32f, 0.17f), Smoothness = 0.10f, Metallic = 0.0f,  DefaultTiling = new Vector2(1f, 1f) } },
        { "GableGlass",   new Surface { TextureId = null,              Tint = new Color(0.52f, 0.60f, 0.64f, 0.55f), Smoothness = 0.9f, Metallic = 0.0f, DefaultTiling = Vector2.one } },
        { "Asphalt",      new Surface { TextureId = "Concrete034",     Tint = new Color(0.21f, 0.21f, 0.22f), Smoothness = 0.20f, Metallic = 0.0f,  DefaultTiling = new Vector2(3f, 6f) } },
        { "PlatformPaver", new Surface { TextureId = "Concrete034",    Tint = new Color(0.68f, 0.67f, 0.64f), Smoothness = 0.28f, Metallic = 0.0f,  DefaultTiling = new Vector2(4f, 40f) } },
        { "EdgeStone",    new Surface { TextureId = "Concrete034",     Tint = new Color(0.36f, 0.36f, 0.36f), Smoothness = 0.25f, Metallic = 0.0f,  DefaultTiling = new Vector2(1f, 40f) } },
        { "ShedSteel",    new Surface { TextureId = "Metal027",        Tint = new Color(0.80f, 0.79f, 0.75f), Smoothness = 0.35f, Metallic = 0.15f, DefaultTiling = new Vector2(1f, 6f) } },
        { "PanelConcrete",new Surface { TextureId = "Concrete034",     Tint = new Color(0.66f, 0.63f, 0.57f), Smoothness = 0.22f, Metallic = 0.0f,  DefaultTiling = new Vector2(2f, 1f) } }
    };

    static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

    public static void BuildAll()
    {
        Directory.CreateDirectory(MatDir);
        ConfigureTextureImporters();

        foreach (var pair in surfaces) Get(pair.Key, pair.Value.DefaultTiling);

        AssetDatabase.SaveAssets();
        Debug.Log("[MATS] prepared " + cache.Count + " material variants from CC0 texture sets");
    }

    static void ConfigureTextureImporters()
    {
        if (!Directory.Exists(TexDir)) return;

        foreach (string dir in Directory.GetDirectories(TexDir))
        {
            foreach (string file in Directory.GetFiles(dir, "*.jpg"))
            {
                string path = file.Replace('\\', '/');
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                bool isNormal = path.Contains("NormalGL");
                importer.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.anisoLevel = 4;
                importer.maxTextureSize = 1024;
                importer.SaveAndReimport();
            }
        }
    }

    public static Material Get(string name, Vector2 tiling)
    {
        Vector2 t = (tiling == Vector2.zero) ? Vector2.one : tiling;
        string key = name + "|" + t.x.ToString("0.##") + "x" + t.y.ToString("0.##");
        if (cache.TryGetValue(key, out Material cached) && cached != null) return cached;

        string fileName = name + "_" + t.x.ToString("0.##") + "x" + t.y.ToString("0.##");
        string path = MatDir + "/" + fileName + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(LitShader());
            AssetDatabase.CreateAsset(material, path);
        }

        surfaces.TryGetValue(name, out Surface surface);
        if (surface == null)
        {
            Debug.LogWarning("[MATS] unknown surface " + name + ", using a grey default");
            surface = new Surface { Tint = new Color(0.6f, 0.6f, 0.6f), Smoothness = 0.3f, DefaultTiling = Vector2.one };
        }

        material.name = fileName;
        material.color = surface.Tint;
        material.SetFloat("_Smoothness", surface.Smoothness);
        material.SetFloat("_Glossiness", surface.Smoothness);
        material.SetFloat("_Metallic", surface.Metallic);

        // Use neutral paint color for the yellow structure; retain the metal surface normal.
        var albedo = name == "YellowSteel" ? null : LoadMap(surface.TextureId, "Color");
        var normal = LoadMap(surface.TextureId, "NormalGL");

        if (albedo != null)
        {
            material.SetTexture("_BaseMap", albedo);
            material.SetTexture("_MainTex", albedo);
            material.SetTextureScale("_BaseMap", t);
        }
        if (normal != null)
        {
            material.SetTexture("_BumpMap", normal);
            material.SetTextureScale("_BumpMap", t);
            material.SetFloat("_BumpScale", 1f);
            material.EnableKeyword("_NORMALMAP");
        }

        if (name == "LampGlow")
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", new Color(2.4f, 2.2f, 1.8f));
        }

        if (name == "DarkGlass" || name == "RoofGlass" || name.StartsWith("Gable", System.StringComparison.Ordinal))
        {
            material.SetFloat("_Surface", 1f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }

        EditorUtility.SetDirty(material);
        cache[key] = material;
        return material;
    }

    public static Material Get(string name)
    {
        surfaces.TryGetValue(name, out Surface surface);
        return Get(name, surface != null ? surface.DefaultTiling : Vector2.one);
    }

    static Texture2D LoadMap(string textureId, string map)
    {
        if (string.IsNullOrEmpty(textureId)) return null;
        string path = TexDir + "/" + textureId + "/" + textureId + "_1K-JPG_" + map + ".jpg";
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (tex == null && map == "Color")
            Debug.LogWarning("[MATS] missing texture " + path);
        return tex;
    }

    static Shader LitShader()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        return shader != null ? shader : Shader.Find("Standard");
    }
}
