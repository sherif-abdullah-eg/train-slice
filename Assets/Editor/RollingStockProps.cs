using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class RollingStockProps
{
    const string Root = "Assets/ThirdParty/RollingStock/";
    static readonly Color Red = new Color(0.76f, 0.09f, 0.075f);
    static readonly Color Silver = new Color(0.70f, 0.72f, 0.75f);
    static readonly Dictionary<string, Material> Palette = new Dictionary<string, Material>();

    public static void Build(float trackX)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) throw new InvalidOperationException("Missing URP Lit for rolling stock");
        Make(shader, "ENRRed", Red, 0.30f);
        Make(shader, "Silver", Silver, 0.41f);
        Make(shader, "Frame", new Color(0.11f, 0.115f, 0.12f), 0.22f);
        Make(shader, "Glass", new Color(0.10f, 0.16f, 0.22f), 0.53f);
        Make(shader, "Yellow", new Color(0.91f, 0.67f, 0.14f), 0.25f);
        Make(shader, "Lamp", new Color(0.92f, 0.90f, 0.78f), 0.45f);
        AssetDatabase.SaveAssets();
        var root = new GameObject("ENR-style diesel and passenger coaches");
        Add(root.transform, "ENRStyleDiesel", new Vector3(trackX, 0.585f, -41f), 20.5f);
        Add(root.transform, "ENRStyleCoach", new Vector3(trackX, 0.585f, -64.4f), 25.4f);
        Add(root.transform, "ENRStyleCoach", new Vector3(trackX, 0.585f, -90.15f), 25.4f);
    }

    static void Make(Shader shader, string name, Color color, float smoothness)
    {
        string path = Root + "Livery-" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Smoothness", smoothness);
        mat.SetFloat("_Metallic", 0.05f);
        EditorUtility.SetDirty(mat);
        Palette[name] = mat;
    }

    static void Add(Transform parent, string file, Vector3 target, float length)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + file + ".fbx");
        if (prefab == null) throw new InvalidOperationException("Stock not imported: " + file);
        var obj = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        obj.transform.SetParent(parent, false);
        var items = obj.GetComponentsInChildren<Renderer>();
        if (items.Length == 0) throw new InvalidOperationException("No visible stock mesh: " + file);
        var bounds = items[0].bounds;
        var names = new HashSet<string>();
        foreach (var r in items)
        {
            bounds.Encapsulate(r.bounds);
            var slots = r.sharedMaterials;
            for (int i = 0; i < slots.Length; ++i)
            {
                var name = slots[i] == null ? "Frame" : slots[i].name;
                names.Add(name);
                slots[i] = Palette.TryGetValue(name, out var mat) ? mat : Palette["Silver"];
            }
            r.sharedMaterials = slots;
        }
        if (names.Count < 3 || !names.Contains("ENRRed")) throw new InvalidOperationException($"Livery slots missing for {file}: {string.Join(",", names)}");
        if (bounds.size.z < bounds.size.x) throw new InvalidOperationException($"Stock length axis unexpected for {file}: {bounds.size}");
        var scale = length / bounds.size.z;
        obj.transform.localScale *= scale;
        var pivot = scale * new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        var heading = file == "ENRStyleDiesel" ? Quaternion.Euler(0f,180f,0f) : Quaternion.identity;
        obj.transform.localRotation = heading * obj.transform.localRotation;
        obj.transform.localPosition += target - heading * pivot;
        Debug.Log($"[SCENE] {file}: {items.Length} meshes, {names.Count} livery slots, {length:F1} m long, {bounds.size.x * scale:F2} m wide");

        // Same contract as every other vehicle: the game drives RollingStockView, not the model.
        RollingStock.Attach(obj, new RollingStock.Spec
        {
            Name = file,
            LengthMetres = length,
            WheelRadius = 0.46f,
            AxleSpacing = 2.6f,
            BogieOffset = length * 0.32f,
            BuildWheelsWhenMissing = true,
            Driven = file == "ENRStyleDiesel",
        });
    }
}
