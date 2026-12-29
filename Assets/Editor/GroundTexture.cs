using System.IO;
using UnityEditor;
using UnityEngine;

// The ground around the corridor, baked from photographs instead of tinted.
//
// He described this ground himself: dry green-brown mixed, patches of bare dirt, small stones, dry
// grass, flat with a slight unevenness. A flat colour cannot do any of that, and a single tiled
// photograph reads as a lawn. So two photographs are combined here, once, into one tile: grass for
// the green, ballast gravel for the stones and the bare patches, chosen per pixel by a low
// frequency noise so the patches are real shapes rather than a tint, then pulled down in
// saturation and brightness until it reads as dry Egyptian delta rather than a golf course.
//
// The result is written out as a real PNG and imported, so it travels into the build the way an
// asset does. A texture made in memory during the scene build does not.
public static class GroundTexture
{
    const string OutName = "ground_mixed.png";
    const int Size = 2048;

    public static Texture2D Ensure()
    {
        string data = Application.dataPath;
        string outPath = Path.Combine(data, "Textures/" + OutName);
        var existing = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/" + OutName);
        if (existing != null) return existing;

        var grass = ReadPhoto(Path.Combine(data, "Textures/grass_color.jpg"));
        var gravel = ReadPhoto(Path.Combine(data, "Textures/ballast_color.jpg"));
        if (grass == null || gravel == null)
        {
            Debug.LogWarning("[GROUND] a source photograph is missing; the ground keeps its flat colour");
            return null;
        }

        var dryGrass = new Color(0.42f, 0.42f, 0.26f);   // dry, straw green-brown
        var dryDirt = new Color(0.46f, 0.40f, 0.30f);    // the dirt under the grass
        var tex = new Texture2D(Size, Size, TextureFormat.RGB24, true, false);
        var pixels = new Color[Size * Size];

        for (int y = 0; y < Size; y++)
        {
            float v = (float)y / Size;
            for (int x = 0; x < Size; x++)
            {
                float u = (float)x / Size;

                // Two scales of noise: the first decides where the bare patches are, the second
                // only varies brightness so the surface never looks like a flat decal.
                float patch = Fbm(u * 3.1f, v * 3.1f, 4);
                float grain = Fbm(u * 13.7f + 31.4f, v * 13.7f + 11.2f, 3);

                float bare = Mathf.SmoothStep(0.42f, 0.68f, patch);

                Color g = grass.GetPixelBilinear(u, v);
                Color s = gravel.GetPixelBilinear(u * 2.6f, v * 2.6f);
                Color dirt = Color.Lerp(s, dryDirt, 0.55f);

                Color c = Color.Lerp(g, dirt, bare);
                // Dry it: pull every pixel part of the way towards straw, then take the saturation
                // down. The saturated green he has been looking at is what this is for.
                c = Color.Lerp(c, dryGrass, 0.34f);
                float lum = c.r * 0.30f + c.g * 0.59f + c.b * 0.11f;
                c = Color.Lerp(c, new Color(lum, lum, lum), 0.38f);
                c *= 0.80f + 0.34f * grain;

                c.r = Mathf.Clamp01(c.r);
                c.g = Mathf.Clamp01(c.g);
                c.b = Mathf.Clamp01(c.b);
                pixels[y * Size + x] = c;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply(true);

        Directory.CreateDirectory(Path.Combine(data, "Textures"));
        File.WriteAllBytes(outPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset("Assets/Textures/" + OutName, ImportAssetOptions.ForceUpdate);
        var importer = AssetImporter.GetAtPath("Assets/Textures/" + OutName) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Default;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Trilinear;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.anisoLevel = 8;
            importer.SaveAndReimport();
        }

        var baked = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/" + OutName);
        Debug.Log("[GROUND] baked " + OutName + " " + Size + "x" + Size + " from grass and gravel"
                  + (baked == null ? ", but it did not import" : ""));
        return baked;
    }

    // A photo read straight from its bytes: no importer setting has to be flipped to readable, and
    // the pixels come out exactly as the file has them.
    static Texture2D ReadPhoto(string path)
    {
        if (!File.Exists(path))
        {
            Debug.LogWarning("[GROUND] no photo at " + path);
            return null;
        }
        var tex = new Texture2D(2, 2);
        if (!tex.LoadImage(File.ReadAllBytes(path)))
        {
            Debug.LogWarning("[GROUND] could not read " + path);
            return null;
        }
        return tex;
    }

    static float Fbm(float x, float y, int octaves)
    {
        float sum = 0f, amp = 0.5f, norm = 0f;
        for (int i = 0; i < octaves; i++)
        {
            sum += amp * Mathf.PerlinNoise(x, y);
            norm += amp;
            x *= 2.03f;
            y *= 2.03f;
            amp *= 0.5f;
        }
        return norm > 0f ? sum / norm : 0f;
    }
}
