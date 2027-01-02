using UnityEngine;

// Kafr El-Dauwar, the first station past Sidi Gaber, at 26,900 m on the line.
//
// A country station, not a terminus: two side platforms on the double track, a modest two storey
// building with an arcade along the platform side, and a canopy over the middle of the west
// platform. It is built to the same rule as Misr, because that is the fault he raised there: the
// platform runs 300 m, longer than the 288 m train, so a train can stand at it whole.
//
// Everything is placed through AlexandriaPath, so it sits on the real alignment and on the bank the
// line runs on at that chainage, not on a flat guess.
public static class KafrStation
{
    const float StationS = 26900f;
    const float PlatformFrom = 26760f;      // 300 m of platform against a 288 m train
    const float PlatformTo = 27060f;
    const float TrackHalf = 2.1f;           // the double track is 4.2 m apart out here
    const float PlatformEdgeGap = 1.6f;     // platform edge to the nearest rail face
    const float PlatformWidth = 6.0f;
    const float PlatformRise = 0.95f;       // platform top above the rail head

    public static void Build(Transform parent)
    {
        float railY = AlexandriaScene.RailTopStation + AlexandriaPath.RailLift(StationS);
        float top = railY + PlatformRise;

        var deck = new FarmScene.Buf();
        var face = new FarmScene.Buf();
        var wall = new FarmScene.Buf();
        var roof = new FarmScene.Buf();
        var steel = new FarmScene.Buf();

        for (int side = -1; side <= 1; side += 2)
        {
            float centre = side * (TrackHalf + PlatformEdgeGap + PlatformWidth * 0.5f);
            Platform(deck, face, centre, railY, top);
            if (side < 0) Canopy(steel, roof, centre, railY);
        }
        // The building stands behind the platform, not on it: it is 11 m deep and the platform is 6 m
        // wide, so on the platform it would have put its far wall in the four foot.
        Building(wall, roof, -(TrackHalf + PlatformEdgeGap + PlatformWidth + 6.0f), railY);

        var deckMat = Material("kafr platform deck", new Color(0.63f, 0.61f, 0.57f));
        var faceMat = Material("kafr platform face", new Color(0.47f, 0.24f, 0.21f));
        var wallMat = Material("kafr station render", new Color(0.84f, 0.79f, 0.67f));
        var roofMat = Material("kafr station roof", new Color(0.38f, 0.26f, 0.22f));
        var steelMat = Material("kafr station steel", new Color(0.42f, 0.44f, 0.46f));

        deck.Build(parent, "kafr platform decks", deckMat, false);
        face.Build(parent, "kafr platform faces", faceMat, false);
        wall.Build(parent, "kafr station walls", wallMat, false);
        roof.Build(parent, "kafr station roofs", roofMat, false);
        steel.Build(parent, "kafr station steelwork", steelMat, false);

        Debug.Log("[KAFR] station at s " + StationS.ToString("F0") + ": platforms "
                  + (PlatformTo - PlatformFrom).ToString("F0") + " m, rail top y " + railY.ToString("F2")
                  + ", platform top y " + top.ToString("F2"));
    }

    static Quaternion Rot(float s) { return Quaternion.Euler(0f, AlexandriaPath.Heading(s), 0f); }

    static void Platform(FarmScene.Buf deck, FarmScene.Buf face, float lateral, float railY, float top)
    {
        float mid = (PlatformFrom + PlatformTo) * 0.5f;
        float length = PlatformTo - PlatformFrom;
        var rot = Rot(mid);
        // the walking surface, a slab on top
        deck.Box(AlexandriaPath.At(mid, lateral, top - 0.06f),
                 new Vector3(PlatformWidth, 0.12f, length), rot);
        // the sides, down to the bank: this is the face a train sees, and on Misr it is the red-pink
        face.Box(AlexandriaPath.At(mid, lateral, (railY - 0.4f + top - 0.06f) * 0.5f),
                 new Vector3(PlatformWidth - 0.12f, top - 0.06f - (railY - 0.4f), length - 0.1f), rot);
    }

    static void Building(FarmScene.Buf wall, FarmScene.Buf roof, float lateral, float railY)
    {
        const float length = 34f, depth = 11f, height = 7.2f;
        float s = StationS - 6f;
        var rot = Rot(s);
        var foot = AlexandriaPath.At(s, lateral, railY + PlatformRise);
        wall.Box(foot + Vector3.up * (height * 0.5f), new Vector3(depth, height, length), rot);
        // a low pitched roof: two slabs leaning off a ridge, which is what these buildings have
        float ridge = height + 2.2f;
        var across = rot * Vector3.right;
        var along = rot * Vector3.forward;
        for (int side = -1; side <= 1; side += 2)
        {
            var centre = foot + Vector3.up * (height + 1.1f) + across * (side * depth * 0.25f);
            roof.Box(centre, new Vector3(depth * 0.62f, 0.35f, length + 1.2f),
                     rot * Quaternion.Euler(0f, 0f, side * -22f));
        }
        // the arcade along the platform side: five piers and a lintel, so the front is not a blank wall
        for (int i = 0; i < 5; i++)
        {
            float along2 = -length * 0.5f + 4f + i * (length - 8f) / 4f;
            var at = foot + along * along2 + across * (depth * 0.5f - 0.6f);
            wall.Box(at + Vector3.up * (height * 0.45f), new Vector3(0.9f, height * 0.9f, 0.9f), rot);
        }
        wall.Box(foot + Vector3.up * (height + 0.35f) + across * (depth * 0.5f - 0.4f),
                 new Vector3(1.4f, 0.7f, length - 4f), rot);
    }

    static void Canopy(FarmScene.Buf steel, FarmScene.Buf roof, float lateral, float railY)
    {
        float from = StationS - 80f, to = StationS + 30f;
        float mid = (from + to) * 0.5f;
        var rot = Rot(mid);
        float height = railY + PlatformRise + 3.6f;
        // columns down the middle of the platform
        for (float s = from + 5f; s <= to - 5f; s += 12f)
        {
            var at = AlexandriaPath.At(s, lateral, railY + PlatformRise);
            steel.Box(at + Vector3.up * 1.8f, new Vector3(0.35f, 3.6f, 0.35f), Rot(s));
        }
        roof.Box(AlexandriaPath.At(mid, lateral, height + 0.25f),
                 new Vector3(6.4f, 0.3f, to - from), rot);
    }

    static Material Material(string name, Color colour)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var material = new Material(shader) { name = name };
        material.color = colour;
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", colour);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.12f);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
        return material;
    }
}
