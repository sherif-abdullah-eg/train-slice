using System.Collections.Generic;
using UnityEngine;

// The signalling system: three aspects, driven by which block the train is in.
//
// He asked for it the way a railway works, not as three coloured lamps on a timer: green means the
// road ahead is clear, yellow means slow down because the next block is occupied, red means the block
// ahead is occupied - a train standing on the line, or a fault. So the line is cut into blocks, every
// signal stands at the entrance to a block, and the aspect is a statement about the two blocks beyond
// that signal:
//
//   block ahead occupied            -> red
//   block ahead clear, next one not -> yellow
//   both clear                      -> green
//
// That rule gives the property he can check by eye from the cab: a signal showing red always has a
// yellow behind it, and a yellow never stands with nothing beyond it. The check is done and logged
// every time the aspects are worked out, so a broken sequence is caught rather than looked at.
public class Signals : MonoBehaviour
{
    // One signal: where it stands, which block it protects, and the three lenses it can light.
    class Head
    {
        public float chainage;
        public string name;
        public Renderer red, amber, green;
    }

    // The blocks, as chainages along the corridor. A signal stands at the entrance to each block, and
    // the block runs from that signal to the next one. These are the boundaries: the station end at
    // Ramses, the corridor signals that were already there, the gantry at Al-Hadra, and Sidi Gaber's
    // platform end. The lengths are logged so the table can be read back.
    static readonly float[] Boundaries = { 300f, 880f, 1040f, 1790f, 2560f, 3060f, 4320f, 4600f };
    const float LineEnd = 4935f;

    // From the locomotive's origin to its nose, off the model: its own length is 10.08 m.
    const float NoseAhead = 5.04f;

    readonly List<Head> heads = new List<Head>();
    Material litRed, litAmber, litGreen, darkRed, darkAmber, darkGreen, headBlack, postGrey;
    TrainDrive drive;
    float sinceCheck;
    int lastOccupied = -1;

    public static Signals Instance;

    void Start()
    {
        Instance = this;
        MakeMaterials();
        for (int i = 0; i < Boundaries.Length; i++)
        {
            // The gantry at Al-Hadra carries the signal for its own block: the two heads are already
            // on its beam, so the lenses go in their faces rather than on a new post beside it.
            if (Mathf.Approximately(Boundaries[i], 2560f)) GantryHeads();
            else BuildPost(Boundaries[i], i % 2 == 0 ? 1f : -1f, 4.9f, false);
        }
        // A signal above the platform at the end of each station, on the same system.
        BuildPost(300f, -1f, 5.2f, true);      // Ramses
        BuildPost(2510f, -1f, 5.0f, true);     // Al-Hadra, at the end of its platform
        BuildPost(4600f, 1f, 5.2f, true);      // Sidi Gaber

        LogBlocks();
        Update();
        Debug.Log("[SIGNALS] " + heads.Count + " signals on " + Boundaries.Length + " blocks");
    }

    void MakeMaterials()
    {
        litRed = Lens("signal red lit", new Color(1f, 0.10f, 0.06f), 2.2f);
        litAmber = Lens("signal amber lit", new Color(1f, 0.55f, 0.03f), 2.2f);
        litGreen = Lens("signal green lit", new Color(0.16f, 0.92f, 0.34f), 2.2f);
        darkRed = Lens("signal red dark", new Color(0.20f, 0.03f, 0.02f), 0f);
        darkAmber = Lens("signal amber dark", new Color(0.22f, 0.13f, 0.02f), 0f);
        darkGreen = Lens("signal green dark", new Color(0.03f, 0.16f, 0.06f), 0f);
        headBlack = Flat("signal head", new Color(0.07f, 0.07f, 0.08f));
        postGrey = Flat("signal post", new Color(0.42f, 0.43f, 0.44f));
    }

    // A lens: saturated colour, and lit ones carry emission so the aspect reads at night without a
    // bloom pass turning it white. He judges the colour by looking, so the green is his green.
    static Material Lens(string name, Color colour, float emission)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var material = new Material(shader) { name = name };
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", colour);
        if (material.HasProperty("_Color")) material.SetColor("_Color", colour);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.65f);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
        if (emission > 0f)
        {
            material.EnableKeyword("_EMISSION");
            if (material.HasProperty("_EmissionColor")) material.SetColor("_EmissionColor", colour * emission);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        return material;
    }

    static Material Flat(string name, Color colour)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var material = new Material(shader) { name = name };
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", colour);
        if (material.HasProperty("_Color")) material.SetColor("_Color", colour);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.2f);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
        return material;
    }

    // A post beside the track with a head on it: three lenses in a vertical line in a black backing
    // plate, the top red, the middle yellow, the bottom green, which is the order the eye expects.
    void BuildPost(float s, float side, float headHeight, bool onPlatform)
    {
        var origin = AlexandriaPath.At(300f, 0f, 0f);
        float offsetX = 8.55f - origin.x;
        float offsetZ = 300f - origin.z;
        var p = AlexandriaPath.At(s, 0f, 0f);
        float heading = AlexandriaPath.Heading(s);
        var rot = Quaternion.Euler(0f, heading, 0f);
        var across = rot * Vector3.right;
        // Beside the track: the running rail's outer edge is 3.02 m from the centre line, so a post at
        // 4.6 m stands clear of every wheel, and on a platform it stands at the platform edge.
        float lateral = (onPlatform ? 4.2f : 4.6f) * side;
        var foot = new Vector3(p.x + offsetX, onPlatform ? 0.72f : 0f, p.z + offsetZ) + across * lateral;

        // His own build, step one: a cylinder post five and a half metres long, a box on top as the
        // head, and three lenses in a vertical line inside it.
        var post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        post.name = "signal post";
        post.transform.position = foot + Vector3.up * (headHeight * 0.5f);
        post.transform.rotation = rot;
        post.transform.localScale = new Vector3(0.22f, headHeight * 0.5f, 0.22f);
        post.GetComponent<Renderer>().sharedMaterial = postGrey;
        Destroy(post.GetComponent<Collider>());

        var head = GameObject.CreatePrimitive(PrimitiveType.Cube);
        head.name = "signal head";
        head.transform.position = foot + Vector3.up * (headHeight + 0.9f);
        head.transform.rotation = rot;
        head.transform.localScale = new Vector3(0.62f, 1.85f, 0.12f);
        head.GetComponent<Renderer>().sharedMaterial = headBlack;
        Destroy(head.GetComponent<Collider>());

        var h = new Head { chainage = s, name = "signal at " + s.ToString("F0") + " m" };
        h.red = AddLens(head.transform, foot, rot, headHeight + 1.55f, 0.32f);
        h.amber = AddLens(head.transform, foot, rot, headHeight + 0.90f, 0.32f);
        h.green = AddLens(head.transform, foot, rot, headHeight + 0.25f, 0.32f);
        heads.Add(h);
    }

    Renderer AddLens(Transform parent, Vector3 foot, Quaternion rot, float height, float size)
    {
        // Spheres, as he builds them: a lens that is a ball of light rather than a flat square.
        var lens = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        lens.name = "signal lens";
        lens.transform.SetParent(parent, true);
        lens.transform.position = foot + Vector3.up * height + rot * Vector3.forward * 0.09f;
        lens.transform.rotation = rot;
        lens.transform.localScale = new Vector3(size, size, size * 0.45f);
        Destroy(lens.GetComponent<Collider>());
        var renderer = lens.GetComponent<Renderer>();
        renderer.sharedMaterial = darkRed;
        return renderer;
    }

    // The two heads already on the Al-Hadra gantry, at the positions the station builder puts them in.
    void GantryHeads()
    {
        var origin = AlexandriaPath.At(300f, 0f, 0f);
        float offsetX = 8.55f - origin.x;
        float offsetZ = 300f - origin.z;
        const float s = 2565f;
        var p = AlexandriaPath.At(s, 0f, 0f);
        var rot = Quaternion.Euler(0f, AlexandriaPath.Heading(s), 0f);
        var across = rot * Vector3.right;
        foreach (float lateral in new[] { 1.2f, 4.6f })
        {
            var centre = new Vector3(p.x + offsetX, 0f, p.z + offsetZ) + across * lateral + Vector3.up * (8.4f + 0.85f);
            var h = new Head { chainage = s, name = "gantry head at " + lateral.ToString("F1") + " m" };
            h.red = GantryLens(centre, rot, 0.55f);
            h.amber = GantryLens(centre, rot, 0f);
            h.green = GantryLens(centre, rot, -0.55f);
            heads.Add(h);
        }
    }

    Renderer GantryLens(Vector3 centre, Quaternion rot, float drop)
    {
        var lens = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        lens.name = "gantry signal lens";
        lens.transform.position = centre + Vector3.up * drop + rot * Vector3.forward * 0.24f;
        lens.transform.rotation = rot;
        lens.transform.localScale = new Vector3(0.30f, 0.30f, 0.16f);
        Destroy(lens.GetComponent<Collider>());
        var renderer = lens.GetComponent<Renderer>();
        renderer.sharedMaterial = darkRed;
        return renderer;
    }

    void LogBlocks()
    {
        var lines = new List<string>();
        for (int i = 0; i < Boundaries.Length; i++)
        {
            float from = Boundaries[i];
            float to = i + 1 < Boundaries.Length ? Boundaries[i + 1] : LineEnd;
            lines.Add(from.ToString("F0") + " to " + to.ToString("F0") + " (" + (to - from).ToString("F0") + " m)");
        }
        Debug.Log("[SIGNALS] blocks: " + string.Join("; ", lines.ToArray()));
    }

    void Update()
    {
        sinceCheck += Time.deltaTime;
        if (sinceCheck < 0.25f) return;
        sinceCheck = 0f;

        if (drive == null) drive = FindObjectOfType<TrainDrive>();
        if (drive == null) return;
        // The locomotive's nose, not its centre. He was explicit: the signal goes red the moment the
        // locomotive passes it, and the locomotive only, not the whole train. The nose is 5.04 m
        // ahead of the consist origin, so that is the point tested against the block boundary. The
        // pass trigger and the occupancy rule are the same test, so they cannot disagree.
        float train = drive.Chainage + NoseAhead;

        // Which block the train is standing in, if any.
        int occupied = -1;
        for (int i = 0; i < Boundaries.Length; i++)
        {
            float from = Boundaries[i];
            float to = i + 1 < Boundaries.Length ? Boundaries[i + 1] : LineEnd;
            if (train >= from && train < to) { occupied = i; break; }
        }

        for (int i = 0; i < heads.Count; i++)
        {
            var h = heads[i];
            int block = BlockOf(h.chainage);
            if (block < 0) continue;
            bool ahead = occupied == block;
            bool next = occupied == block + 1;
            if (ahead) Set(h, 2);
            else if (next) Set(h, 1);
            else Set(h, 0);
        }

        if (occupied != lastOccupied)
        {
            lastOccupied = occupied;
            Debug.Log("[SIGNALS] locomotive nose at " + train.ToString("F0") + " m, block " + occupied
                      + "; aspects " + Aspects() + "; " + CheckSequence());
        }
    }

    int BlockOf(float chainage)
    {
        int best = -1;
        for (int i = 0; i < Boundaries.Length; i++)
            if (chainage >= Boundaries[i] - 0.5f) best = i;
        return best;
    }

    // 0 green, 1 yellow, 2 red.
    void Set(Head h, int aspect)
    {
        if (h.red != null) h.red.sharedMaterial = aspect == 2 ? litRed : darkRed;
        if (h.amber != null) h.amber.sharedMaterial = aspect == 1 ? litAmber : darkAmber;
        if (h.green != null) h.green.sharedMaterial = aspect == 0 ? litGreen : darkGreen;
    }

    string Aspects()
    {
        var text = "";
        for (int i = 0; i < heads.Count; i++)
        {
            var h = heads[i];
            text += h.red.sharedMaterial == litRed ? "R" : (h.amber.sharedMaterial == litAmber ? "Y" : "G");
        }
        return text;
    }

    // The check he would make by eye: walking the line, a red must be preceded by a yellow or a red,
    // never by a green, and a yellow must have a red beyond it. Reported rather than assumed.
    public string CheckSequence()
    {
        var order = new List<Head>(heads);
        order.Sort((a, b) => a.chainage.CompareTo(b.chainage));
        var text = "";
        int breaks = 0;
        for (int i = 0; i < order.Count; i++)
        {
            var h = order[i];
            string a = h.red.sharedMaterial == litRed ? "R" : (h.amber.sharedMaterial == litAmber ? "Y" : "G");
            text += a;
            if (i + 1 < order.Count)
            {
                var n = order[i + 1];
                string b = n.red.sharedMaterial == litRed ? "R" : (n.amber.sharedMaterial == litAmber ? "Y" : "G");
                if (b == "R" && a == "G") breaks++;
                if (b == "G" && a == "Y") breaks++;
            }
        }
        return text + (breaks == 0 ? " consistent" : " " + breaks + " breaks");
    }
}
