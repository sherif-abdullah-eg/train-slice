using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

// His apartment block, read straight off disk instead of through Unity's model importer.
//
// The importer did not resolve this OBJ in the CI scene build: the asset loaded as a GameObject
// whose mesh carried 66 vertices and 22 triangles, so a hundred blocks came out as flat shards lying
// in the sky and on the grass. The file itself is sound - 6,145 vertices, 2,048 triangles, one
// material - so it is parsed here, the same way the locomotive's OBJ already is.
//
// The file is Y-up already (1.83 m from the pavement to the parapet), so nothing is rotated on the
// way in. Winding is taken from the normals the file carries: if a triangle's own normal points the
// other way, its order is reversed, so no wall comes out inside out.
public static class ApartmentMesh
{
    public static Mesh Load(string path)
    {
        string full = path;
        if (!File.Exists(full)) full = Path.Combine(Application.dataPath, "Models/buildings/apartment_block.obj");
        if (!File.Exists(full))
        {
            Debug.LogError("[BUILDINGS] apartment block OBJ not found at " + path);
            return null;
        }

        var positions = new List<Vector3>();
        var uvs = new List<Vector2>();
        var normals = new List<Vector3>();
        var verts = new List<Vector3>();
        var vnorms = new List<Vector3>();
        var vuvs = new List<Vector2>();
        var tris = new List<int>();
        int reversed = 0;

        foreach (var raw in File.ReadLines(full))
        {
            var line = raw.Trim();
            if (line.Length < 2) continue;
            var parts = line.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) continue;
            switch (parts[0])
            {
                case "v":
                    if (parts.Length >= 4) positions.Add(new Vector3(Num(parts[1]), Num(parts[2]), Num(parts[3])));
                    break;
                case "vt":
                    if (parts.Length >= 3) uvs.Add(new Vector2(Num(parts[1]), Num(parts[2])));
                    break;
                case "vn":
                    if (parts.Length >= 4) normals.Add(new Vector3(Num(parts[1]), Num(parts[2]), Num(parts[3])));
                    break;
                case "f":
                    if (parts.Length < 4) break;
                    int i0 = Corner(parts[1]), i1 = Corner(parts[2]), i2 = Corner(parts[3]);
                    // The file's own normal decides which way the triangle faces.
                    var faceNormal = Vector3.Cross(verts[i1] - verts[i0], verts[i2] - verts[i0]);
                    var saidNormal = vnorms[i0] + vnorms[i1] + vnorms[i2];
                    if (Vector3.Dot(faceNormal, saidNormal) < 0f)
                    {
                        tris.Add(i0); tris.Add(i2); tris.Add(i1);
                        reversed++;
                    }
                    else
                    {
                        tris.Add(i0); tris.Add(i1); tris.Add(i2);
                    }
                    break;
            }
        }

        int Corner(string token)
        {
            var bits = token.Split('/');
            int vi = Index(bits[0], positions.Count);
            var p = positions[vi];
            var n = bits.Length > 2 && bits[2].Length > 0 ? normals[Index(bits[2], normals.Count)] : Vector3.up;
            var uv = bits.Length > 1 && bits[1].Length > 0 ? uvs[Index(bits[1], uvs.Count)] : Vector2.zero;
            int index = verts.Count;
            verts.Add(p);
            vnorms.Add(n);
            vuvs.Add(uv);
            return index;
        }

        if (verts.Count == 0)
        {
            Debug.LogError("[BUILDINGS] apartment block OBJ parsed to nothing: " + full);
            return null;
        }

        var mesh = new Mesh { name = "his apartment block" };
        mesh.indexFormat = verts.Count > 65000
            ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
        mesh.SetVertices(verts);
        mesh.SetNormals(vnorms);
        mesh.SetUVs(0, vuvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        Debug.Log("[BUILDINGS] his apartment block read from the OBJ: " + verts.Count + " vertices, "
                  + (tris.Count / 3) + " triangles, " + reversed + " of them turned to face out, bounds "
                  + mesh.bounds.size.ToString("F2"));
        return mesh;
    }

    // OBJ indices are one based, and a negative one counts back from the end of the list.
    static int Index(string token, int count)
    {
        int i;
        if (!int.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out i)) return 0;
        if (i < 0) i = count + i;
        else i -= 1;
        return Mathf.Clamp(i, 0, count - 1);
    }

    static float Num(string token)
    {
        float f;
        float.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out f);
        return f;
    }
}
