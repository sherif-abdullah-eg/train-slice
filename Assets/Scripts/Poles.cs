using UnityEngine;
using System.Collections.Generic;

// Lighting poles along the platforms, the yards and the corridor.
//
// His night: the ground goes dark, the station buildings go dark with it, and the poles are what is
// lit. So every pole carries a glowing head, and only the places he will actually look at get a real
// light: the platforms and the yard at Alexandria, Sidi Gaber's platforms, and Al-Hadra's small
// yard. A real light on every pole would cost him the frame rate he already accepted a cut for.
public static class Poles
{
    static Material poleMetal, lampHead;
    static int lightsPlaced;
    static int polesPlaced;

    public static void Build(Transform parent)
    {
        var root = new GameObject("Lighting poles");
        root.transform.SetParent(parent, false);

        poleMetal = Plain(new Color(0.34f, 0.34f, 0.33f), 0.2f);
        lampHead = Plain(new Color(0.72f, 0.72f, 0.70f), 0.1f);
        lampHead.EnableKeyword("_EMISSION");
        lampHead.SetColor("_EmissionColor", Color.black);

        var origin = AlexandriaPath.At(300f, 0f, 0f);
        float offsetX = 8.55f - origin.x;
        float offsetZ = 300f - origin.z;

        // Alexandria Masr: the station roads run z 0 to 300 between the platform faces.
        for (float z = 20f; z <= 290f; z += 27f)
        {
            for (int side = -1; side <= 1; side += 2)
                Pole(root.transform, new Vector3(side * 27f, 0f, z), 0f, true, true);
        }

        // Al-Hadra's yard, 2,352 m to 2,552 m.
        for (float s = 2370f; s <= 2540f; s += 34f)
        {
            var p = AlexandriaPath.At(s, 0f, 0f);
            var at = new Vector3(p.x + offsetX, 0f, p.z + offsetZ);
            Pole(root.transform, at + Across(s) * 11f, AlexandriaPath.Heading(s), true, false);
        }

        // Sidi Gaber's platforms, 4,354 m to 4,723 m along the line.
        for (float s = 4370f; s <= 4710f; s += 34f)
        {
            var p = AlexandriaPath.At(s, 0f, 0f);
            var at = new Vector3(p.x + offsetX, 0f, p.z + offsetZ);
            Pole(root.transform, at + Across(s) * 11f, AlexandriaPath.Heading(s), true, false);
        }

        // The corridor itself: one side at a time, every 60 m, no real light on these.
        for (float s = 320f; s < AlexandriaPath.Length - 20f; s += 60f)
        {
            if (s > 2350f && s < 2560f) continue;   // the yard has its own
            if (s > 4350f) break;                   // Sidi Gaber has its own
            var p = AlexandriaPath.At(s, 0f, 0f);
            var at = new Vector3(p.x + offsetX, 0f, p.z + offsetZ);
            int side = ((int)(s / 60f) % 2 == 0) ? 1 : -1;
            Pole(root.transform, at + Across(s) * (7.5f * side), AlexandriaPath.Heading(s), false, false);
        }

        Debug.Log("[POLES] lighting poles built: " + polesPlaced + " poles, " + lightsPlaced + " real lights");
    }

    static Vector3 Across(float s)
    {
        float rad = AlexandriaPath.Heading(s) * Mathf.Deg2Rad;
        return new Vector3(Mathf.Cos(rad), 0f, -Mathf.Sin(rad));
    }

    static void Pole(Transform parent, Vector3 at, float heading, bool withLight, bool warm)
    {
        var rot = Quaternion.Euler(0f, heading, 0f);

        Box(parent, at + Vector3.up * 4.5f, new Vector3(0.22f, 9f, 0.22f), rot, poleMetal);
        Box(parent, at + Vector3.up * 9.1f, new Vector3(1.1f, 0.16f, 0.4f), rot, poleMetal);

        var head = GameObject.CreatePrimitive(PrimitiveType.Cube);
        head.name = "lamp head";
        head.transform.SetParent(parent, false);
        head.transform.position = at + Vector3.up * 8.85f;
        head.transform.rotation = rot;
        head.transform.localScale = new Vector3(0.75f, 0.22f, 0.32f);
        var headCollider = head.GetComponent<Collider>();
        if (headCollider != null) Object.DestroyImmediate(headCollider);
        head.GetComponent<Renderer>().sharedMaterial = lampHead;
        polesPlaced++;

        if (!withLight) return;

        var lightGo = new GameObject("lamp light");
        lightGo.transform.SetParent(parent, false);
        lightGo.transform.position = at + Vector3.up * 7.6f;
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Point;
        // He looked at the night frames and said the lighting was wrong: huge flat yellow pools
        // across the grass and the platform with hard blotchy edges, and grass that read as
        // luminous yellow-green instead of grass at night. Thirty metres of range at 85 candela from
        // seven metres up is what made those pools. Sixteen metres at 40 keeps a pool under the lamp
        // and leaves the ground dark between them, which is what a station at night is.
        light.range = 16f;
        light.intensity = 40f;
        // Less yellow than before: the yellow was tinting the grass green-yellow across the frame.
        // Misr keeps its warmer tone, the corridor a whiter one.
        light.color = warm ? new Color(1f, 0.86f, 0.55f) : new Color(1f, 0.90f, 0.74f);
        light.shadows = LightShadows.None;
        light.enabled = false;          // night switches these on
        lightsPlaced++;
    }

    static void Box(Transform parent, Vector3 centre, Vector3 size, Quaternion rot, Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "pole";
        go.transform.SetParent(parent, false);
        go.transform.position = centre;
        go.transform.rotation = rot;
        go.transform.localScale = size;
        var collider = go.GetComponent<Collider>();
        if (collider != null) Object.DestroyImmediate(collider);
        go.GetComponent<Renderer>().sharedMaterial = material;
    }

    static Material Plain(Color colour, float smoothness)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var material = new Material(shader);
        material.SetColor("_BaseColor", colour);
        material.SetColor("_Color", colour);
        material.SetFloat("_Smoothness", smoothness);
        material.SetFloat("_Metallic", 0f);
        return material;
    }
}
