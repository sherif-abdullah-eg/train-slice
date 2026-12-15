using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Builds PBR materials with procedural textures, so the scene reads as real surfaces
// instead of flat colour: concrete, ballast, painted steel, rail steel, timber, train paint.
// Textures are generated deterministically, so every run produces the same look.
public static class MaterialLibrary
{
    const string Dir = "Assets/Materials";
    const int TexSize = 256;

    static Dictionary<string, Material> cache = new Dictionary<string, Material>();

    public static void BuildAll()
    {
        Directory.CreateDirectory(Dir);

        Concrete("Concrete", new Color(0.66f, 0.64f, 0.60f), 0.85f, 0.0f);
        Ballast("Ballast", new Color(0.36f, 0.33f, 0.30f));
        PaintedSteel("YellowSteel", new Color(0.80f, 0.66f, 0.10f), 0.35f);
        RailSteel("RailSteel", new Color(0.34f, 0.34f, 0.36f));
        Timber("Timber", new Color(0.42f, 0.26f, 0.13f));
        PaintedSteel("TrainRed", new Color(0.74f, 0.14f, 0.11f), 0.30f);
        Metal("TrainSilver", new Color(0.82f, 0.83f, 0.84f), 0.34f);
        Glass("RoofGlass", new Color(0.72f, 0.82f, 0.90f));
        Concrete("CreamWall", new Color(0.84f, 0.79f, 0.68f), 0.9f, 0.0f);
        PaintedSteel("BlueEnamel", new Color(0.10f, 0.30f, 0.62f), 0.2f);
        PaintedSteel("DarkGlass", new Color(0.10f, 0.13f, 0.17f), 0.1f);
        Concrete("Ground", new Color(0.62f, 0.54f, 0.40f), 0.95f, 0.0f);

        AssetDatabase.SaveAssets();
        Debug.Log("[MATS] built " + cache.Count + " materials in " + Dir);
    }

    public static Material Get(string name)
    {
        if (cache.TryGetValue(name, out Material cached) && cached != null) return cached;
        var loaded = AssetDatabase.LoadAssetAtPath<Material>(Dir + "/" + name + ".mat");
        if (loaded != null)
        {
            cache[name] = loaded;
            return loaded;
        }
        return null;
    }

    static Shader LitShader()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        return shader != null ? shader : Shader.Find("Standard");
    }

    static void Concrete(string name, Color color, float smoothness, float metallic)
    {
        var albedo = NoiseTexture(name + "_albedo", color, 0.055f, 3.5f, 0.0f);
        var normal = NormalFromHeight(name + "_normal", 3.5f, 0.35f);
        Save(name, albedo, normal, color, smoothness, metallic, false);
    }

    static void Ballast(string name, Color color)
    {
        var albedo = NoiseTexture(name + "_albedo", color, 0.16f, 26f, 0.0f);
        var normal = NormalFromHeight(name + "_normal", 26f, 1.2f);
        Save(name, albedo, normal, color, 0.12f, 0f, false);
    }

    static void PaintedSteel(string name, Color color, float smoothness)
    {
        var albedo = NoiseTexture(name + "_albedo", color, 0.03f, 6f, 0f);
        Save(name, albedo, null, color, smoothness, 0.15f, false);
    }

    static void Metal(string name, Color color, float smoothness)
    {
        var albedo = NoiseTexture(name + "_albedo", color, 0.02f, 8f, 0f);
        Save(name, albedo, null, color, smoothness, 0.85f, false);
    }

    static void RailSteel(string name, Color color)
    {
        var albedo = NoiseTexture(name + "_albedo", color, 0.04f, 12f, 0.1f);
        Save(name, albedo, null, color, 0.55f, 0.9f, false);
    }

    static void Timber(string name, Color color)
    {
        var albedo = NoiseTexture(name + "_albedo", color, 0.07f, 4f, 0.55f);
        Save(name, albedo, null, color, 0.25f, 0f, false);
    }

    static void Glass(string name, Color color)
    {
        Save(name, null, null, new Color(color.r, color.g, color.b, 0.30f), 0.92f, 0f, true);
    }

    static void Save(string name, Texture2D albedo, Texture2D normal, Color color, float smoothness, float metallic, bool transparent)
    {
        string path = Dir + "/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(LitShader());
            AssetDatabase.CreateAsset(material, path);
        }
        else
        {
            material.shader = LitShader();
        }

        material.name = name;
        material.color = color;
        material.SetFloat("_Smoothness", smoothness);
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Glossiness", smoothness);

        if (albedo != null) material.SetTexture("_BaseMap", albedo);
        if (albedo != null) material.SetTexture("_MainTex", albedo);
        if (normal != null)
        {
            material.SetTexture("_BumpMap", normal);
            material.SetFloat("_BumpScale", 1f);
            material.EnableKeyword("_NORMALMAP");
        }
        if (albedo != null) material.SetTextureScale("_BaseMap", new Vector2(8f, 8f));
        if (normal != null) material.SetTextureScale("_BumpMap", new Vector2(8f, 8f));

        if (transparent)
        {
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }

        EditorUtility.SetDirty(material);
        cache[name] = material;
    }

    static Texture2D NoiseTexture(string name, Color baseColor, float contrast, float frequency, float grain)
    {
        var tex = new Texture2D(TexSize, TexSize, TextureFormat.RGBA32, true);
        var pixels = new Color[TexSize * TexSize];
        for (int y = 0; y < TexSize; y++)
        {
            for (int x = 0; x < TexSize; x++)
            {
                float u = (float)x / TexSize * frequency;
                float v = (float)y / TexSize * frequency;
                float n = Fbm(u, v, 4);
                float wood = grain > 0f ? Mathf.Sin((v * 9f + n * 6f) * Mathf.PI) * 0.5f + 0.5f : 0f;
                float shade = 1f + (n - 0.5f) * contrast * 2f + (wood - 0.5f) * grain * 0.5f;
                pixels[y * TexSize + x] = new Color(
                    Mathf.Clamp01(baseColor.r * shade),
                    Mathf.Clamp01(baseColor.g * shade),
                    Mathf.Clamp01(baseColor.b * shade),
                    1f);
            }
        }
        tex.SetPixels(pixels);
        tex.Apply(true);
        return SaveTexture(tex, name);
    }

    static Texture2D NormalFromHeight(string name, float frequency, float strength)
    {
        var height = new float[TexSize * TexSize];
        for (int y = 0; y < TexSize; y++)
            for (int x = 0; x < TexSize; x++)
                height[y * TexSize + x] = Fbm((float)x / TexSize * frequency, (float)y / TexSize * frequency, 4);

        var tex = new Texture2D(TexSize, TexSize, TextureFormat.RGBA32, true);
        var pixels = new Color[TexSize * TexSize];
        for (int y = 0; y < TexSize; y++)
        {
            for (int x = 0; x < TexSize; x++)
            {
                float left = height[y * TexSize + Mathf.Max(0, x - 1)];
                float right = height[y * TexSize + Mathf.Min(TexSize - 1, x + 1)];
                float down = height[Mathf.Max(0, y - 1) * TexSize + x];
                float up = height[Mathf.Min(TexSize - 1, y + 1) * TexSize + x];
                var normal = new Vector3((left - right) * strength, (down - up) * strength, 1f).normalized;
                pixels[y * TexSize + x] = new Color(normal.x * 0.5f + 0.5f, normal.y * 0.5f + 0.5f, normal.z * 0.5f + 0.5f, 1f);
            }
        }
        tex.SetPixels(pixels);
        tex.Apply(true);
        return SaveTexture(tex, name);
    }

    static Texture2D SaveTexture(Texture2D tex, string name)
    {
        string path = Dir + "/" + name + ".asset";
        var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (existing != null)
        {
            EditorUtility.CopySerialized(tex, existing);
            EditorUtility.SetDirty(existing);
            UnityEngine.Object.DestroyImmediate(tex);
            return existing;
        }
        AssetDatabase.CreateAsset(tex, path);
        return tex;
    }

    static float Fbm(float x, float y, int octaves)
    {
        float sum = 0f, amplitude = 0.5f, frequency = 1f, norm = 0f;
        for (int i = 0; i < octaves; i++)
        {
            sum += ValueNoise(x * frequency, y * frequency) * amplitude;
            norm += amplitude;
            amplitude *= 0.5f;
            frequency *= 2f;
        }
        return sum / norm;
    }

    static float ValueNoise(float x, float y)
    {
        int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
        float xf = x - xi, yf = y - yi;
        float u = xf * xf * (3f - 2f * xf);
        float v = yf * yf * (3f - 2f * yf);
        float a = Hash(xi, yi), b = Hash(xi + 1, yi), c = Hash(xi, yi + 1), d = Hash(xi + 1, yi + 1);
        return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
    }

    static float Hash(int x, int y)
    {
        int h = x * 374761393 + y * 668265263;
        h = (h ^ (h >> 13)) * 1274126177;
        h = h ^ (h >> 16);
        return (h & 0x7fffffff) / (float)0x7fffffff;
    }
}
