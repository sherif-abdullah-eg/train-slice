using System.Collections.Generic;
using UnityEngine;

// The point-machine cabin he sent on 30 Dec 2026 as a GLB, converted to an OBJ beside this file so
// it is read off disk rather than through the model importer (the importer has mangled his meshes
// before: a 66 vertex mesh out of his apartment block).
//
// His rule, which matters more than the model: «مبنا تحويلات بيكون في كل اخر المحطه جنب الحوش وبعيد
// عن السكه» - one at the end of every station on the line, beside the yard, and clear of the track.
// So it is not one object in the scene: it is one per station, and the distance from the track centre
// is measured and printed for each, and pushed out if it comes too close.
public static class SignalBoxes
{
    // His own model is 1.705 x 1.766 x 1.728 m with the pivot at mid height, so the mesh sits half
    // its height above whatever it stands on.
    const float HalfHeight = 0.883f;
    // Nothing of his may stand inside the train's path; this is the same 1.6 m gauge the clearance
    // audit uses, with room to spare.
    const float MinFromTrack = 12f;

    public static void Build(Transform parent)
    {
        var mesh = ApartmentMesh.Load("Assets/Models/signalbox/signal_box.obj");
        if (mesh == null)
        {
            Debug.LogError("[SIGNALBOX] his cabin model did not load: nothing placed");
            return;
        }
        var material = Material();

        // One at the end of each station on the line, on the yard side. The chainage is the station's
        // last rail, not its middle: he said the end of the station.
        var stations = new[]
        {
            new Station { name = "Misr", s = 300f, lateral = -46f },
            new Station { name = "Al-Hadra", s = 2552f, lateral = -46f },
            new Station { name = "Sidi Gaber", s = 4723f, lateral = -44f },
            new Station { name = "Kafr El-Dauwar", s = 26900f, lateral = -30f },
        };

        var origin = AlexandriaPath.At(300f, 0f, 0f);
        float offsetX = 8.55f - origin.x;
        float offsetZ = 300f - origin.z;

        int placed = 0;
        foreach (var st in stations)
        {
            if (st.s > AlexandriaPath.Length - 5f)
            {
                Debug.LogWarning("[SIGNALBOX] " + st.name + " is past the loaded line at " + st.s.ToString("F0")
                                 + " m: not placed");
                continue;
            }
            float lateral = st.lateral;
            // Away from the track, checked rather than assumed: if the chosen spot is inside the
            // minimum, it walks out until it is not.
            int guard = 0;
            while (Mathf.Abs(lateral) < MinFromTrack && guard++ < 100) lateral -= Mathf.Sign(lateral) * 1f;

            var p = AlexandriaPath.At(st.s, lateral, 0f);
            float bank = AlexandriaPath.RailLift(st.s);
            var at = new Vector3(p.x + offsetX, bank + HalfHeight, p.z + offsetZ);
            var go = new GameObject("signal box " + st.name);
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            go.transform.rotation = Quaternion.Euler(0f, AlexandriaPath.Heading(st.s) + 90f, 0f);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // The distance from the nearest road centre, measured the same way the clearance audit
            // measures it, so the number means the same thing.
            float half = Mathf.Lerp(2.3f, 1.9f, Mathf.InverseLerp(300f, 6435f, st.s));
            float nearest = Mathf.Abs(Mathf.Abs(lateral) - half) - 0.86f;
            Debug.Log("[SIGNALBOX] " + st.name + " at " + st.s.ToString("F0") + " m, lateral "
                      + lateral.ToString("F0") + " m, bank " + bank.ToString("F2")
                      + " m, nearest road centre " + nearest.ToString("F1") + " m away");
            placed++;
        }
        Debug.Log("[SIGNALBOX] his cabin placed at " + placed + " of " + stations.Length
                  + " stations, each beside the yard and clear of the track by at least "
                  + MinFromTrack.ToString("F0") + " m");
    }

    struct Station
    {
        public string name;
        public float s;
        public float lateral;
    }

    static Material Material()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var material = new Material(shader) { name = "signal box" };
        var diffuse = SurfaceAssets.Load("signal_box_diffuse.jpg", false);
        var normal = SurfaceAssets.Load("signal_box_normal.jpg", true);
        var orm = SurfaceAssets.Load("signal_box_orm.jpg", false, false);
        if (diffuse != null) material.SetTexture("_BaseMap", diffuse);
        if (normal != null)
        {
            material.SetTexture("_BumpMap", normal);
            material.EnableKeyword("_NORMALMAP");
            if (material.HasProperty("_BumpScale")) material.SetFloat("_BumpScale", 1f);
        }
        // His ORM map: green is roughness, blue is metallic, which is what URP's mask wants.
        if (orm != null)
        {
            material.SetTexture("_MetallicGlossMap", orm);
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
        }
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.25f);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0.1f);
        return material;
    }
}
