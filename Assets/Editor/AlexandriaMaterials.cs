using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// The station OBJ ships a plain .mtl next to it. Unity's OBJ importer reads the Kd colours but
// does not bring the map_Kd textures across, which leaves the station flat and grey. So the
// materials are rebuilt here from the same rule the vehicles use: the textures ship as files,
// the material is built explicitly, and the slot count is logged so a silent white model shows
// up in the build log instead of in the frame.
public static class AlexandriaMaterials
{
    const string Dir = "Assets/Models/alexandria";
    const string MtlPath = Dir + "/alexandria_misr_station.mtl";

    class Entry
    {
        public Color Colour = Color.white;
        public string Texture;
        public float Alpha = 1f;
    }

    const string ObjPath = Dir + "/alexandria_misr_station.obj";

    // The importer's material names are not something to rely on, so the material order is taken
    // from the OBJ itself: each object lists its usemtl groups in the same order the importer
    // builds submeshes, so the slots can be filled positionally.
    static Dictionary<string, List<string>> ParseGroups(string objPath)
    {
        var result = new Dictionary<string, List<string>>();
        if (!File.Exists(objPath)) return result;
        List<string> current = null;
        string last = null;
        foreach (var raw in File.ReadAllLines(objPath))
        {
            if (raw.StartsWith("o "))
            {
                string name = raw.Substring(2).Trim();
                current = new List<string>();
                result[name] = current;
                last = null;
            }
            else if (raw.StartsWith("usemtl ") && current != null)
            {
                string name = raw.Substring(7).Trim();
                if (name != last) { current.Add(name); last = name; }
            }
        }
        return result;
    }

    public static void Apply(GameObject model)
    {
        Apply(model, ObjPath, MtlPath);
    }

    // The station ships as five files now, one building and four platforms, all sharing the same
    // material list and the same textures. Each file is applied on its own so its usemtl groups
    // still line up with the submeshes the importer built for it.
    public static void Apply(GameObject model, string objPath, string mtlPath)
    {
        Apply(model, objPath, mtlPath, Dir);
    }

    public static void Apply(GameObject model, string objPath, string mtlPath, string textureDir)
    {
        if (model == null) return;
        var entries = ParseMtl(mtlPath);
        var groups = ParseGroups(objPath);
        var built = new Dictionary<string, Material>();
        foreach (var pair in entries)
        {
            built[pair.Key] = Build(pair.Key, pair.Value, textureDir);
        }

        int slots = 0, textured = 0;
        foreach (var renderer in model.GetComponentsInChildren<Renderer>())
        {
            var materials = renderer.sharedMaterials;
            List<string> order = null;
            foreach (var pair in groups)
            {
                string node = renderer.gameObject.name;
                if (node == pair.Key || node.EndsWith(pair.Key)) { order = pair.Value; break; }
            }
            for (int i = 0; i < materials.Length; i++)
            {
                slots++;
                string slot = order != null && i < order.Count
                    ? order[i]
                    : (materials[i] != null ? materials[i].name : string.Empty);
                Material replacement;
                if (built.TryGetValue(slot, out replacement))
                {
                    materials[i] = replacement;
                    textured++;
                }
                else
                {
                    materials[i] = Fallback(slot);
                }
            }
            renderer.sharedMaterials = materials;
            Debug.Log("[ALEX] " + renderer.gameObject.name + ": " + materials.Length + " slots ("
                      + (order != null ? string.Join(", ", order.ToArray()) : "no obj group") + ")");
        }
        Debug.Log("[ALEX] station materials: " + textured + " of " + slots + " slots textured, "
                  + built.Count + " materials built from " + mtlPath);
    }

    static Dictionary<string, Entry> ParseMtl(string mtlPath)
    {
        var result = new Dictionary<string, Entry>();
        if (!File.Exists(mtlPath))
        {
            Debug.LogError("[ALEX] no material list at " + mtlPath);
            return result;
        }

        Entry current = null;
        foreach (var raw in File.ReadAllLines(mtlPath))
        {
            var line = raw.Trim();
            if (line.Length == 0 || line[0] == '#') continue;
            var parts = line.Split(new[] { ' ', '\t' }, System.StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) continue;
            switch (parts[0])
            {
                case "newmtl":
                    current = new Entry();
                    result[parts.Length > 1 ? parts[1] : "default"] = current;
                    break;
                case "Kd":
                    if (current != null && parts.Length >= 4)
                    {
                        current.Colour = new Color(
                            float.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture),
                            float.Parse(parts[2], System.Globalization.CultureInfo.InvariantCulture),
                            float.Parse(parts[3], System.Globalization.CultureInfo.InvariantCulture));
                    }
                    break;
                case "d":
                    if (current != null && parts.Length >= 2)
                        current.Alpha = float.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture);
                    break;
                case "map_Kd":
                case "map_Ka":
                    if (current != null && current.Texture == null && parts.Length >= 2)
                        current.Texture = parts[parts.Length - 1];
                    break;
            }
        }
        return result;
    }

    static Material Build(string name, Entry entry, string textureDir)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var material = new Material(shader);
        material.name = name;
        material.color = entry.Colour;
        // The model's quads are single-sided with outward normals, so standing under the shed the
        // roof panels are backfaces and disappear: the shed reads as open sky from the platform.
        // Both faces are drawn instead.
        material.SetFloat("_Cull", 0f);
        material.SetFloat("_CullMode", 0f);
        material.doubleSidedGI = true;

        if (!string.IsNullOrEmpty(entry.Texture))
        {
            string path = (textureDir + "/" + entry.Texture).Replace("//", "/");
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture != null)
            {
                material.mainTexture = texture;
                material.SetTexture("_BaseMap", texture);
            }
            else
            {
                Debug.LogWarning("[ALEX] texture missing for " + name + ": " + path);
            }
        }

        // The station's own "white" slot is Kd 0.965 with no texture: that is the pale flat slab
        // at the edge of the yard and the long low wall along the platform in his head-on frame.
        // It is painted concrete, so it gets a concrete grey instead of glaring white.
        if (name.ToLowerInvariant().Contains("white"))
        {
            material.color = new Color(0.62f, 0.61f, 0.58f);
            material.SetColor("_BaseColor", new Color(0.62f, 0.61f, 0.58f));
        }

        // Sidi Gaber's platform deck is a flat dark brown in his model - Kd 0.26, 0.145, 0.090, with
        // no texture - and from above it reads as a maroon stripe rather than a platform. Misr's deck
        // is the pinkish red paving he asked for (Kd 0.69, 0.463, 0.416 with paving_red), so Sidi
        // Gaber's deck gets the same paving. Nothing in his model file is touched: the colour is
        // overridden when the material is built.
        if (name.ToLowerInvariant().Contains("platbrown"))
        {
            var red = new Color(0.690f, 0.463f, 0.416f);
            material.color = red;
            material.SetColor("_BaseColor", red);
            var paving = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Models/alexandria/textures/paving_red.png");
            if (paving != null)
            {
                material.mainTexture = paving;
                material.SetTexture("_BaseMap", paving);
            }
        }

        bool glass = name.Contains("glass");
        if (glass || entry.Alpha < 0.99f)
        {
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_AlphaClip", 0f);
            material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            var colour = material.color;
            colour.a = glass ? 0.55f : entry.Alpha;
            // The shed roof is glass in his model at 0.55, and from above that is see-through: the
            // ribs show through it along its whole length and he read it as a roof that stops half
            // way. Nearly solid, so it reads as a roof from the air and still glazed from below.
            if (name.ToLowerInvariant().Contains("roof") && glass) colour.a = 0.92f;
            material.color = colour;
        }
        else
        {
            material.SetFloat("_Smoothness", 0.15f);
        }
        return material;
    }

    static Material Fallback(string slot)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var material = new Material(shader);
        material.name = "missing " + slot;
        material.color = new Color(0.6f, 0.6f, 0.62f);
        return material;
    }
}
