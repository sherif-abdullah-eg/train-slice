using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Reads a Trainz/Auran indexed mesh (.im) and builds it as a Unity mesh.
//
// His own stock is in this format and there is no importer for it in this project, so the file is
// parsed here. The layout, worked out from his coach and checked against the smallest mesh in the
// pack (novo.im, four vertices and two triangles):
//
//   JIRF + u32 (file length - 8) + "IDXMINFO", then a header, then a run of chunks.
//   Each chunk: 4-byte tag, u32 payload size, payload.
//   CHNK payload: two words, then MATL and GEOM sub-chunks, same framing.
//   GEOM payload:
//       u32 version, u32 primitive flags (4 = triangles), u32 use tangents (version >= 201),
//       f32 area, u32 vertex count, u32 primitive count,
//       u32 index count, u32 face normal count,
//       u32 uv set count (versions 103/104 only), u32 max influences (version >= 102),
//       jet string parent bone (version >= 200),
//       vertices (3 floats position + 2 floats uv), indices (u16), normals (3 floats each).
//
// Trainz is X across, Y along the vehicle, Z up. Unity is X across, Y up, Z along, so Y and Z swap
// on the way in and the model stands the right way up without a rotation.
public static class ImMesh
{
    public class Chunk
    {
        public string material = "";
        public List<Vector3> positions = new List<Vector3>();
        public List<Vector2> uvs = new List<Vector2>();
        public List<Vector3> normals = new List<Vector3>();
        public List<int> indices = new List<int>();
    }

    public static List<Chunk> Parse(byte[] data)
    {
        var chunks = new List<Chunk>();
        if (data.Length < 16 || data[0] != 'J' || data[1] != 'I' || data[2] != 'R' || data[3] != 'F')
        {
            Debug.LogWarning("[IM] not a JIRF file");
            return chunks;
        }
        int declared = (int)System.BitConverter.ToUInt32(data, 4);
        int end = Mathf.Min(data.Length, 8 + declared);

        // The header ends where the first chunk tag starts.
        int pos = 16;
        while (pos < end - 4)
        {
            if (Tag(data, pos) == "CHNK" || Tag(data, pos) == "INFO" || Tag(data, pos) == "SKEL") break;
            pos += 4;
        }

        while (pos + 8 <= end)
        {
            string tag = Tag(data, pos);
            int size = (int)System.BitConverter.ToUInt32(data, pos + 4);
            if (size < 0 || pos + 8 + size > end) break;
            if (tag == "CHNK") ParseChunk(data, pos + 8, pos + 8 + size, chunks);
            pos += 8 + size;
        }
        return chunks;
    }

    static void ParseChunk(byte[] data, int start, int end, List<Chunk> into)
    {
        int pos = start;
        if (pos + 12 <= end && (Tag(data, pos + 8) == "MATL" || Tag(data, pos + 8) == "GEOM")) pos += 8;
        else
        {
            while (pos + 4 < end)
            {
                string t = Tag(data, pos);
                if (t == "MATL" || t == "GEOM") break;
                pos++;
            }
        }

        string material = "";
        while (pos + 8 <= end)
        {
            string tag = Tag(data, pos);
            int size = (int)System.BitConverter.ToUInt32(data, pos + 4);
            if (size < 0 || pos + 8 + size > end) break;
            if (tag == "MATL") material = ParseMaterial(data, pos + 8, pos + 8 + size);
            else if (tag == "GEOM")
            {
                var chunk = ParseGeometry(data, pos + 8, pos + 8 + size);
                if (chunk != null)
                {
                    chunk.material = material;
                    into.Add(chunk);
                }
            }
            pos += 8 + size;
        }
    }

    static string ParseMaterial(byte[] data, int start, int end)
    {
        int pos = start + 4;                       // version
        if (pos + 4 > end) return "";
        int n = (int)System.BitConverter.ToUInt32(data, pos);
        pos += 4;
        if (n <= 0 || n > 4096 || pos + n > end) return "";
        var s = System.Text.Encoding.ASCII.GetString(data, pos, n);
        int zero = s.IndexOf('\0');
        return zero >= 0 ? s.Substring(0, zero) : s;
    }

    static Chunk ParseGeometry(byte[] data, int start, int end)
    {
        int pos = start;
        int version = (int)System.BitConverter.ToUInt32(data, pos); pos += 4;
        int primitiveFlags = version >= 101 ? (int)System.BitConverter.ToUInt32(data, pos) : 4;
        if (version >= 101) pos += 4;
        if (version >= 201) pos += 4;              // use tangents
        pos += 4;                                   // area
        int vertexCount = (int)System.BitConverter.ToUInt32(data, pos); pos += 4;
        int primitiveCount = (int)System.BitConverter.ToUInt32(data, pos); pos += 4;
        int indexCount, faceNormalCount;
        if (version >= 101)
        {
            indexCount = (int)System.BitConverter.ToUInt32(data, pos); pos += 4;
            faceNormalCount = (int)System.BitConverter.ToUInt32(data, pos); pos += 4;
        }
        else
        {
            int stride = primitiveFlags == 2 ? 2 : (primitiveFlags == 1 ? 1 : 3);
            indexCount = primitiveCount * stride;
            faceNormalCount = 0;
        }
        int uvSets = version == 103 || version == 104 ? (int)System.BitConverter.ToUInt32(data, pos) : 1;
        if (version == 103 || version == 104) pos += 4;
        if (version >= 102) pos += 4;              // max influences
        if (version >= 200)
        {
            int n = (int)System.BitConverter.ToUInt32(data, pos);
            pos += 4 + Mathf.Max(0, n);
        }

        if (vertexCount <= 0 || vertexCount > 400000 || indexCount <= 0 || indexCount > 1200000
            || uvSets < 1 || uvSets > 4)
        {
            Debug.LogWarning("[IM] implausible geometry counts " + vertexCount + " vertices, " + indexCount + " indices");
            return null;
        }
        int need = vertexCount * (12 + uvSets * 8) + indexCount * 2 + vertexCount * 12;
        if (pos + need > end)
        {
            Debug.LogWarning("[IM] geometry runs past the chunk: needs " + need + ", has " + (end - pos));
            return null;
        }

        var chunk = new Chunk();
        for (int i = 0; i < vertexCount; i++)
        {
            float x = System.BitConverter.ToSingle(data, pos); pos += 4;
            float y = System.BitConverter.ToSingle(data, pos); pos += 4;
            float z = System.BitConverter.ToSingle(data, pos); pos += 4;
            // Trainz Y is along the vehicle and Z is up; Unity wants Y up and Z along.
            chunk.positions.Add(new Vector3(x, z, y));
            float u = System.BitConverter.ToSingle(data, pos); pos += 4;
            float v = System.BitConverter.ToSingle(data, pos); pos += 4;
            chunk.uvs.Add(new Vector2(u, v));
            pos += (uvSets - 1) * 8;               // only the first UV set is used
        }
        for (int i = 0; i < indexCount; i++)
        {
            chunk.indices.Add(System.BitConverter.ToUInt16(data, pos)); pos += 2;
        }
        for (int i = 0; i < vertexCount; i++)
        {
            float nx = System.BitConverter.ToSingle(data, pos); pos += 4;
            float ny = System.BitConverter.ToSingle(data, pos); pos += 4;
            float nz = System.BitConverter.ToSingle(data, pos); pos += 4;
            chunk.normals.Add(new Vector3(nx, nz, ny));
        }
        return chunk;
    }

    static string Tag(byte[] data, int pos)
    {
        if (pos + 4 > data.Length) return "";
        return System.Text.Encoding.ASCII.GetString(data, pos, 4);
    }

    // The material name carries its texture: "rtm_0001_png_m.onetex" is rtm_0001.tga in the same
    // folder, and "metal_aluminum_anodized_jpg_m.onetex" has no file in the pack, so it falls back
    // to a plain metal grey rather than to a missing texture.
    public static string TextureFor(string folder, string material)
    {
        if (string.IsNullOrEmpty(material)) return null;
        string name = material;
        int dot = name.IndexOf('.');
        if (dot > 0) name = name.Substring(0, dot);
        foreach (var suffix in new[] { "_png_m", "_jpg_m", "_tga_m", "_bmp_m" })
            if (name.EndsWith(suffix)) { name = name.Substring(0, name.Length - suffix.Length); break; }
        foreach (var ext in new[] { ".tga", ".png", ".jpg", ".bmp" })
        {
            string path = folder + "/" + name + ext;
            if (File.Exists(path)) return path;
        }
        // Trainz writes a second copy of a texture reference as the same name with a digit on the
        // end - rtm_00101 is a copy of rtm_0010, rtm_00061 of rtm_0006 - so a name that ends in
        // digits is retried without them rather than left as a plain panel.
        for (int cut = 1; cut <= 2 && name.Length > cut; cut++)
        {
            if (!char.IsDigit(name[name.Length - cut])) break;
            string baseName = name.Substring(0, name.Length - cut);
            foreach (var ext in new[] { ".tga", ".png", ".jpg", ".bmp" })
            {
                string path = folder + "/" + baseName + ext;
                if (File.Exists(path)) return path;
            }
        }
        return null;
    }

    public static GameObject Build(string folder, string imFile, float scale = 1f)
    {
        string path = folder + "/" + imFile;
        if (!File.Exists(path))
        {
            Debug.LogWarning("[IM] no mesh at " + path);
            return null;
        }
        var chunks = Parse(File.ReadAllBytes(path));
        if (chunks.Count == 0)
        {
            Debug.LogWarning("[IM] nothing readable in " + path);
            return null;
        }

        var root = new GameObject(Path.GetFileNameWithoutExtension(imFile));
        int tris = 0, verts = 0;
        foreach (var chunk in chunks)
        {
            var mesh = new Mesh { name = root.name + " " + chunk.material };
            if (chunk.positions.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(chunk.positions);
            mesh.SetUVs(0, chunk.uvs);
            if (chunk.normals.Count == chunk.positions.Count) mesh.SetNormals(chunk.normals);
            mesh.SetTriangles(chunk.indices, 0);
            mesh.RecalculateBounds();
            if (chunk.normals.Count != chunk.positions.Count) mesh.RecalculateNormals();

            var go = new GameObject(chunk.material.Length > 0 ? chunk.material : "part");
            go.transform.SetParent(root.transform, false);
            go.transform.localScale = Vector3.one * scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = MaterialFor(folder, chunk.material);
            tris += chunk.indices.Count / 3;
            verts += chunk.positions.Count;
        }
        Debug.Log("[IM] built " + imFile + ": " + chunks.Count + " parts, " + verts + " vertices, " + tris + " triangles");
        return root;
    }

    static Material MaterialFor(string folder, string materialName)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var material = new Material(shader) { name = materialName.Length > 0 ? materialName : "im part" };
        string texturePath = TextureFor(folder, materialName);
        if (texturePath != null)
        {
            // His pictures go in as they are: full size, no compression pass of our own.
            var importer = AssetImporter.GetAtPath(texturePath) as TextureImporter;
            if (importer != null)
            {
                bool changed = false;
                if (importer.maxTextureSize < 2048) { importer.maxTextureSize = 2048; changed = true; }
                if (importer.wrapMode != TextureWrapMode.Repeat) { importer.wrapMode = TextureWrapMode.Repeat; changed = true; }
                if (changed) importer.SaveAndReimport();
            }
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (texture == null)
            {
                // The pack's pictures are new to the project on the first build, so make sure the
                // import has actually happened before asking for the texture.
                AssetDatabase.ImportAsset(texturePath, ImportAssetOptions.ForceSynchronousImport);
                texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            }
            if (texture != null)
            {
                if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
                if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", texture);
                material.SetColor("_BaseColor", Color.white);
                Debug.Log("[IM] texture " + materialName + " -> " + texturePath + " " + texture.width + "x" + texture.height);
            }
            else Debug.LogWarning("[IM] no texture for " + materialName + " (looked for " + texturePath + ")");
        }
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.28f);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0.1f);
        return material;
    }
}
