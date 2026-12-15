using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

    // Loads the loco OBJ straight off disk instead of going through Unity's model importer.
    // The importer has not been resolving this asset during the CI scene build, and the mesh
    // is simple enough to parse here: positions, material groups, triangle fans.
    // Blender wrote the file Z-up, so it is converted to Unity's Y-up on the way in.
    public static class LocoObjLoader
    {
        static readonly Dictionary<string, string> MaterialMap = new Dictionary<string, string>
        {
            { "Bogie_steel", "RailSteel" },
            { "Cab_glass",   "DarkGlass" },
            { "ENR_red",     "TrainRed" },
            { "Roof_grey",   "TrainSilver" },
            { "Underframe",  "RailSteel" },
            { "Wheel_steel", "RailSteel" },
        };

        public static GameObject Build(string path, float scale)
        {
            string full = path;
            if (!File.Exists(full)) full = Path.Combine(Application.dataPath, "Models/loco_final.obj");
            if (!File.Exists(full))
            {
                Debug.Log("[SCENE] loco OBJ not found at either " + path + " or " + full);
                return null;
            }
            Debug.Log("[SCENE] loco OBJ reading " + full + " (" + new FileInfo(full).Length + " bytes)");
            try { return Parse(full, scale); }
            catch (System.Exception e) { Debug.Log("[SCENE] loco OBJ parse threw: " + e); return null; }
        }

        static GameObject Parse(string full, float scale)
        {

            var positions = new List<Vector3>();
            var groupNames = new List<string>();
            var groupTris = new List<List<int>>();
            var lookup = new Dictionary<string, int>();
            int current = -1;

            foreach (var raw in File.ReadLines(full))
            {
                var line = raw.Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                int sp = line.IndexOf(' ');
                if (sp < 0) continue;
                string key = line.Substring(0, sp);

                if (key == "v")
                {
                    var p = line.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
                    if (p.Length < 4) continue;
                    float x = Num(p[1]), y = Num(p[2]), z = Num(p[3]);
                    positions.Add(new Vector3(x, z, -y) * scale);
                }
                else if (key == "usemtl")
                {
                    string name = line.Substring(sp + 1).Trim();
                    if (!lookup.TryGetValue(name, out current))
                    {
                        current = groupNames.Count;
                        lookup[name] = current;
                        groupNames.Add(name);
                        groupTris.Add(new List<int>());
                    }
                }
                else if (key == "f")
                {
                    if (current < 0)
                    {
                        if (!lookup.TryGetValue("default", out current))
                        {
                            current = 0;
                            lookup["default"] = 0;
                            groupNames.Add("default");
                            groupTris.Add(new List<int>());
                        }
                    }
                    var p = line.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
                    int n = p.Length - 1;
                    if (n < 3) continue;
                    var idx = new int[n];
                    bool ok = true;
                    for (int i = 0; i < n; i++)
                    {
                        string tok = p[i + 1];
                        int slash = tok.IndexOf('/');
                        if (slash >= 0) tok = tok.Substring(0, slash);
                        int vi;
                        if (!int.TryParse(tok, NumberStyles.Integer, CultureInfo.InvariantCulture, out vi)) { ok = false; break; }
                        vi = vi > 0 ? vi - 1 : positions.Count + vi;
                        if (vi < 0 || vi >= positions.Count) { ok = false; break; }
                        idx[i] = vi;
                    }
                    if (!ok) continue;
                    var list = groupTris[current];
                    for (int i = 1; i + 1 < n; i++)
                    {
                        list.Add(idx[0]);
                        list.Add(idx[i]);
                        list.Add(idx[i + 1]);
                    }
                }
            }

            if (positions.Count == 0 || groupNames.Count == 0) return null;

            var mesh = new Mesh();
            mesh.name = "loco";
            mesh.indexFormat = positions.Count > 65000
                ? UnityEngine.Rendering.IndexFormat.UInt32
                : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(positions);
            mesh.subMeshCount = groupNames.Count;
            for (int i = 0; i < groupNames.Count; i++)
            {
                mesh.SetTriangles(groupTris[i], i, false);
            }
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var go = new GameObject("Loco mesh");
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            var mats = new Material[groupNames.Count];
            for (int i = 0; i < groupNames.Count; i++)
            {
                string target;
                if (!MaterialMap.TryGetValue(groupNames[i], out target)) target = "RailSteel";
                mats[i] = MaterialLibrary.Get(target);
            }
            renderer.sharedMaterials = mats;

            Debug.Log("[SCENE] loco OBJ parsed: " + positions.Count + " verts, " + groupNames.Count +
                      " material groups (" + string.Join(",", groupNames.ToArray()) + "), bounds " +
                      mesh.bounds.size.ToString("0.00"));
            return go;
        }

        static float Num(string s)
        {
            float v;
            if (float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v)) return v;
            return 0f;
        }
    }

