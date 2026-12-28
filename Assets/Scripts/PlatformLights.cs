using UnityEngine;
using System.Collections.Generic;

// The fluorescent tubes under the station canopies.
//
// He sent a night video of Sidi Gaber from the platform, and the thing that lights that platform is
// not the poles: it is continuous runs of tubes fixed along the soffit, following the platform for
// its whole length, and they are the brightest thing at the station at night. So they are built as
// one long lit strip per platform face, switched on with the night and off in daylight.
public static class PlatformLights
{
    static Material tubeMaterial;
    static int strips;

    public static void Build(Transform parent)
    {
        var root = new GameObject("Platform lights");
        root.transform.SetParent(parent, false);

        tubeMaterial = Plain();
        tubeMaterial.EnableKeyword("_EMISSION");
        tubeMaterial.SetColor("_EmissionColor", Color.black);

        var origin = AlexandriaPath.At(300f, 0f, 0f);
        float offsetX = 8.55f - origin.x;
        float offsetZ = 300f - origin.z;

        // Alexandria Masr: the two island platforms the train uses, from the forecourt end to the
        // end of the station roads.
        foreach (float x in new[] { -8.55f, 8.55f })
            Strip(root.transform, new Vector3(x, 4.6f, 150f), new Vector3(0.85f, 0.10f, 286f), Quaternion.identity);

        // Sidi Gaber: over each of its two platform pairs, following the alignment.
        foreach (float side in new[] { 0f, 14.8f })
        {
            const float from = 4360f, to = 4718f;
            float mid = (from + to) * 0.5f;
            var p = AlexandriaPath.At(mid, 0f, 0f);
            float heading = AlexandriaPath.Heading(mid);
            var rot = Quaternion.Euler(0f, heading, 0f);
            var across = rot * Vector3.right;
            var at = new Vector3(p.x + offsetX, 0f, p.z + offsetZ) + across * side + Vector3.up * 4.6f;
            Strip(root.transform, at, new Vector3(0.85f, 0.10f, to - from), rot);
        }

        Debug.Log("[TUBES] platform tube runs built: " + strips);
    }

    static void Strip(Transform parent, Vector3 centre, Vector3 size, Quaternion rot)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "platform tube";
        go.transform.SetParent(parent, false);
        go.transform.position = centre;
        go.transform.rotation = rot;
        go.transform.localScale = size;
        var collider = go.GetComponent<Collider>();
        if (collider != null) Object.DestroyImmediate(collider);
        go.GetComponent<Renderer>().sharedMaterial = tubeMaterial;
        strips++;
    }

    static Material Plain()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var material = new Material(shader);
        material.SetColor("_BaseColor", new Color(0.92f, 0.94f, 0.90f));
        material.SetColor("_Color", new Color(0.92f, 0.94f, 0.90f));
        material.SetFloat("_Smoothness", 0.2f);
        material.SetFloat("_Metallic", 0f);
        return material;
    }
}
