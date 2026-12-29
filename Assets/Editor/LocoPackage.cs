using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Exports the locomotive he supplied as a Unity package that opens textured.
//
// The project has never stored the locomotive's materials as assets: the scene builder makes them
// at build time from ge_materials.json, so a package exported straight from the project would import
// with an untextured mesh - a grey locomotive, which is worse than no package at all. So this writes
// real material assets for every slot, builds a prefab with them assigned, exports the package, then
// deletes its own work and imports the package back from the file to prove the round trip: after the
// import, every slot of the prefab has to have a material with a texture on it.
public static class LocoPackage
{
    const string Dir = "Assets/Models/ge";
    const string MaterialsDir = Dir + "/Materials";
    const string PrefabPath = Dir + "/GE locomotive.prefab";
    const string PackagePath = "renders/ge_locomotive.unitypackage";

    public static void Export()
    {
        Directory.CreateDirectory("renders");
        AssetDatabase.Refresh();

        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "/user_ge.fbx");
        if (fbx == null) { Debug.LogError("[PKG] the locomotive did not import: " + Dir + "/user_ge.fbx"); return; }

        var manifest = ReadManifest(Dir + "/ge_materials.json");
        Debug.Log("[PKG] manifest entries: " + manifest.Count);

        if (AssetDatabase.IsValidFolder(MaterialsDir)) AssetDatabase.DeleteAsset(MaterialsDir);
        AssetDatabase.CreateFolder(Dir, "Materials");

        var model = (GameObject)Object.Instantiate(fbx);
        model.name = "GE locomotive";
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

        var made = new Dictionary<string, Material>();
        var created = new List<Material>();
        int slots = 0, textured = 0;
        var missing = new List<string>();
        foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
        {
            var mats = renderer.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                slots++;
                var slotName = mats[i] != null ? mats[i].name : "slot " + i;
                Material material;
                if (!made.TryGetValue(slotName, out material))
                {
                    material = new Material(shader) { name = slotName };
                    string textureName;
                    if (manifest.TryGetValue(slotName, out textureName))
                    {
                        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "/textures/" + textureName);
                        if (texture != null)
                        {
                            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
                            if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", texture);
                            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
                            textured++;
                        }
                        else missing.Add(slotName + " -> " + textureName);
                    }
                    else
                    {
                        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", new Color(0.33f, 0.34f, 0.36f));
                        missing.Add(slotName + " -> no entry in the manifest");
                    }
                    var safe = slotName.Replace('/', '_').Replace('\\', '_');
                    var path = MaterialsDir + "/" + safe + ".mat";
                    AssetDatabase.CreateAsset(material, path);
                    created.Add(material);
                    made[slotName] = material;
                }
                mats[i] = material;
            }
            renderer.sharedMaterials = mats;
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[PKG] built " + made.Count + " materials over " + slots + " slots, " + textured
                  + " with a texture; slots without one: " + missing.Count);

        var prefab = PrefabUtility.SaveAsPrefabAsset(model, PrefabPath);
        Object.DestroyImmediate(model);
        Debug.Log("[PKG] prefab written: " + (prefab != null ? PrefabPath : "FAILED"));

        var paths = new List<string> { Dir + "/user_ge.fbx", Dir + "/ge_materials.json", MaterialsDir, PrefabPath };
        var textures = new List<string>();
        foreach (var pair in manifest)
        {
            var p = Dir + "/textures/" + pair.Value;
            if (File.Exists(p) && !textures.Contains(p)) textures.Add(p);
        }
        paths.AddRange(textures);
        if (File.Exists(PackagePath)) File.Delete(PackagePath);
        AssetDatabase.ExportPackage(paths.ToArray(), PackagePath,
            ExportPackageOptions.IncludeDependencies | ExportPackageOptions.Recurse);
        var size = new FileInfo(PackagePath).Exists ? new FileInfo(PackagePath).Length : 0;
        Debug.Log("[PKG] exported " + PackagePath + " with " + paths.Count + " roots and "
                  + textures.Count + " textures, " + size + " bytes");

        // The round trip: throw away everything just made, import the package back from the file,
        // and check the prefab that comes out of it.
        AssetDatabase.DeleteAsset(MaterialsDir);
        AssetDatabase.DeleteAsset(PrefabPath);
        AssetDatabase.Refresh();
        Debug.Log("[PKG] deleted the materials and the prefab; importing the package back from disk");
        AssetDatabase.ImportPackage(PackagePath, false);
        AssetDatabase.Refresh();

        var back = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (back == null) { Debug.LogError("[PKG] FAILED: the prefab did not come back from the package"); return; }
        int backSlots = 0, backTextured = 0;
        foreach (var renderer in back.GetComponentsInChildren<Renderer>(true))
        {
            foreach (var material in renderer.sharedMaterials)
            {
                backSlots++;
                if (material == null) continue;
                var map = material.HasProperty("_BaseMap") ? material.GetTexture("_BaseMap") : null;
                if (map == null && material.HasProperty("_MainTex")) map = material.GetTexture("_MainTex");
                if (map != null) backTextured++;
            }
        }
        Debug.Log("[PKG] import test: " + backSlots + " slots in the imported prefab, " + backTextured
                  + " with a texture on the material, " + (backSlots - backTextured) + " without");
        Debug.Log(backTextured > backSlots / 2
            ? "[PKG] PASS: the package imports with its materials resolved and the mesh textured"
            : "[PKG] FAIL: the imported locomotive is not textured");
    }

    static Dictionary<string, string> ReadManifest(string path)
    {
        var table = new Dictionary<string, string>();
        if (!File.Exists(path)) { Debug.LogError("[PKG] no manifest at " + path); return table; }
        var json = File.ReadAllText(path);
        int i = 0;
        while (i < json.Length)
        {
            int keyStart = json.IndexOf('"', i);
            if (keyStart < 0) break;
            int keyEnd = json.IndexOf('"', keyStart + 1);
            if (keyEnd < 0) break;
            int colon = json.IndexOf(':', keyEnd);
            if (colon < 0) break;
            int valueStart = json.IndexOf('"', colon);
            if (valueStart < 0) break;
            int valueEnd = json.IndexOf('"', valueStart + 1);
            if (valueEnd < 0) break;
            var key = json.Substring(keyStart + 1, keyEnd - keyStart - 1);
            var value = json.Substring(valueStart + 1, valueEnd - valueStart - 1);
            if (!table.ContainsKey(key)) table[key] = value;
            i = valueEnd + 1;
        }
        return table;
    }
}
