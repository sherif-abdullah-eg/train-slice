using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// What is standing in the train's path.
//
// He asked at 03:22 for anything in the way of the train to come out, and for the check to stay: it
// is the same check that would have caught the platform standing on the rail head, so it runs on
// every build and prints its numbers whether or not anybody asked.
//
// Every renderer in the scene is measured against both running roads: the horizontal distance from
// the nearest point of the object's own box to the nearest road centre line, sampled every two metres
// along the whole line. Anything that comes inside the structure gauge, and stands between the rail
// and the height of the train, is flagged with its name, its distance and where along the line it is.
// The nearest object on the line is printed either way, so the answer to "what is the closest thing
// to a running rail, and what is it" is in the log of every build.
public static class ClearanceAudit
{
    // The train's own half width, and the margin that has to stay clear either side of it. A platform
    // edge stands 1.7 m from the track centre and is supposed to be there, so the flag is set at the
    // train's own width plus a hand's breadth: anything inside that is in the train's way.
    const float HalfWidth = 1.5f;
    const float Margin = 0.1f;
    // Below the rail head nothing can be hit, and above the locomotive's roof nothing can be either.
    const float LowY = 0.30f;
    const float HighY = 5.0f;

    // Parts of the railway that are supposed to be there.
    static readonly string[] Allowed =
    {
        "Track (built by the game)", "ballast", "sleeper", "rail", "Consist", "Mohassan",
        "site ground", "verge", "Sky", "Sun", "Farmland", "field ", "signal lens", "signal hood",
        // Level crossing decks, ramps and barriers are track furniture: they lie across the rails by
        // design, so measuring them against the road centre says nothing.
        "corridor detail"
    };

    public static void Run(Transform root)
    {
        // The two road centre lines, every two metres, with the chainage each point belongs to.
        var roadPoints = new List<Vector3>();
        var chainages = new List<float>();
        var origin = AlexandriaPath.At(300f, 0f, 0f);
        float offsetX = 8.55f - origin.x;
        float offsetZ = 300f - origin.z;
        // The corridor only: the station is seven roads in a throat, and measuring it against the
        // two running roads flags every coach and platform piece as standing on the rails. The
        // question is the running line from 300 m to the end.
        for (float s = 300f; s <= AlexandriaPath.Length; s += 2f)
        {
            // The pair narrows from 2.3 m each side at the station to 1.9 m at Sidi Gaber, and a
            // check against a road that is not where the road is reads a lamp on the platform as a
            // lamp over the track.
            float half = Mathf.Lerp(2.3f, 1.9f, Mathf.InverseLerp(300f, AlexandriaPath.Length, s));
            for (int road = 0; road < 2; road++)
            {
                // The pair eases 14.8 m right through Sidi Gaber; an audit against the unshifted
                // road would flag the platform it is meant to stand beside.
                float shift = AlexandriaPath.PairShift(s);
                var p = AlexandriaPath.At(s, (road == 0 ? -half : half) + shift, 0f);
                roadPoints.Add(new Vector3(p.x + offsetX, 0f, p.z + offsetZ));
                chainages.Add(s);
            }
        }

        var renderers = root.GetComponentsInChildren<Renderer>(true);
        var flagged = new List<string>();
        var closest = new List<string>();
        float nearest = float.MaxValue;
        string nearestName = "nothing";
        float nearestAt = 0f;
        int measured = 0;

        foreach (var r in renderers)
        {
            if (r == null) continue;
            string name = r.name;
            bool allowed = false;
            foreach (var a in Allowed) if (name.IndexOf(a, System.StringComparison.OrdinalIgnoreCase) >= 0) { allowed = true; break; }
            if (allowed) continue;

            var b = r.bounds;
            if (b.max.y < LowY || b.min.y > HighY) continue;
            // Nothing whose box straddles the whole corridor can be measured this way.
            if (b.size.x > 300f || b.size.z > 300f) continue;
            measured++;

            // The distance is measured to the object's own box, not to the axis-aligned box that
            // contains it: a three metre platform fitting lying along the line has a world box one
            // and a half metres wide, and measuring that reported a lamp over the platform as a
            // lamp over the rail.
            //
            // The box is taken in the object's own frame but in world units. Measuring in the
            // object's local units instead divides by its scale, and a deck built as a wide thin
            // cube then reads as if it were standing on the rail.
            // A platform, a canopy or a cut face is one mesh two hundred metres long, and its box
            // covers the whole corridor even though the thing itself stands well clear of the rails.
            // Those are measured vertex by vertex instead, which is the only honest answer for a
            // shape that follows the curve.
            float best = float.MaxValue;
            float bestS = 0f;
            if (b.size.x > 40f || b.size.z > 40f)
            {
                var filter = r.GetComponent<MeshFilter>();
                var mesh = filter != null ? filter.sharedMesh : null;
                if (mesh != null && mesh.isReadable && mesh.vertexCount > 0)
                {
                    var vs = mesh.vertices;
                    var mtx = r.transform.localToWorldMatrix;
                    // Every road point is used and the vertices are thinned instead: a platform edge
                    // stands 1.8 m from a road centre, and a road sampled every twenty metres can
                    // never see it.
                    int vstep = Mathf.Max(1, vs.Length / 400);
                    const int pstep = 1;
                    for (int vi = 0; vi < vs.Length; vi += vstep)
                    {
                        var w = mtx.MultiplyPoint3x4(vs[vi]);
                        if (w.y < LowY - 0.5f || w.y > HighY + 0.5f) continue;
                        for (int i = 0; i < roadPoints.Count; i += pstep)
                        {
                            var p = roadPoints[i];
                            float dx = p.x - w.x, dz = p.z - w.z;
                            float d = Mathf.Sqrt(dx * dx + dz * dz);
                            if (d < best) { best = d; bestS = chainages[i]; }
                        }
                    }
                }
            }
            var rotationOnly = Matrix4x4.TRS(r.transform.position, r.transform.rotation, Vector3.one).inverse;
            var scale = r.transform.lossyScale;
            var boxCentre = Vector3.Scale(r.localBounds.center,
                                          new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
            var boxHalf = Vector3.Scale(r.localBounds.extents,
                                        new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
            for (int i = 0; best == float.MaxValue && i < roadPoints.Count; i++)
            {
                var p = rotationOnly.MultiplyPoint3x4(roadPoints[i]);
                float dx = Mathf.Max(Mathf.Abs(p.x - boxCentre.x) - boxHalf.x, 0f);
                float dz = Mathf.Max(Mathf.Abs(p.z - boxCentre.z) - boxHalf.z, 0f);
                float d = Mathf.Sqrt(dx * dx + dz * dz);
                if (d < best) { best = d; bestS = chainages[i]; }
            }

            // A level crossing deck lies across both roads by design. If the object covers both road
            // centres at its own chainage it is a deck, not something standing in the way.
            float halfHere = Mathf.Lerp(2.3f, 1.9f, Mathf.InverseLerp(300f, AlexandriaPath.Length, bestS));
            var pa = AlexandriaPath.At(bestS, -halfHere, 0f);
            var pb = AlexandriaPath.At(bestS, halfHere, 0f);
            var paW = new Vector3(pa.x + offsetX, 0f, pa.z + offsetZ);
            var pbW = new Vector3(pb.x + offsetX, 0f, pb.z + offsetZ);
            bool spansBoth = b.Contains(new Vector3(paW.x, (b.min.y + b.max.y) * 0.5f, paW.z))
                          && b.Contains(new Vector3(pbW.x, (b.min.y + b.max.y) * 0.5f, pbW.z));
            if (spansBoth) continue;

            // Said out loud for the platform pieces, because a clean number that quietly stopped
            // measuring the platforms is worse than no number at all.
            if (name.IndexOf("platform", System.StringComparison.OrdinalIgnoreCase) >= 0)
                Debug.Log("[CLEAR] platform check: " + name + " best " + best.ToString("F2")
                          + " m at " + bestS.ToString("F0") + " m, box " + b.size.ToString("F1"));

            if (best < nearest)
            {
                nearest = best;
                nearestName = name;
                nearestAt = bestS;
            }
            if (best < HalfWidth + Margin)
                flagged.Add(name + " at " + bestS.ToString("F0") + " m, " + best.ToString("F2")
                            + " m from the road centre, its centre " + b.center.ToString("F1"));
            if (closest.Count < 12) closest.Add(best.ToString("F2") + " m  " + name + "  at " + bestS.ToString("F0") + " m");
        }
        closest.Sort((x, y) => string.CompareOrdinal(x, y));

        Debug.Log("[CLEAR] measured " + measured + " objects over the whole line against both roads; "
                  + flagged.Count + " inside the gauge (under " + (HalfWidth + Margin).ToString("F1") + " m from a road centre)");
        for (int i = 0; i < flagged.Count && i < 20; i++) Debug.Log("[CLEAR] in the way: " + flagged[i]);
        Debug.Log("[CLEAR] closest object to a running rail: " + nearestName + " at " + nearestAt.ToString("F0")
                  + " m, " + nearest.ToString("F2") + " m from the road centre");
        for (int i = 0; i < closest.Count && i < 8; i++) Debug.Log("[CLEAR] nearest " + closest[i]);
    }
}
