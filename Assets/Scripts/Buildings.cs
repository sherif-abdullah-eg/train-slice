using UnityEngine;
using System.Collections.Generic;

// The blocks behind the line, built the way his pack builds them: a plain box carrying a photograph
// of a real facade, unchanged. He asked for his textures rather than ours, because ours read as
// cartoon, so each building is one box and one of his apartment photographs, tiled so a storey in
// the texture is about a storey on the building.
//
// One mesh per facade texture, so three photographs cost three draw calls for the whole line, and
// nothing casts a shadow.
public static class Buildings
{
    // The row stands back from the line far enough for the fence, the cess and a road between it and
    // the railway, and runs over the stretch the camera actually looks down at Al-Hadra. It is a
    // fixed setback with a little jitter rather than a scatter: a street wall, not blocks on a lawn.
    // His photographs of the Sidi Gaber to Kafr El-Dauwar line: the blocks stand immediately behind
    // the concrete wall, close enough to fill the frame, not twenty four metres back across a field.
    // He said the blocks are still too close to the line: at 11 m the near face was a few metres
    // from the cess and they towered over the track. A city block on this line stands behind its
    // wall, across a street and a strip of open ground, so the row moves back.
    const float RowSetback = 21f;
    const float RowSetbackSpread = 5f;
    const float RowFrom = 1400f;
    const float RowTo = 3050f;
    const float StoreyHeight = 3.2f;
    const float FacadeTileWidth = 24f;   // metres of wall per repeat of the photograph
    const float FacadeTileHeight = 16f;  // metres of height per repeat

    // His apartment block, handed in by the scene builder: one mesh, one material carrying his own
    // diffuse, normal and ORM photographs. He said to take it and remove everything we had, so the
    // boxes built from the old facade photographs are gone: every block on the line is this model.
    public static Mesh BlockMesh;
    public static Material BlockMaterial;

    public static void Build(Transform parent)
    {
        if (BlockMesh == null || BlockMaterial == null)
        {
            Debug.LogWarning("[BUILDINGS] no apartment block: nothing placed");
            return;
        }

        // The mesh arrives in its own units. It is 1.83 tall, so this is what turns it into a real
        // block: about 21 m to the parapet, six or seven floors, and an 11 m footprint.
        const float BaseHeight = 1.83f;
        const float TargetHeight = 21f;

        var verts = new List<Vector3>();
        var norms = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();

        var origin = AlexandriaPath.At(300f, 0f, 0f);
        float offsetX = 8.55f - origin.x;
        float offsetZ = 300f - origin.z;

        var random = new System.Random(77123);
        int placed = 0;

        // One row, side by side, along the line, as he asked at 01:52: "صف واحد جنب بعض". The blocks
        // stand shoulder to shoulder in a continuous street wall on each side of the corridor, facing
        // the track, with the fence that already runs along the line between them and the railway.
        // What still varies is the block itself - height, width, depth, facing and mirroring - so the
        // row is a street, not one model repeated.
        for (int side = -1; side <= 1; side += 2)
        {
            float s = RowFrom;
            float setback = Mathf.Lerp(RowSetback, RowSetback + RowSetbackSpread, (float)random.NextDouble());
            while (s < RowTo)
            {
                float heightScale = Mathf.Lerp(0.85f, 1.25f, (float)random.NextDouble());
                float widthScale = Mathf.Lerp(0.90f, 1.20f, (float)random.NextDouble());
                float depthScale = Mathf.Lerp(0.90f, 1.20f, (float)random.NextDouble());
                float height = TargetHeight * heightScale;
                float scale = height / BaseHeight;

                // The model is 1.05 m deep and 1.07 m wide before scaling; with the block turned to
                // face the track its depth runs along the line, so that is how much of the row it
                // takes up. Blocks then start where the last one ended, with a hand's width between.
                float along = 1.05f * scale * depthScale;
                float mid = s + along * 0.5f;
                if (mid > RowTo) break;

                bool mirror = random.NextDouble() < 0.5;
                float extraYaw = random.NextDouble() < 0.5 ? 0f : 180f;
                float offset = setback + Mathf.Lerp(-0.8f, 0.8f, (float)random.NextDouble());

                var p = AlexandriaPath.At(mid, 0f, 0f);
                float rad = AlexandriaPath.Heading(mid) * Mathf.Deg2Rad;
                var across = new Vector3(Mathf.Cos(rad), 0f, -Mathf.Sin(rad));
                var centre = new Vector3(p.x + offsetX, -0.56f, p.z + offsetZ)
                             + across * (offset * side);

                var rot = Quaternion.Euler(0f, AlexandriaPath.Heading(mid) + extraYaw, 0f);
                var scaleVector = new Vector3(scale * widthScale * (mirror ? -1f : 1f),
                                              scale,
                                              scale * depthScale);
                // The model is centred on its own origin, so its base has to be lifted by half its
                // height to stand at grade rather than sink through it.
                var lift = Vector3.up * (height * 0.5f);

                var m = Matrix4x4.TRS(centre + lift, rot, scaleVector);
                Append(BlockMesh, m, verts, norms, uvs, tris);
                placed++;

                s = mid + along * 0.5f + Mathf.Lerp(0.25f, 1.2f, (float)random.NextDouble());
            }
        }

        var mesh = new Mesh { name = "Egyptian apartment blocks" };
        mesh.indexFormat = verts.Count > 65000
            ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
        mesh.SetVertices(verts);
        mesh.SetNormals(norms);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();

        var go = new GameObject("apartment blocks");
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = BlockMaterial;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        Debug.Log("[BUILDINGS] " + placed + " of his apartment blocks placed, " + verts.Count
                  + " vertices, " + (tris.Count / 3) + " triangles, one draw call");
    }

    // One instance of the block, transformed into the shared mesh. Mirroring flips the winding, so
    // the triangle order is reversed with it or the walls face the wrong way.
    static void Append(Mesh source, Matrix4x4 m, List<Vector3> verts, List<Vector3> norms,
                       List<Vector2> uvs, List<int> tris)
    {
        int baseIndex = verts.Count;
        var sv = source.vertices;
        var sn = source.normals;
        var su = source.uv;
        var nm = m.inverse.transpose;
        bool flipped = m.determinant < 0f;
        for (int i = 0; i < sv.Length; i++)
        {
            verts.Add(m.MultiplyPoint3x4(sv[i]));
            norms.Add(nm.MultiplyVector(sn.Length > i ? sn[i] : Vector3.up).normalized);
            uvs.Add(su.Length > i ? su[i] : Vector2.zero);
        }
        for (int sub = 0; sub < source.subMeshCount; sub++)
        {
            var indices = source.GetTriangles(sub);
            for (int i = 0; i < indices.Length; i += 3)
            {
                if (flipped)
                {
                    tris.Add(indices[i] + baseIndex);
                    tris.Add(indices[i + 2] + baseIndex);
                    tris.Add(indices[i + 1] + baseIndex);
                }
                else
                {
                    tris.Add(indices[i] + baseIndex);
                    tris.Add(indices[i + 1] + baseIndex);
                    tris.Add(indices[i + 2] + baseIndex);
                }
            }
        }
    }

    static bool InStationArea(float s)
    {
        if (s < 340f) return true;
        if (s > 2300f && s < 2600f) return true;
        if (s > 4200f) return true;
        return false;
    }

    // One box, six faces, each face's own four vertices so the texture is not shared across a corner,
    // and UVs measured in metres so a storey in the photograph is a storey of building.
    static void Block(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t,
                      Vector3 centre, float width, float height, float depth, float yaw)
    {
        var rot = Quaternion.Euler(0f, yaw, 0f);
        float hw = width * 0.5f, hh = height * 0.5f, hd = depth * 0.5f;

        var c = new Vector3[8];
        for (int i = 0; i < 8; i++)
        {
            var corner = new Vector3(
                ((i & 1) == 0 ? -hw : hw),
                ((i & 2) == 0 ? -hh : hh),
                ((i & 4) == 0 ? -hd : hd));
            c[i] = centre + rot * corner;
        }

        // Six faces, indexed by the same bit pattern the corners were built with: bit 0 is x, bit 1 is
        // y, bit 2 is z. Getting these wrong is what made the first attempt look like tilted planks:
        // two of the four walls were missing and the roof was drawn twice, so a block was an open
        // shell seen through its own missing side.
        Wall(v, n, uv, t, c[0], c[2], c[3], c[1], centre, FacadeTileWidth, FacadeTileHeight);   // -z
        Wall(v, n, uv, t, c[4], c[5], c[7], c[6], centre, FacadeTileWidth, FacadeTileHeight);   // +z
        Wall(v, n, uv, t, c[1], c[3], c[7], c[5], centre, FacadeTileWidth, FacadeTileHeight);   // +x
        Wall(v, n, uv, t, c[0], c[4], c[6], c[2], centre, FacadeTileWidth, FacadeTileHeight);   // -x
        Wall(v, n, uv, t, c[2], c[6], c[7], c[3], centre, 400f, 400f);                          // +y roof
        Wall(v, n, uv, t, c[0], c[1], c[5], c[4], centre, 400f, 400f);                          // -y underside
    }

    static void Wall(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t,
                     Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 inside,
                     float tileW, float tileH)
    {
        var normal = Vector3.Cross(b - a, c - a).normalized;
        if (Vector3.Dot(normal, a - inside) < 0f)
        {
            var swap = b; b = d; d = swap;
            normal = -normal;
        }
        float w = Vector3.Distance(a, b);
        float h = Vector3.Distance(a, d);
        int i0 = v.Count;
        v.Add(a); v.Add(b); v.Add(c); v.Add(d);
        for (int k = 0; k < 4; k++) n.Add(normal);
        uv.Add(new Vector2(0f, 0f));
        uv.Add(new Vector2(w / tileW, 0f));
        uv.Add(new Vector2(w / tileW, h / tileH));
        uv.Add(new Vector2(0f, h / tileH));
        t.Add(i0); t.Add(i0 + 1); t.Add(i0 + 2);
        t.Add(i0); t.Add(i0 + 2); t.Add(i0 + 3);
    }

    static Material Facade(Texture2D texture, int index)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var material = new Material(shader);
        material.name = "facade " + index;
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
        if (material.HasProperty("_Color")) material.SetColor("_Color", Color.white);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.08f);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
        if (texture != null)
        {
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
            if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", texture);
        }
        return material;
    }

    static void Make(Transform parent, string name, List<Vector3> verts, List<Vector3> norms,
                     List<Vector2> uvs, List<int> tris, Material material)
    {
        if (verts.Count == 0) return;
        var mesh = new Mesh { name = name };
        if (verts.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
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
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }
}
