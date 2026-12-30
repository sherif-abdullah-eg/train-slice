using UnityEngine;

// The fluorescent tubes under the station canopies.
//
// He sent a night video of Sidi Gaber from the platform, and what lights that platform is not the
// poles: it is runs of tubes fixed along the soffit, following the platform for its whole length.
// They are built as individual fittings with gaps between them, not one continuous bar, and only
// where the canopy actually covers the platform: a run that continued past the canopy end stood in
// the air as a bright white line with nothing over it, which is what the head-on frame caught.
public static class PlatformLights
{
    static Material tubeMaterial;      // white, at Sidi Gaber
    static Material tubeWarm;          // yellow, at Misr, as he asked
    static int strips;

    const float Height = 4.45f;      // just under the soffit
    const float Fitting = 3f;        // one tube fitting
    const float Gap = 1.6f;          // the dark soffit between fittings

    public static void Build(Transform parent)
    {
        var root = new GameObject("Platform lights");
        root.transform.SetParent(parent, false);

        tubeMaterial = Plain(new Color(0.92f, 0.94f, 0.90f));
        tubeMaterial.EnableKeyword("_EMISSION");
        tubeMaterial.SetColor("_EmissionColor", Color.black);

        // Misr's station lights are yellow: «وخلي أضواء محطة مصر صفراء».
        tubeWarm = Plain(new Color(1f, 0.86f, 0.45f));
        tubeWarm.name = "platform tube warm";
        tubeWarm.EnableKeyword("_EMISSION");
        tubeWarm.SetColor("_EmissionColor", Color.black);

        var origin = AlexandriaPath.At(300f, 0f, 0f);
        float offsetX = 8.55f - origin.x;
        float offsetZ = 300f - origin.z;

        // Alexandria Masr: over the two island platforms, from the forecourt end to where the
        // station's own canopy ends at z 190.
        foreach (float x in new[] { -8.55f, 8.55f })
            for (float z = 4f; z + Fitting < 184f; z += Fitting + Gap)
                Strip(root.transform, new Vector3(x, Height, z + Fitting * 0.5f),
                      new Vector3(0.42f, 0.09f, Fitting), Quaternion.identity, tubeWarm);

        // Sidi Gaber: over both of its platform pairs, under its canopy. Its roads stand at -1.9 and
        // +1.9 from the centre line and its second pair at 12.9 and 16.7, so the islands are at 0
        // and 14.8.
        //
        // The fitting's yaw comes from the path itself, not from AlexandriaPath.Heading: a bar laid
        // out with the heading came out at an angle to the rails (the audit measured it 0.85 to
        // 1.36 m from a road centre, which is what a three metre bar lying diagonally measures), and
        // turned a right angle from it the bar lay straight across the track. Taking the tangent
        // from two points on the path cannot be off by a convention.
        foreach (float side in new[] { 0f, 14.8f })
        {
            for (float s = 4400f; s + Fitting < 4660f; s += Fitting + Gap)
            {
                float mid = s + Fitting * 0.5f;
                var p = AlexandriaPath.At(mid, 0f, 0f);
                var behind = AlexandriaPath.At(mid - 3f, 0f, 0f);
                var ahead = AlexandriaPath.At(mid + 3f, 0f, 0f);
                var tangent = (ahead - behind).normalized;
                var rot = Quaternion.LookRotation(tangent, Vector3.up);
                var across = Vector3.Cross(Vector3.up, tangent).normalized;
                var at = new Vector3(p.x + offsetX, Height, p.z + offsetZ) + across * side;
                Strip(root.transform, at, new Vector3(0.42f, 0.09f, Fitting), rot, tubeMaterial);
                if (s < 4401f)
                    Debug.Log("[TUBES] run at " + side + " m: first fitting at " + at.ToString("F2")
                              + ", centre line there " + p.ToString("F2") + ", tangent " + tangent.ToString("F3"));
            }
        }

        Debug.Log("[TUBES] platform tube fittings built: " + strips + ", each " + Fitting
                  + " m with a " + Gap + " m gap, at " + Height + " m under the canopies");
    }

    static void Strip(Transform parent, Vector3 centre, Vector3 size, Quaternion rot, Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "platform tube";
        go.transform.SetParent(parent, false);
        go.transform.position = centre;
        go.transform.rotation = rot;
        go.transform.localScale = size;
        var collider = go.GetComponent<Collider>();
        if (collider != null) Object.DestroyImmediate(collider);
        go.GetComponent<Renderer>().sharedMaterial = material;
        strips++;
    }

    static Material Plain(Color colour)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var material = new Material(shader);
        material.SetColor("_BaseColor", colour);
        material.SetColor("_Color", colour);
        material.SetFloat("_Smoothness", 0.2f);
        material.SetFloat("_Metallic", 0f);
        return material;
    }
}
