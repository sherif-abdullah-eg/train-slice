using UnityEngine;
using UnityEditor;

// Loads the photographic surface textures that live in Assets/Textures, with the import settings
// they need. They are CC0 photographs, not colours: the ballast is a photograph of gravel, the grass
// a photograph of grass, and each is tiled at a real-world size so a stone is a stone.
public static class SurfaceAssets
{
    const string Folder = "Assets/Textures";

    public static Texture2D Load(string name, bool normalMap)
    {
        return Load(name, normalMap, false);
    }

    public static Texture2D Load(string name, bool normalMap, bool alpha)
    {
        string path = Folder + "/" + name;
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null)
        {
            bool changed = false;
            var type = normalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (importer.textureType != type) { importer.textureType = type; changed = true; }
            if (importer.wrapMode != TextureWrapMode.Repeat) { importer.wrapMode = TextureWrapMode.Repeat; changed = true; }
            if (importer.filterMode != FilterMode.Trilinear) { importer.filterMode = FilterMode.Trilinear; changed = true; }
            if (importer.maxTextureSize != 1024) { importer.maxTextureSize = 1024; changed = true; }
            if (importer.anisoLevel < 4) { importer.anisoLevel = 4; changed = true; }
            if (alpha && !importer.alphaIsTransparency) { importer.alphaIsTransparency = true; changed = true; }
            if (alpha && importer.mipmapEnabled && importer.mipmapFilter != TextureImporterMipFilter.KaiserFilter)
            { importer.mipmapFilter = TextureImporterMipFilter.KaiserFilter; changed = true; }
            if (changed) importer.SaveAndReimport();
        }
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (texture == null) Debug.LogWarning("[TEXTURE] missing at " + path);
        return texture;
    }
}
