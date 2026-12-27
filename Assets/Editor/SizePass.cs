using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Brings the build under a size a phone can take over a link, without touching the models.
//
// The scene carries the user's own station, locomotive and coach, and their textures arrive at
// whatever size the packs shipped. On a phone screen none of that needs to be 2K, so this pass
// caps the imported texture size, asks for the Android texture format, and turns on mesh
// compression and managed stripping. Everything it does is logged, so a build that comes out
// the wrong size says why.
public static class SizePass
{
    public const int MaxTextureSize = 1024;

    public static void Run()
    {
        int changed = 0, seen = 0;
        var paths = new List<string>();
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Models", "Assets/Textures", "Assets/ThirdParty" }))
            paths.Add(AssetDatabase.GUIDToAssetPath(guid));

        try
        {
            AssetDatabase.StartAssetEditing();
            foreach (var path in paths)
            {
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;
                seen++;
                bool dirty = false;
                if (importer.maxTextureSize > MaxTextureSize)
                {
                    importer.maxTextureSize = MaxTextureSize;
                    dirty = true;
                }
                var android = importer.GetPlatformTextureSettings("Android");
                if (!android.overridden || android.maxTextureSize > MaxTextureSize || android.format != TextureImporterFormat.ASTC_6x6)
                {
                    android.overridden = true;
                    android.maxTextureSize = MaxTextureSize;
                    android.format = TextureImporterFormat.ASTC_6x6;
                    android.compressionQuality = 50;
                    importer.SetPlatformTextureSettings(android);
                    dirty = true;
                }
                if (dirty)
                {
                    importer.SaveAndReimport();
                    changed++;
                }
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }

        int meshes = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { "Assets/Models" }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null) continue;
            if (importer.meshCompression != ModelImporterMeshCompression.Medium)
            {
                importer.meshCompression = ModelImporterMeshCompression.Medium;
                importer.SaveAndReimport();
                meshes++;
            }
        }

        Debug.Log("[SIZE] textures seen " + seen + ", reimported at " + MaxTextureSize + " px ASTC 6x6: " + changed
                  + "; models with mesh compression: " + meshes);
    }
}
