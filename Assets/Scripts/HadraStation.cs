using UnityEngine;
using System.Collections.Generic;

// Al-Hadra, built to his reference video.
//
// What the video shows, in the order the eye reads it: the line runs in a cutting with a high brown
// earth bank on the left, grass along its crest and a road above it with a blue handrail; on the
// right the ground falls away into a wide green weedy yard crossed by worn dirt paths, with sidings
// fanning off the running pair and curving away; at the far end on the right stands the diesel
// workshop - a tall blue shed with a big dark opening, a smaller blue annexe beside it - and behind
// it the city, hazy, tall towers. A signal gantry with two black heads spans the tracks before the
// shed, and a tall grey concrete mast stands on the right.
//
// Every piece here is placed by distance along the corridor and metres to the right of it, so the
// whole station moves with the alignment instead of being pinned to world coordinates.
public static class HadraStation
{
    // The stretch the station occupies. The workshop sits at 2,075 m, where the map has the
    // turntable, and the platforms at 2,452 m where the map has Al-Hadra's own station node.
    const float From = 1880f;
    const float To = 2620f;
    const float PlatformFrom = 2395f;
    const float PlatformTo = 2510f;
    const float WorkshopS = 2075f;
    const float WorkshopLateral = 42f;

    // His own photographs, handed in by the scene builder the same way the ballast and the grass are
    // handed to the track and the verges. A colour alone is what made the first pass read as a lawn.
    public static Texture2D BallastTexture;
    public static Texture2D GrassTexture;
    public static Texture2D ConcreteTexture;

    static Material dirt, grass, grassDark, concrete, concreteDark, railingBlue, shedBlue, shedBlueDark,
        shedRoof, opening, steel, asphalt, cityBeige, cityGrey, white, earth, ballast, coping, paint;

    public static void Build(Transform parent)
    {
        Materials();

        var root = new GameObject("Al-Hadra station");
        root.transform.SetParent(parent, false);

        CuttingBank(root.transform);
        BallastShoulders(root.transform);
        Cess(root.transform);
        CableTrough(root.transform);
        MarkerPosts(root.transform);
        CrestRail(root.transform);
        RoadAbove(root.transform);
        Yard(root.transform);
        Platforms(root.transform);
        Workshop(root.transform);
        Annexe(root.transform);
        Gantry(root.transform);
        ConcreteMast(root.transform);
        City(root.transform);

        Debug.Log("[HADRA] built the cutting bank, crest rail and road, the yard with its paths, the "
                  + "workshop shed and its annexe, the signal gantry, the concrete mast and the city "
                  + "behind, from " + From.ToString("F0") + " m to " + To.ToString("F0") + " m");
    }

    // A point on the corridor: s metres along it, lateral metres to the right of its centre, height
    // above the rail base. The corridor's own centre is offset from the raw path the same way the
    // track and the Sidi Gaber station are, so everything here lines up with the rails.
    static Vector3 P(float s, float lateral, float height)
    {
        var origin = AlexandriaPath.At(300f, 0f, 0f);
        var p = AlexandriaPath.At(s, lateral, height);
        return new Vector3(p.x + (8.55f - origin.x), p.y, p.z + (300f - origin.z));
    }

    static Quaternion R(float s)
    {
        return Quaternion.Euler(0f, AlexandriaPath.Heading(s), 0f);
    }

    // The high earth bank on the left, as one mesh: a profile swept along the corridor, so it follows
    // the curve instead of standing in straight segments beside it. Its top is grass and the cut face
    // is the brown of the video.
    static void CuttingBank(Transform parent)
    {
        // lateral, height: out from the cess, up the cut face, then the flat grassy top.
        // Steep, and close to the cess: the video's bank is a cut face a few metres from the rails,
        // not a gentle slope in a field.
        float[,] profile = { { -6.5f, 0f }, { -9f, 4.5f }, { -13f, 7.5f }, { -20f, 8.6f }, { -30f, 8.8f } };
        int rows = profile.GetLength(0);
        const float step = 6f;
        int cols = Mathf.CeilToInt((To - From) / step) + 1;

        var verts = new List<Vector3>();
        var norms = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();
        for (int c = 0; c < cols; c++)
        {
            float s = Mathf.Lerp(From, To, c / (float)(cols - 1));
            // The crest wanders: a straight edge was the giveaway that this was a sheet, not a cut.
            float jitter = Mathf.PerlinNoise(c * 0.37f, 3.7f) - 0.5f;
            for (int r = 0; r < rows; r++)
            {
                float lateral = profile[r, 0];
                float height = profile[r, 1];
                if (r >= rows - 2)
                {
                    lateral += jitter * 1.6f;
                    height += jitter * 0.7f;
                }
                verts.Add(P(s, lateral, height));
                uvs.Add(new Vector2(c * 0.25f, r * 0.5f));
                norms.Add(Vector3.up);
            }
        }
        for (int c = 0; c < cols - 1; c++)
        {
            for (int r = 0; r < rows - 1; r++)
            {
                int a = c * rows + r, b = a + rows, d = a + 1, e = b + 1;
                tris.Add(a); tris.Add(d); tris.Add(b);
                tris.Add(b); tris.Add(d); tris.Add(e);
            }
        }
        var mesh = new Mesh { name = "hadra bank" };
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        var go = new GameObject("Al-Hadra cutting bank");
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = earth;

        // The grass along the top, laid just over the earth so the crest reads green the way the
        // video's does.
        var top = new MeshBuilder { tile = 6f };
        for (int c = 0; c < cols - 1; c++)
        {
            float s0 = Mathf.Lerp(From, To, c / (float)(cols - 1));
            float s1 = Mathf.Lerp(From, To, (c + 1) / (float)(cols - 1));
            // The same jitter the earth below uses, so the grass follows the crest instead of lying
            // on it like a lid.
            float j0 = Mathf.PerlinNoise(c * 0.37f, 3.7f) - 0.5f;
            float j1 = Mathf.PerlinNoise((c + 1) * 0.37f, 3.7f) - 0.5f;
            top.Quad(P(s0, -20f + j0 * 1.6f, 8.62f + j0 * 0.7f), P(s0, -30f + j0 * 1.6f, 8.82f + j0 * 0.7f),
                     P(s1, -30f + j1 * 1.6f, 8.82f + j1 * 0.7f), P(s1, -20f + j1 * 1.6f, 8.62f + j1 * 0.7f));
            top.Quad(P(s0, -9f + j0 * 0.8f, 4.54f + j0 * 0.4f), P(s0, -13f + j0 * 1.2f, 7.54f + j0 * 0.5f),
                     P(s1, -13f + j1 * 1.2f, 7.54f + j1 * 0.5f), P(s1, -9f + j1 * 0.8f, 4.54f + j1 * 0.4f));
        }
        top.Build("Al-Hadra bank grass", parent, grass);
    }

    // The blue handrail along the crest, which is the one bright line in the video's left side.
    static void CrestRail(Transform parent)
    {
        var rail = new MeshBuilder();
        const float lateral = -21.2f;
        const float height = 8.7f;
        for (float s = From; s < To; s += 4f)
        {
            rail.Box(P(s, lateral, height + 0.55f), new Vector3(0.08f, 1.1f, 0.08f), R(s));
        }
        for (float s = From; s < To; s += 4f)
        {
            float s1 = Mathf.Min(s + 4f, To);
            var a = P(s, lateral, height + 1.05f);
            var b = P(s1, lateral, height + 1.05f);
            rail.Beam(a, b, 0.06f, 0.06f);
            var c = P(s, lateral, height + 0.6f);
            var d = P(s1, lateral, height + 0.6f);
            rail.Beam(c, d, 0.05f, 0.05f);
        }
        rail.Build("Al-Hadra crest rail", parent, railingBlue);
    }

    // The road above the bank, with the traffic the video shows passing along it. The vehicles are
    // boxes: they are 30 m above the line and read as traffic from the train, which is all they are
    // for.
    static void RoadAbove(Transform parent)
    {
        var road = new MeshBuilder();
        for (float s = From; s < To; s += 6f)
        {
            float s1 = Mathf.Min(s + 6f, To);
            road.Quad(P(s, -30.5f, 8.85f), P(s, -41f, 8.85f), P(s1, -41f, 8.85f), P(s1, -30.5f, 8.85f));
        }
        road.Build("Al-Hadra road above", parent, asphalt);

        var kerb = new MeshBuilder();
        for (float s = From; s < To; s += 6f)
        {
            kerb.Box(P(s + 3f, -30.2f, 9.0f), new Vector3(0.4f, 0.3f, 6f), R(s + 3f));
        }
        kerb.Build("Al-Hadra road kerb", parent, concrete);
    }

    // The yard on the right: flat green ground crossed by the worn dirt paths, which is what the
    // video shows between the sidings and the shed.
    static void Yard(Transform parent)
    {
        var ground = new MeshBuilder();
        for (float s = From; s < To; s += 6f)
        {
            float s1 = Mathf.Min(s + 6f, To);
            ground.Quad(P(s, 10f, 0.02f), P(s1, 10f, 0.02f), P(s1, 72f, 0.02f), P(s, 72f, 0.02f));
        }
        ground.Build("Al-Hadra yard", parent, grass);

        // Paths: two worn tracks through the grass, running from the sidings toward the shed.
        var paths = new MeshBuilder();
        for (float s = 1990f; s < 2200f; s += 6f)
        {
            float s1 = Mathf.Min(s + 6f, 2200f);
            paths.Quad(P(s, 26f, 0.05f), P(s1, 26f, 0.05f), P(s1, 28.2f, 0.05f), P(s, 28.2f, 0.05f));
            paths.Quad(P(s, 38f, 0.05f), P(s1, 38f, 0.05f), P(s1, 39.6f, 0.05f), P(s, 39.6f, 0.05f));
        }
        paths.Build("Al-Hadra paths", parent, dirt);
    }

    // The diesel workshop: the tall blue shed the video's whole right side is about. Long walls, a
    // curved roof, and one big dark opening facing the tracks with an arched head, which is what
    // makes it read as a shed a locomotive goes into rather than a blue box.
    static void Workshop(Transform parent)
    {
        const float halfLength = 54f;
        const float halfWidth = 11f;
        const float height = 14f;
        var rot = R(WorkshopS);
        var centre = P(WorkshopS, WorkshopLateral, 0f);
        var along = rot * Vector3.forward;
        var across = rot * Vector3.right;

        var shell = new MeshBuilder();
        // Side walls, standing on the ground either side of the shed's own road.
        foreach (int side in new[] { -1, 1 })
        {
            var c = centre + across * (halfWidth * side) + Vector3.up * (height * 0.5f);
            shell.Box(c, new Vector3(0.5f, height, halfLength * 2f), rot);
        }
        // The two ends, built as piers either side of the opening rather than as solid walls: a wall
        // across the end would have covered the very opening the shed is for.
        const float openHalf = 6f;
        const float openHeight = 8f;
        foreach (float endSign in new[] { -1f, 1f })
        {
            foreach (int side in new[] { -1, 1 })
            {
                float from = side * openHalf, to = side * halfWidth;
                float width = Mathf.Abs(to - from);
                var c = centre + along * (halfLength * endSign)
                        + across * ((from + to) * 0.5f) + Vector3.up * (height * 0.5f);
                shell.Box(c, new Vector3(width, height, 0.5f), rot);
            }
            // The gable above the crown of the arch.
            var gable = centre + along * (halfLength * endSign) + Vector3.up * (height + 0.9f);
            shell.Box(gable, new Vector3(openHalf * 2f, 1.8f, 0.5f), rot);
        }
        shell.Build("Al-Hadra workshop walls", parent, shedBlue);

        // The roof: a shallow curve, made from the same profile the video's shed has, a little
        // lighter than the walls.
        var roof = new MeshBuilder();
        const int ribs = 9;
        for (int i = 0; i < ribs; i++)
        {
            float t0 = i / (float)ribs, t1 = (i + 1) / (float)ribs;
            float x0 = Mathf.Lerp(-halfWidth - 0.6f, halfWidth + 0.6f, t0);
            float x1 = Mathf.Lerp(-halfWidth - 0.6f, halfWidth + 0.6f, t1);
            float y0 = height + 2.6f * Mathf.Sin(t0 * Mathf.PI);
            float y1 = height + 2.6f * Mathf.Sin(t1 * Mathf.PI);
            var a = centre + across * x0 + along * halfLength + Vector3.up * y0;
            var b = centre + across * x1 + along * halfLength + Vector3.up * y1;
            var c = centre + across * x1 - along * halfLength + Vector3.up * y1;
            var d = centre + across * x0 - along * halfLength + Vector3.up * y0;
            roof.Quad(a, b, c, d);
        }
        roof.Build("Al-Hadra workshop roof", parent, shedRoof);

        // Ribs across the roof, following its curve, because the video's roof is ribbed and a plain
        // curved sheet reads as plastic.
        var ribsMesh = new MeshBuilder { tile = 2f };
        for (float along0 = -halfLength + 2f; along0 <= halfLength - 2f; along0 += 4f)
        {
            for (int i = 0; i < ribs - 1; i++)
            {
                float t0 = i / (float)ribs, t1 = (i + 1) / (float)ribs;
                float x0 = Mathf.Lerp(-halfWidth - 0.6f, halfWidth + 0.6f, t0);
                float x1 = Mathf.Lerp(-halfWidth - 0.6f, halfWidth + 0.6f, t1);
                float y0 = height + 2.6f * Mathf.Sin(t0 * Mathf.PI) + 0.08f;
                float y1 = height + 2.6f * Mathf.Sin(t1 * Mathf.PI) + 0.08f;
                var a = centre + across * x0 + along * along0 + Vector3.up * y0;
                var b = centre + across * x1 + along * along0 + Vector3.up * y1;
                ribsMesh.Beam(a, b, 0.16f, 0.16f);
            }
        }
        ribsMesh.Build("Al-Hadra workshop roof ribs", parent, shedBlueDark);

        // The inside of the shed, so the openings show a floor and a back wall receding into the
        // dark instead of a black panel pasted over the end.
        var inside = new MeshBuilder { tile = 4f };
        inside.Quad(centre + across * -halfWidth + Vector3.up * 0.02f + along * -halfLength,
                    centre + across * halfWidth + Vector3.up * 0.02f + along * -halfLength,
                    centre + across * halfWidth + Vector3.up * 0.02f + along * halfLength,
                    centre + across * -halfWidth + Vector3.up * 0.02f + along * halfLength);
        // The two inner faces, wound to look into the shed.
        inside.Quad(centre + across * -halfWidth + along * -halfLength,
                    centre + across * -halfWidth + along * -halfLength + Vector3.up * height,
                    centre + across * -halfWidth + along * halfLength + Vector3.up * height,
                    centre + across * -halfWidth + along * halfLength);
        inside.Quad(centre + across * halfWidth + along * halfLength,
                    centre + across * halfWidth + along * halfLength + Vector3.up * height,
                    centre + across * halfWidth + along * -halfLength + Vector3.up * height,
                    centre + across * halfWidth + along * -halfLength);
        // A back wall twenty metres in from the far end, so the shed has depth rather than a tunnel.
        var back = centre + along * (halfLength - 20f);
        inside.Quad(back + across * -halfWidth, back + across * halfWidth,
                    back + across * halfWidth + Vector3.up * height,
                    back + across * -halfWidth + Vector3.up * height);
        inside.Build("Al-Hadra workshop inside", parent, concrete);

        // The openings: a dark face with an arched head at each end, because the video's shed is a
        // through shed and a locomotive goes in one end and out the other. The arch is a fan of thin
        // panels so it reads as a curve rather than a step.
        var dark = new MeshBuilder();
        foreach (float endSign in new[] { -1f, 1f })
        {
            var face = centre + along * (halfLength - 0.4f) * endSign;
            var left = face - across * openHalf;
            var right = face + across * openHalf;
            var leftTop = left + Vector3.up * openHeight;
            var rightTop = right + Vector3.up * openHeight;
            var leftLow = left + Vector3.up * 0.1f;
            var rightLow = right + Vector3.up * 0.1f;
            // Wound so the face looks out of the shed at that end.
            if (endSign < 0f) dark.Quad(leftTop, rightTop, rightLow, leftLow);
            else dark.Quad(leftLow, rightLow, rightTop, leftTop);

            const int fan = 8;
            for (int i = 0; i < fan; i++)
            {
                float a0 = Mathf.PI * i / fan, a1 = Mathf.PI * (i + 1) / fan;
                var p0 = face + across * (openHalf * Mathf.Cos(a0)) + Vector3.up * (openHeight + openHalf * Mathf.Sin(a0));
                var p1 = face + across * (openHalf * Mathf.Cos(a1)) + Vector3.up * (openHeight + openHalf * Mathf.Sin(a1));
                if (endSign < 0f) dark.Quad(rightTop, p1, p0, leftTop);
                else dark.Quad(leftTop, p0, p1, rightTop);
            }
        }
        dark.Build("Al-Hadra workshop opening", parent, opening);

        Debug.Log("[HADRA] workshop shed at " + centre.ToString("F1") + ", " + (halfLength * 2f)
                  + " m long, " + (halfWidth * 2f) + " m wide, " + height + " m to the eaves");
    }

    // The smaller blue shed beside it, which the video shows to the right of the big one.
    static void Annexe(Transform parent)
    {
        const float s = 2148f;
        const float lateral = 50f;
        var rot = R(s);
        var centre = P(s, lateral, 0f);
        var shell = new MeshBuilder();
        shell.Box(centre + Vector3.up * 4.5f, new Vector3(26f, 9f, 34f), rot);
        shell.Build("Al-Hadra annexe", parent, shedBlueDark);

        var roof = new MeshBuilder();
        roof.Box(centre + Vector3.up * 9.4f, new Vector3(27f, 0.8f, 35f), rot);
        roof.Build("Al-Hadra annexe roof", parent, shedRoof);

        var dark = new MeshBuilder();
        var along = rot * Vector3.forward;
        var across = rot * Vector3.right;
        dark.Quad(centre - across * 13.2f + along * -7f + Vector3.up * 0.2f,
                  centre - across * 13.2f + along * 7f + Vector3.up * 0.2f,
                  centre - across * 13.2f + along * 7f + Vector3.up * 6f,
                  centre - across * 13.2f + along * -7f + Vector3.up * 6f);
        dark.Build("Al-Hadra annexe opening", parent, opening);
    }

    // The signal gantry: two black heads on a beam across the running pair, on grey posts, with the
    // walkway between them that the video shows.
    static void Gantry(Transform parent)
    {
        const float s = 2565f;
        var rot = R(s);
        var steelMesh = new MeshBuilder();
        var headMesh = new MeshBuilder();
        // Both posts stand clear of every road, not in the six foot: the running pair is at +-2.3 m
        // with its rails out to +-3.02 m, the yard sidings at +-7.1 m. The near post is 9.6 m out and
        // the far one 11.4 m, so the nearest rail is 6.6 m away and nothing stands over the track but
        // the beam itself, which the train passes under.
        var left = P(s, -9.6f, 0f);
        var right = P(s, 11.4f, 0f);
        // The locomotive's highest point is 4.31 m above rail plus the 0.22 m station lift, so 4.53 m.
        // The beam sits at 8.4 m and the walkway under it at 8.05 m: 3.5 m of clearance over the roof.
        const float beamHeight = 8.4f;

        foreach (var foot in new[] { left, right })
        {
            steelMesh.Box(foot + Vector3.up * (beamHeight * 0.5f), new Vector3(0.35f, beamHeight, 0.35f), rot);
        }
        var span = right - left;
        var alongSpan = Quaternion.LookRotation(span.normalized, Vector3.up);
        // A lattice truss, which is what his photographs of this line show: two chords with lacing
        // between them and a walkway on the underside, not a single rolled beam.
        steelMesh.Box((left + right) * 0.5f + Vector3.up * beamHeight,
                      new Vector3(span.magnitude, 0.22f, 0.22f), alongSpan);
        steelMesh.Box((left + right) * 0.5f + Vector3.up * (beamHeight - 0.9f),
                      new Vector3(span.magnitude, 0.22f, 0.22f), alongSpan);
        for (float d = 1.5f; d < span.magnitude - 1f; d += 1.5f)
        {
            var at = left + span.normalized * d;
            // The lacing alternates, so the two chords are tied together the way a truss is.
            var tilt = ((int)(d / 1.5f) % 2 == 0) ? 1f : -1f;
            var dir = (Vector3.up * 0.9f + span.normalized * 0.75f * tilt).normalized;
            steelMesh.Box(at + Vector3.up * (beamHeight - 0.45f),
                          new Vector3(0.10f, dir.magnitude * 1.2f, 0.10f),
                          Quaternion.FromToRotation(Vector3.up, dir) * alongSpan);
            steelMesh.Box(at + Vector3.up * (beamHeight - 0.9f),
                          new Vector3(0.10f, 0.9f, 0.10f), alongSpan);
        }
        // The walkway and its railing.
        steelMesh.Box((left + right) * 0.5f + Vector3.up * (beamHeight - 1.0f),
                      new Vector3(span.magnitude, 0.10f, 1.2f), alongSpan);
        foreach (float railY in new[] { 0.45f, 0.95f })
            steelMesh.Box((left + right) * 0.5f + Vector3.up * (beamHeight - 1.0f + railY) + Vector3.forward * 0.55f,
                          new Vector3(span.magnitude, 0.06f, 0.06f), alongSpan);

        foreach (float lateral in new[] { 1.2f, 4.6f })
        {
            var at = P(s, lateral, 0f) + Vector3.up * (beamHeight + 0.85f);
            headMesh.Box(at, new Vector3(0.7f, 1.7f, 0.45f), rot);
            steelMesh.Box(at - Vector3.up * 1.0f, new Vector3(0.16f, 1.4f, 0.16f), rot);
            // The lens in this head is built and driven by Signals.cs, which puts a three aspect head
            // in the face of each of these two, so the gantry's green is the same green as the rest of
            // the line and changes with the block like every other signal.
        }
        steelMesh.Build("Al-Hadra gantry", parent, steel);
        headMesh.Build("Al-Hadra signal heads", parent, opening);
    }

    // The tall grey concrete mast on the right that stands above the yard in the video.
    static void ConcreteMast(Transform parent)
    {
        var mesh = new MeshBuilder();
        const float s = 2500f;
        var foot = P(s, 13.5f, 0f);
        var rot = R(s);
        mesh.Box(foot + Vector3.up * 7.5f, new Vector3(0.5f, 15f, 0.5f), rot);
        mesh.Box(foot + Vector3.up * 12.5f, new Vector3(3.4f, 0.25f, 0.25f), rot);
        mesh.Box(foot + Vector3.up * 10.5f, new Vector3(2.4f, 0.22f, 0.22f), rot);
        mesh.Build("Al-Hadra concrete mast", parent, concrete);
    }

    // The city behind the shed: tall blocks, far enough back that the fog does the haze the video
    // has. They are the skyline of the reference, not the lineside blocks the map carries.
    static void City(Transform parent)
    {
        var beige = new MeshBuilder();
        var grey = new MeshBuilder();
        float[,] blocks =
        {
            { 2190f, 190f, 26f, 22f, 34f }, { 2215f, 235f, 20f, 20f, 44f },
            { 2240f, 285f, 30f, 26f, 52f }, { 2265f, 215f, 22f, 18f, 30f },
            { 2290f, 340f, 34f, 30f, 58f }, { 2320f, 255f, 24f, 24f, 38f },
            { 2350f, 305f, 28f, 22f, 46f }, { 2380f, 380f, 38f, 34f, 62f },
            { 2410f, 240f, 20f, 18f, 28f }, { 2440f, 325f, 30f, 26f, 50f },
            { 2470f, 400f, 40f, 36f, 64f }, { 2500f, 270f, 24f, 22f, 36f },
            { 2530f, 350f, 32f, 28f, 54f }, { 2560f, 290f, 26f, 24f, 42f },
            { 2590f, 370f, 34f, 30f, 58f }, { 2620f, 240f, 22f, 20f, 32f },
            { 2100f, -150f, 28f, 24f, 36f }, { 2180f, -210f, 32f, 28f, 46f },
            { 2260f, -175f, 24f, 22f, 34f }, { 2340f, -240f, 30f, 26f, 50f },
        };
        for (int i = 0; i < blocks.GetLength(0); i++)
        {
            float s = blocks[i, 0], lateral = blocks[i, 1], w = blocks[i, 2], d = blocks[i, 3], h = blocks[i, 4];
            var at = P(s, lateral, h * 0.5f);
            var box = (i % 2 == 0) ? beige : grey;
            box.Box(at, new Vector3(w, h, d), R(s));
        }
        beige.Build("Al-Hadra city", parent, cityBeige);
        grey.Build("Al-Hadra city grey", parent, cityGrey);
    }

    // The ballast each side of the running pair, in his own ballast photograph, tapering down into
    // the cess instead of ending in a straight line on a lawn.
    static void BallastShoulders(Transform parent)
    {
        var bed = new MeshBuilder { tile = 3f };
        for (float s = From; s < To; s += 6f)
        {
            float s1 = Mathf.Min(s + 6f, To);
            foreach (int side in new[] { -1, 1 })
            {
                bed.Quad(P(s, side * 1.6f, 0.20f), P(s1, side * 1.6f, 0.20f),
                         P(s1, side * 5.2f, 0.15f), P(s, side * 5.2f, 0.15f));
                bed.Quad(P(s, side * 5.2f, 0.15f), P(s1, side * 5.2f, 0.15f),
                         P(s1, side * 6.6f, 0.02f), P(s, side * 6.6f, 0.02f));
            }
        }
        bed.Build("Al-Hadra ballast shoulders", parent, ballast);
    }

    // The cess: the walkway beside the ballast, in concrete, which is what the video's line has
    // between the ballast and the bank.
    static void Cess(Transform parent)
    {
        var walk = new MeshBuilder { tile = 5f };
        for (float s = From; s < To; s += 6f)
        {
            float s1 = Mathf.Min(s + 6f, To);
            foreach (int side in new[] { -1, 1 })
            {
                walk.Quad(P(s, side * 6.6f, 0.03f), P(s1, side * 6.6f, 0.03f),
                          P(s1, side * 7.6f, 0.03f), P(s, side * 7.6f, 0.03f));
            }
        }
        walk.Build("Al-Hadra cess", parent, concrete);
    }

    // The cable trough along the cess, which is the long low concrete run every real line has.
    static void CableTrough(Transform parent)
    {
        var trough = new MeshBuilder { tile = 3f };
        for (float s = From; s < To; s += 6f)
        {
            trough.Box(P(s + 3f, -6.9f, 0.22f), new Vector3(0.55f, 0.36f, 6f), R(s + 3f));
        }
        trough.Build("Al-Hadra cable trough", parent, concreteDark);
    }

    // Marker posts down the cess, so the line reads as measured rather than empty.
    static void MarkerPosts(Transform parent)
    {
        var posts = new MeshBuilder();
        for (float s = From; s < To; s += 50f)
        {
            posts.Box(P(s, -7.2f, 0.6f), new Vector3(0.12f, 1.2f, 0.12f), R(s));
            posts.Box(P(s, -7.2f, 1.05f), new Vector3(0.16f, 0.22f, 0.16f), R(s));
        }
        posts.Build("Al-Hadra marker posts", parent, paint);
    }

    // The two platforms: a deck with a coping stone along the face, the white line along the edge
    // that every Egyptian platform has, and benches that are benches rather than boxes.
    static void Platforms(Transform parent)
    {
        var deck = new MeshBuilder { tile = 3f };
        var stone = new MeshBuilder { tile = 2f };
        var line = new MeshBuilder();
        var seats = new MeshBuilder();

        foreach (int side in new[] { -1, 1 })
        {
            // 5.5 m out, not 4.5: the deck is 3 m wide, so its face used to land at 3.0 m from the
            // centre line, which is where the outer running rail is (3.02 m). The platform was built
            // on top of the rail. A real platform face stands about 1.7 m from the running rail,
            // which here is 4.0 m from the centre line, so the deck is centred at 5.5 m.
            float centreLateral = side * 5.5f;
            for (float s = PlatformFrom; s < PlatformTo; s += 4f)
            {
                float s1 = Mathf.Min(s + 4f, PlatformTo);
                float mid = (s + s1) * 0.5f;
                var rot = R(mid);
                // The deck: a solid block, so it has a face as well as a top.
                deck.Box(P(mid, centreLateral, 0.36f), new Vector3(3.0f, 0.72f, s1 - s), rot);
                // Coping along the track face, a little proud and a little lighter.
                stone.Box(P(mid, side * 4.25f, 0.76f), new Vector3(0.55f, 0.10f, s1 - s), rot);
                // The white line, set back from the edge the way the real ones are.
                line.Box(P(mid, side * 4.75f, 0.735f), new Vector3(0.12f, 0.03f, s1 - s), rot);
            }

            for (float s = PlatformFrom + 12f; s < PlatformTo - 8f; s += 34f)
            {
                var rot = R(s);
                var at = P(s, centreLateral + side * 0.9f, 0f);
                var along = rot * Vector3.forward;
                var across = rot * Vector3.right;
                seats.Box(at + Vector3.up * 0.45f, new Vector3(0.55f, 0.06f, 1.7f), rot);      // seat
                seats.Box(at + Vector3.up * 0.75f - across * 0.24f * side, new Vector3(0.06f, 0.55f, 1.7f), rot); // back
                foreach (float end in new[] { -0.7f, 0.7f })
                    seats.Box(at + along * end + Vector3.up * 0.22f, new Vector3(0.45f, 0.44f, 0.08f), rot);
            }
        }
        deck.Build("Al-Hadra platform deck", parent, concrete);
        stone.Build("Al-Hadra platform coping", parent, coping);
        line.Build("Al-Hadra platform edge line", parent, paint);
        seats.Build("Al-Hadra platform seats", parent, dirt);
        Debug.Log("[HADRA] platforms from " + PlatformFrom.ToString("F0") + " m to "
                  + PlatformTo.ToString("F0") + " m, 3 m wide, coping and edge line along the face");
    }

    static void Materials()
    {
        if (dirt != null) return;
        dirt = Textured("hadra dirt path", new Color(0.62f, 0.50f, 0.36f), 0.05f, GrassTexture);
        grass = Textured("hadra grass", new Color(0.78f, 0.82f, 0.70f), 0.05f, GrassTexture);
        earth = Textured("hadra earth", new Color(0.72f, 0.56f, 0.40f), 0.04f, GrassTexture);
        ballast = Textured("hadra ballast", new Color(0.85f, 0.85f, 0.85f), 0.08f, BallastTexture);
        coping = Textured("hadra coping", new Color(0.92f, 0.91f, 0.88f), 0.20f, ConcreteTexture);
        paint = Plain(new Color(0.93f, 0.93f, 0.90f), 0.30f);
        paint.name = "hadra edge line";
        grassDark = Plain(new Color(0.24f, 0.33f, 0.14f), 0.05f);
        concrete = Textured("hadra concrete", new Color(0.80f, 0.79f, 0.75f), 0.10f, ConcreteTexture);
        concreteDark = Plain(new Color(0.48f, 0.47f, 0.44f), 0.10f);
        railingBlue = Plain(new Color(0.18f, 0.34f, 0.58f), 0.30f);
        railingBlue.name = "hadra railing";
        shedBlue = Plain(new Color(0.13f, 0.33f, 0.62f), 0.25f);
        shedBlue.name = "hadra shed blue";
        shedBlueDark = Plain(new Color(0.10f, 0.24f, 0.46f), 0.25f);
        shedRoof = Plain(new Color(0.55f, 0.62f, 0.68f), 0.30f);
        shedRoof.name = "hadra shed roof";
        opening = Plain(new Color(0.05f, 0.05f, 0.06f), 0.05f);
        opening.name = "hadra opening";
        steel = Plain(new Color(0.44f, 0.45f, 0.46f), 0.35f);
        asphalt = Textured("hadra asphalt", new Color(0.34f, 0.34f, 0.35f), 0.10f, ConcreteTexture);
        cityBeige = Plain(new Color(0.62f, 0.58f, 0.50f), 0.05f);
        cityGrey = Plain(new Color(0.52f, 0.53f, 0.54f), 0.05f);
        white = Plain(new Color(0.85f, 0.85f, 0.83f), 0.10f);
    }

    // The green the line's own signals show, lit rather than painted: the same colour and the same
    // brightness as the signal on the track, so the two read as the same kind of signal.
    static Material GreenLens()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var material = new Material(shader) { name = "hadra signal green" };
        var green = new Color(0.18f, 0.92f, 0.38f);
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", green);
        if (material.HasProperty("_Color")) material.SetColor("_Color", green);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.60f);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
        material.EnableKeyword("_EMISSION");
        if (material.HasProperty("_EmissionColor")) material.SetColor("_EmissionColor", green * 2.4f);
        material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        return material;
    }

    // A surface with his photograph on it, tiled by the mesh's own UVs in metres.
    static Material Textured(string name, Color tint, float smoothness, Texture2D texture)
    {
        var material = Plain(tint, smoothness);
        material.name = name;
        if (texture != null)
        {
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
            if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", texture);
        }
        return material;
    }

    static Material Plain(Color colour, float smoothness)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var material = new Material(shader);
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", colour);
        if (material.HasProperty("_Color")) material.SetColor("_Color", colour);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
        return material;
    }

    // One mesh per material, so a station made of a thousand small pieces is a handful of draw
    // calls on his phone rather than a thousand.
    class MeshBuilder
    {
        readonly List<Vector3> verts = new List<Vector3>();
        readonly List<Vector3> norms = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<int> tris = new List<int>();
        public float tile = 4f;

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            var normal = Vector3.Cross(b - a, c - a).normalized;
            int i = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
            for (int k = 0; k < 4; k++) norms.Add(normal);
            // UVs in metres over the texture's own repeat, so a surface carries his photograph at a
            // real scale instead of one stretched texel.
            float u = Vector3.Distance(a, b) / tile;
            float v = Vector3.Distance(a, d) / tile;
            uvs.Add(new Vector2(0f, 0f)); uvs.Add(new Vector2(u, 0f));
            uvs.Add(new Vector2(u, v)); uvs.Add(new Vector2(0f, v));
            tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
            tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
        }

        public void Box(Vector3 centre, Vector3 size, Quaternion rot)
        {
            var h = size * 0.5f;
            var c = new Vector3[8];
            for (int i = 0; i < 8; i++)
            {
                var local = new Vector3(((i & 1) == 0 ? -h.x : h.x),
                                        ((i & 2) == 0 ? -h.y : h.y),
                                        ((i & 4) == 0 ? -h.z : h.z));
                c[i] = centre + rot * local;
            }
            // Each face is wound counter clockwise seen from outside, so it faces out and is not
            // culled: the first version had every face inside out and the station was hollow.
            Face(c, 0, 2, 3, 1);   // -z
            Face(c, 4, 5, 7, 6);   // +z
            Face(c, 0, 1, 5, 4);   // -y
            Face(c, 2, 6, 7, 3);   // +y
            Face(c, 0, 4, 6, 2);   // -x
            Face(c, 1, 3, 7, 5);   // +x
        }

        void Face(Vector3[] c, int a, int b, int d, int e)
        {
            var normal = Vector3.Cross(c[b] - c[a], c[d] - c[a]).normalized;
            int i = verts.Count;
            verts.Add(c[a]); verts.Add(c[b]); verts.Add(c[d]); verts.Add(c[e]);
            for (int k = 0; k < 4; k++) norms.Add(normal);
            float u = Vector3.Distance(c[a], c[b]) / tile;
            float v = Vector3.Distance(c[a], c[e]) / tile;
            uvs.Add(new Vector2(0f, 0f)); uvs.Add(new Vector2(u, 0f));
            uvs.Add(new Vector2(u, v)); uvs.Add(new Vector2(0f, v));
            tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
            tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
        }

        // A thin beam between two points, for handrails and cross members.
        public void Beam(Vector3 a, Vector3 b, float width, float height)
        {
            var mid = (a + b) * 0.5f;
            var span = b - a;
            var rot = Quaternion.LookRotation(span.normalized, Vector3.up);
            Box(mid, new Vector3(width, height, span.magnitude), rot);
        }

        public GameObject Build(string name, Transform parent, Material material)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            return go;
        }
    }
}
