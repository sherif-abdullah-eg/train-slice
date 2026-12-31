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
        public Vector3 mainCentre;
        public int road;
    }

    // The blocks, as chainages along the corridor. A signal stands at the entrance to each block, and
    // the block runs from that signal to the next one. These are the boundaries: the station end at
    // Ramses, the corridor signals that were already there, the gantry at Al-Hadra, and Sidi Gaber's
    // platform end. The lengths are logged so the table can be read back.
    // He asked at 04:56 for the signals to stand further apart: a block of 160 m reads as a signal
    // every few seconds at line speed, and on a line like this a block runs well over a kilometre.
    // Five blocks of 1,227 m each, which is what the same rule gives when the sections are long.
    static readonly float[] Boundaries = { 300f, 1527f, 2754f, 3981f, 5208f };
    // The last block runs to the end of the line as loaded. It followed a fixed 6,435 until the
    // line grew past it, and a block that ends before the track does leaves the last stretch
    // ungoverned.
    static float LineEnd { get { return AlexandriaPath.Length; } }

    // From the locomotive's origin to its nose, off the model: its own length is 10.08 m.
    const float NoseAhead = 5.04f;

    // The running pair. The corridor is two roads, 4.6 m apart at the station end, and every block
    // carries a signal on each of them: he asked at 03:22 for the signals on the line that goes and
    // the line that comes back, each protecting its own direction. Road 0 is the one the game's own
    // train runs on (2.3 m left of the alignment, as TrainDrive places it); road 1 is the other.
    static float RoadLateral(int road) { return road == 0 ? -2.3f : 2.3f; }
    const int Roads = 2;

    // The two roads run opposite ways, so a head has to face its own road's traffic and not its
    // neighbour's. He was explicit at 04:49: the train going to Cairo reads the signals on its road,
    // and the one coming into Misr reads the signals on its road. Whichever road the game's train
    // runs on carries it towards increasing chainage, so that road's heads face back down the line
    // and the other road's heads face up it. This is a rule and not a rotation typed into each post:
    // a signal added later cannot come out facing the wrong way.
    static Quaternion FaceFor(Quaternion lineRotation, int road)
    {
        return road == TrainRoad ? lineRotation * Quaternion.Euler(0f, 180f, 0f) : lineRotation;
    }
    // Which road the game's own train runs on. It was road 0, the left one; at 04:26 on 31 Dec he
    // asked for the right-hand road at Sidi Gaber, by the vaulted white canopy, so the train and the
    // heads both moved over. TrainDrive places the train on the same road this names: if one moves
    // without the other the train reads the backs of its own signals.
    const int TrainRoad = 1;

    readonly List<Head> heads = new List<Head>();
    Material litRed, litAmber, litGreen, darkRed, darkAmber, darkGreen, headBlack, postGrey;
    Material white, markerRed, galvanised;
    TrainDrive drive;
    int lastOccupied = -1;

    public static Signals Instance;

    // ---- occupancy that is not the player's own train ----
    //
    // He described two cases and neither is in the scene: a block held by something standing on the
    // line ahead of him, and a block marked occupied because of a fault. Both are supported here as a
    // switch and not as a rewrite, and both are off: nothing in the scene calls either method, so the
    // line behaves exactly as it does today. When one is turned on, the same rule reads it - a block
    // occupied shows red, the block behind it shows yellow - so a yellow finally appears ahead of the
    // player instead of only behind him.
    bool[] heldByFault;
    float otherTrainChainage = -1f;

    // A block marked occupied without a train: a fault on the line.
    public void MarkFault(int block, bool occupied)
    {
        if (heldByFault == null) heldByFault = new bool[Boundaries.Length];
        if (block < 0 || block >= heldByFault.Length) return;
        heldByFault[block] = occupied;
        Debug.Log("[SIGNALS] block " + block + " " + (occupied ? "marked occupied by a fault" : "marked clear"));
    }

    // A second train standing on the line, given as a chainage along the corridor.
    public void SetTrainAhead(float chainage)
    {
        otherTrainChainage = chainage;
        Debug.Log("[SIGNALS] a second train reported standing at " + chainage.ToString("F0") + " m");
    }

    public void ClearTrainAhead()
    {
        otherTrainChainage = -1f;
        Debug.Log("[SIGNALS] the second train is gone");
    }

    // Is this block occupied, on this road, by anything at all?
    bool OccupiedOn(int road, int block, int playerBlock)
    {
        if (block < 0) return false;
        if (road == TrainRoad)
        {
            if (block == playerBlock) return true;
            if (otherTrainChainage >= 0f && BlockOf(otherTrainChainage) == block) return true;
        }
        if (heldByFault != null && block < heldByFault.Length && heldByFault[block]) return true;
        return false;
    }

    void Start()
    {
        Instance = this;
        MakeMaterials();
        for (int i = 0; i < Boundaries.Length; i++)
            for (int road = 0; road < Roads; road++) BuildPost(Boundaries[i], road, 4.9f, false);
        // The gantry at Al-Hadra stands inside a block now rather than at its entrance, so it repeats
        // the aspect of the block it stands in: a repeater at the station end, which is what it is.
        GantryHeads();
        // A signal above the platform at the end of each station, on the same system.
        for (int road = 0; road < Roads; road++)
        {
            BuildPost(300f, road, 5.2f, true);      // Ramses, at the end of its platform
            BuildPost(2510f, road, 5.0f, true);     // Al-Hadra, at the end of its platform
            BuildPost(4600f, road, 5.2f, true);     // Sidi Gaber
        }

        LogBlocks();
        Update();
        // Said plainly in the log, because it is a fiction that someone will trip over later: on a
        // real Egyptian railway the left-hand road is the one towards Cairo. In this game the train
        // runs on the right-hand road, because that is the road he wants it on at Sidi Gaber, so the
        // right-hand road carries the traffic towards Cairo and the left carries it towards Misr.
        Debug.Log("[SIGNALS] the right-hand road (road 1) is now the one towards Cairo and carries the"
                  + " game's train; the left-hand road (road 0) is the one coming towards Misr."
                  + " That is the reverse of the real railway, and it follows from where he wants the"
                  + " train to run, not from a survey");
        Debug.Log("[SIGNALS] " + heads.Count + " signals on " + Boundaries.Length + " blocks and " + Roads
                  + " roads; the game's train runs on road " + TrainRoad);
    }

    void MakeMaterials()
    {
        // The multiplier is what made the green come out mint: a colour at 2.2x clips to white in
        // every channel it is strong in. The colour is a deep railway green and the emission only
        // lifts it enough to carry at night, so it still reads green at distance and after dark.
        litRed = Lens("signal red lit", new Color(0.78f, 0.06f, 0.04f), 1.15f);
        litAmber = Lens("signal amber lit", new Color(0.92f, 0.42f, 0.02f), 1.15f);
        litGreen = Lens("signal green lit", new Color(0.05f, 0.55f, 0.19f), 1.25f);
        darkRed = Lens("signal red dark", new Color(0.20f, 0.03f, 0.02f), 0f);
        darkAmber = Lens("signal amber dark", new Color(0.22f, 0.13f, 0.02f), 0f);
        darkGreen = Lens("signal green dark", new Color(0.03f, 0.16f, 0.06f), 0f);
        headBlack = Flat("signal head", new Color(0.07f, 0.07f, 0.08f));
        postGrey = Flat("signal post", new Color(0.42f, 0.43f, 0.44f));
        // His photograph: a white surround round a dark face, red on the marker and the plate band,
        // and a galvanised pole and ladder, which is brighter and more metallic than a painted post.
        white = Flat("signal surround white", new Color(0.93f, 0.93f, 0.90f), 0.30f);
        markerRed = Flat("signal marker red", new Color(0.72f, 0.09f, 0.07f), 0.35f);
        galvanised = Flat("signal galvanised steel", new Color(0.66f, 0.68f, 0.70f), 0.55f, 0.75f);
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

    static Material Flat(string name, Color colour, float smoothness = 0.2f, float metallic = 0f)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var material = new Material(shader) { name = name };
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", colour);
        if (material.HasProperty("_Color")) material.SetColor("_Color", colour);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
        return material;
    }

    // ---- the signal itself, built to his photograph of the Egyptian signal (30 Dec 2026) ----
    //
    // A galvanised pole on a triangular bracket foot, a ladder up the side that faces the line, and the
    // head high up: a white surround round a dark recessed face, three round lenses in a vertical line,
    // each in its own hood. Below the head the smaller subsidiary signal on the same pole with its red
    // and white marker, then the numbered plate - the figures in Arabic-Indic, a red band under them -
    // and a grey junction box at mid height with its conduit running up to the head. What he corrected
    // is the shape; the aspects, the emissive lenses and the block logic are untouched.
    //
    // The head faces the approaching train, so its own forward runs back down the line. Built the other
    // way round the cab would have been looking at the back of every signal on the line.
    //
    // The figures on the plates. Only the four I can draw exactly are used: a wrongly shaped numeral on
    // a plate he reads is worse than a number used twice.
    static readonly string[] PlateNumbers =
    {
        "\u0665\u0667", "\u0667\u0665", "\u0665\u0660", "\u0667\u0660", "\u0665\u0661", "\u0667\u0661",
        "\u0665\u0667", "\u0667\u0665", "\u0665\u0660", "\u0667\u0660", "\u0665\u0661", "\u0667\u0661"
    };
    int plateIndex;

    // Every piece of the signal goes through here, so a change of shape is one place and not twelve.
    GameObject Part(PrimitiveType kind, string name, Vector3 position, Quaternion rotation, Vector3 scale, Material material)
    {
        var go = GameObject.CreatePrimitive(kind);
        go.name = name;
        go.transform.position = position;
        go.transform.rotation = rotation;
        go.transform.localScale = scale;
        var collider = go.GetComponent<Collider>();
        if (collider != null) Destroy(collider);
        var renderer = go.GetComponent<Renderer>();
        if (renderer != null) renderer.sharedMaterial = material;
        return go;
    }

    void BuildPost(float s, int road, float headHeight, bool onPlatform)
    {
        var origin = AlexandriaPath.At(300f, 0f, 0f);
        float offsetX = 8.55f - origin.x;
        float offsetZ = 300f - origin.z;
        var p = AlexandriaPath.At(s, 0f, 0f);
        var rot = Quaternion.Euler(0f, AlexandriaPath.Heading(s), 0f);
        var across = rot * Vector3.right;
        // Beside its own road, on the outside of the pair: the rail's outer edge is 0.72 m from that
        // road's centre, so a post 2.6 m out from the road centre stands clear of every wheel. On a
        // platform it stands at the platform edge instead.
        float side = road == 0 ? -1f : 1f;
        float lateral = onPlatform ? RoadLateral(road) + side * 1.9f : RoadLateral(road) + side * 2.6f;
        // A post past Sidi Gaber stands on the bank, not at the foot of it.
        float bank = AlexandriaPath.RailLift(s);
        var foot = new Vector3(p.x + offsetX, (onPlatform ? 0.72f : 0f) + bank, p.z + offsetZ) + across * lateral;

        var faceRot = FaceFor(rot, road);
        var fwd = faceRot * Vector3.forward;
        var right = faceRot * Vector3.right;

        float poleTop = headHeight + 1.95f;
        Part(PrimitiveType.Cylinder, "signal post", foot + Vector3.up * (poleTop * 0.5f), rot,
             new Vector3(0.17f, poleTop * 0.5f, 0.17f), galvanised);

        // The triangular bracket foot: a base plate with four gussets splaying out to it.
        Part(PrimitiveType.Cube, "signal foot plate", foot + Vector3.up * 0.035f, rot,
             new Vector3(0.62f, 0.07f, 0.62f), galvanised);
        for (int i = 0; i < 4; i++)
        {
            float yaw = i * 90f;
            var dir = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            Part(PrimitiveType.Cube, "signal foot gusset", foot + Vector3.up * 0.26f + rot * (dir * 0.19f),
                 rot * Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(-17f, 0f, 0f),
                 new Vector3(0.05f, 0.46f, 0.36f), galvanised);
        }

        // The ladder, bolted to the pole and running up to the head: it stood away from the pole as
        // a separate thing and stopped short. It now sits against it with a bracket every metre and
        // a half, and reaches the underside of the head.
        float ladderFrom = 0.85f, ladderTo = headHeight + 0.25f;
        const float ladderSide = -0.20f;
        for (int i = 0; i < 2; i++)
        {
            float lx = ladderSide + (i == 0 ? -0.19f : 0.19f);
            Part(PrimitiveType.Cube, "signal ladder stile",
                 foot + Vector3.up * ((ladderFrom + ladderTo) * 0.5f) + right * lx + fwd * 0.15f, faceRot,
                 new Vector3(0.055f, ladderTo - ladderFrom, 0.055f), galvanised);
        }
        for (float y = ladderFrom + 0.6f; y < ladderTo - 0.4f; y += 1.5f)
        {
            Part(PrimitiveType.Cube, "signal ladder bracket",
                 foot + Vector3.up * y + right * (ladderSide - 0.19f) + fwd * 0.07f, faceRot,
                 new Vector3(0.05f, 0.05f, 0.20f), galvanised);
            Part(PrimitiveType.Cube, "signal ladder bracket",
                 foot + Vector3.up * y + right * (ladderSide + 0.19f) + fwd * 0.07f, faceRot,
                 new Vector3(0.05f, 0.05f, 0.20f), galvanised);
        }
        int rungs = Mathf.FloorToInt((ladderTo - ladderFrom) / 0.32f);
        for (int i = 0; i <= rungs; i++)
        {
            float y = ladderFrom + i * 0.32f;
            Part(PrimitiveType.Cube, "signal ladder rung",
                 foot + Vector3.up * y + right * ladderSide + fwd * 0.13f, faceRot,
                 new Vector3(0.44f, 0.04f, 0.04f), galvanised);
        }

        // The main head, high up on the pole.
        var headCentre = foot + Vector3.up * (headHeight + 0.78f) + fwd * 0.20f;
        var h = new Head { chainage = s, name = "signal at " + s.ToString("F0") + " m road " + road, mainCentre = headCentre, road = road };
        HeadAssembly(headCentre, faceRot, 1f, out h.red, out h.amber, out h.green);
        heads.Add(h);

        // The subsidiary signal below it, set to one side on the same pole, with its red and white
        // marker plate behind it.
        var sub = foot + Vector3.up * (headHeight - 0.58f) + fwd * 0.16f + right * 0.48f;
        Part(PrimitiveType.Cube, "subsidiary marker plate", sub - fwd * 0.07f, faceRot,
             new Vector3(0.46f, 0.46f, 0.03f), white);
        for (int i = 0; i < 4; i++)
        {
            float dx = (i % 2 == 0 ? -1f : 1f) * 0.155f;
            float dy = (i < 2 ? 1f : -1f) * 0.155f;
            Part(PrimitiveType.Cube, "subsidiary marker",
                 sub - fwd * 0.045f + right * dx + Vector3.up * dy,
                 faceRot * Quaternion.Euler(0f, 0f, 45f), new Vector3(0.085f, 0.085f, 0.02f), markerRed);
        }
        Part(PrimitiveType.Cube, "subsidiary head", sub, faceRot, new Vector3(0.34f, 0.34f, 0.13f), headBlack);
        LensUnit(sub + fwd * 0.065f, faceRot, 0.16f);

        // The junction box at mid height, with the conduit running up to the head.
        var boxAt = foot + Vector3.up * (headHeight - 1.05f) + fwd * 0.15f;
        Part(PrimitiveType.Cube, "signal junction box", boxAt, faceRot, new Vector3(0.30f, 0.42f, 0.17f), postGrey);
        Part(PrimitiveType.Cylinder, "signal conduit", boxAt + Vector3.up * 0.72f + right * 0.10f - fwd * 0.02f,
             Quaternion.Euler(0f, 0f, 0f), new Vector3(0.055f, 0.72f, 0.055f), postGrey);

        // The numbered plate, the figures in Arabic-Indic with the red band under them.
        // Clear of the ladder, which stands on the other side of the pole and hid half the number.
        var plateAt = foot + Vector3.up * (headHeight - 1.68f) + fwd * 0.14f + right * 0.30f;
        Part(PrimitiveType.Cube, "signal number plate", plateAt, faceRot, new Vector3(0.44f, 0.34f, 0.03f),
             PlateMaterial(PlateNumbers[plateIndex++ % PlateNumbers.Length]));
    }

    // The head on its own: surround, recessed face, rim, and the three hooded lenses. Shared by the
    // posts and the gantry, so both ends of the line carry the same shape.
    void HeadAssembly(Vector3 centre, Quaternion faceRot, float scale,
                      out Renderer redLens, out Renderer amberLens, out Renderer greenLens)
    {
        var fwd = faceRot * Vector3.forward;
        var right = faceRot * Vector3.right;
        Part(PrimitiveType.Cube, "signal surround", centre, faceRot,
             new Vector3(0.66f, 1.62f, 0.09f) * scale, white);
        Part(PrimitiveType.Cube, "signal face", centre + fwd * 0.065f * scale, faceRot,
             new Vector3(0.54f, 1.50f, 0.05f) * scale, headBlack);
        // The raised white rim, four bars round the face.
        Part(PrimitiveType.Cube, "signal rim", centre + fwd * 0.105f * scale + Vector3.up * 0.785f * scale, faceRot,
             new Vector3(0.66f, 0.075f, 0.10f) * scale, white);
        Part(PrimitiveType.Cube, "signal rim", centre + fwd * 0.105f * scale - Vector3.up * 0.785f * scale, faceRot,
             new Vector3(0.66f, 0.075f, 0.10f) * scale, white);
        Part(PrimitiveType.Cube, "signal rim", centre + fwd * 0.105f * scale + right * 0.295f * scale, faceRot,
             new Vector3(0.075f, 1.62f, 0.10f) * scale, white);
        Part(PrimitiveType.Cube, "signal rim", centre + fwd * 0.105f * scale - right * 0.295f * scale, faceRot,
             new Vector3(0.075f, 1.62f, 0.10f) * scale, white);
        // Three lenses, top red, middle yellow, bottom green, the order the eye expects.
        redLens = LensUnit(centre + Vector3.up * 0.50f * scale, faceRot, 0.30f * scale);
        amberLens = LensUnit(centre, faceRot, 0.30f * scale);
        greenLens = LensUnit(centre - Vector3.up * 0.50f * scale, faceRot, 0.30f * scale);
    }

    // One lens in its hood: the barrel is a cylinder lying along the line of sight, and the lens sits on
    // its front face so it reads as a lit disc inside a dark ring, the way his photograph shows.
    Renderer LensUnit(Vector3 centre, Quaternion faceRot, float size)
    {
        var fwd = faceRot * Vector3.forward;
        // His photograph: each lens sits down inside a barrel with a lip, so the lens is a circle
        // inside a black ring with real depth. The barrel is deeper than the lens is wide and wider
        // than the lens, and the lens is a flat disc in its mouth rather than a ball on a plate.
        float depth = size * 1.55f;
        Part(PrimitiveType.Cylinder, "signal hood", centre + fwd * (depth * 0.5f),
             faceRot * Quaternion.Euler(90f, 0f, 0f), new Vector3(size * 1.40f, depth * 0.5f, size * 1.40f), headBlack);
        // The lip: a slightly wider ring at the mouth, so the hood has a rim and casts its own line.
        Part(PrimitiveType.Cylinder, "signal hood lip", centre + fwd * (depth - 0.02f),
             faceRot * Quaternion.Euler(90f, 0f, 0f), new Vector3(size * 1.52f, 0.02f, size * 1.52f), headBlack);
        var lens = Part(PrimitiveType.Sphere, "signal lens", centre + fwd * (depth + 0.005f), faceRot,
                        new Vector3(size * 0.86f, size * 0.86f, size * 0.10f), darkRed);
        return lens.GetComponent<Renderer>();
    }

    // The two heads on the Al-Hadra gantry, at the positions the station builder puts them in. The same
    // head shape as the posts, without the pole and the ladder, standing on the beam.
    void GantryHeads()
    {
        var origin = AlexandriaPath.At(300f, 0f, 0f);
        float offsetX = 8.55f - origin.x;
        float offsetZ = 300f - origin.z;
        const float s = 2565f;
        var p = AlexandriaPath.At(s, 0f, 0f);
        var rot = Quaternion.Euler(0f, AlexandriaPath.Heading(s), 0f);
        var across = rot * Vector3.right;
        for (int road = 0; road < Roads; road++)
        {
            var faceRot = FaceFor(rot, road);
            float lateral = RoadLateral(road);
            var centre = new Vector3(p.x + offsetX, 0f, p.z + offsetZ) + across * lateral + Vector3.up * 9.15f;
            var h = new Head { chainage = s, name = "gantry head over road " + road, mainCentre = centre, road = road };
            HeadAssembly(centre, faceRot, 0.85f, out h.red, out h.amber, out h.green);
            heads.Add(h);
        }
        Debug.Log("[SIGNALS] the gantry at " + s.ToString("F0") + " m stands inside block " + BlockOf(s)
                  + " and repeats that block's aspect: it is a repeater, not a signal protecting a block of its own");
    }

    // Where the main head at this chainage stands, for the camera that frames it.
    public Vector3 HeadCentre(float chainage)
    {
        for (int i = 0; i < heads.Count; i++)
            if (Mathf.Abs(heads[i].chainage - chainage) < 1f) return heads[i].mainCentre;
        return Vector3.zero;
    }

    // The plate as a texture: white, the figures in black, the red band under them.
    Material PlateMaterial(string digits)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var material = new Material(shader) { name = "signal number plate " + digits };
        var tex = PlateTexture(digits);
        if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", tex);
        if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", tex);
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.25f);
        return material;
    }

    static Texture2D PlateTexture(string digits)
    {
        const int W = 168, H = 126;
        var paper = new Color(0.94f, 0.94f, 0.91f);
        var band = new Color(0.78f, 0.09f, 0.07f);
        var px = new Color[W * H];
        for (int i = 0; i < px.Length; i++) px[i] = paper;
        // The red band sits in the lower part of the plate with white above and below it, as his
        // photograph shows, rather than filling the bottom edge.
        for (int y = 30; y < 58; y++)
            for (int x = 0; x < W; x++) px[y * W + x] = band;
        int n = digits.Length;
        for (int k = 0; k < n; k++)
        {
            int cx = W / 2 + (k - (n - 1) / 2) * 54;
            DrawGlyph(px, W, H, digits[k], cx, 88);
        }
        var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
        tex.SetPixels(px);
        tex.Apply();
        tex.name = "signal plate " + digits;
        return tex;
    }

    // The four figures, drawn as strokes: the circle with its stem, the two arms meeting at the bottom,
    // the dot and the upright.
    static void DrawGlyph(Color[] px, int W, int H, char glyph, int cx, int cy)
    {
        var ink = new Color(0.05f, 0.05f, 0.05f);
        if (glyph == '\u0665')
        {
            Ring(px, W, H, cx, cy - 5, 17, 5, ink);
            Bar(px, W, H, cx, cy + 11, cx, cy + 24, 5, ink);
        }
        else if (glyph == '\u0667')
        {
            Bar(px, W, H, cx - 16, cy + 21, cx, cy - 19, 5, ink);
            Bar(px, W, H, cx + 16, cy + 21, cx, cy - 19, 5, ink);
        }
        else if (glyph == '\u0660')
        {
            Disc(px, W, H, cx, cy, 6, ink);
        }
        else
        {
            Bar(px, W, H, cx, cy - 21, cx, cy + 23, 5, ink);
        }
    }

    static void Plot(Color[] px, int W, int H, int x, int y, Color c)
    {
        if (x < 0 || y < 0 || x >= W || y >= H) return;
        px[y * W + x] = c;
    }

    static void Disc(Color[] px, int W, int H, int cx, int cy, int r, Color c)
    {
        for (int y = -r; y <= r; y++)
            for (int x = -r; x <= r; x++)
                if (x * x + y * y <= r * r) Plot(px, W, H, cx + x, cy + y, c);
    }

    static void Ring(Color[] px, int W, int H, int cx, int cy, int r, int thickness, Color c)
    {
        for (int y = -r - thickness; y <= r + thickness; y++)
            for (int x = -r - thickness; x <= r + thickness; x++)
            {
                float d = Mathf.Sqrt(x * x + y * y);
                if (d <= r && d >= r - thickness) Plot(px, W, H, cx + x, cy + y, c);
            }
    }

    static void Bar(Color[] px, int W, int H, int x0, int y0, int x1, int y1, int thickness, Color c)
    {
        int steps = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0));
        if (steps == 0) steps = 1;
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps;
            int x = Mathf.RoundToInt(Mathf.Lerp(x0, x1, t));
            int y = Mathf.RoundToInt(Mathf.Lerp(y0, y1, t));
            Disc(px, W, H, x, y, thickness / 2, c);
        }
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
        float shortest = float.MaxValue;
        for (int i = 0; i < Boundaries.Length; i++)
        {
            float to = i + 1 < Boundaries.Length ? Boundaries[i + 1] : LineEnd;
            shortest = Mathf.Min(shortest, to - Boundaries[i]);
        }
        Debug.Log("[SIGNALS] blocks: " + string.Join("; ", lines.ToArray())
                  + "; shortest block " + shortest.ToString("F0") + " m, longest "
                  + (LineEnd - Boundaries[0]).ToString("F0") + " m of line");
    }

    void Update()
    {
        // Every frame, not a few times a second: he was told the signal goes red the instant the nose
        // passes it, and at four reads a second a train at speed is seven metres past the post before
        // the aspect changes. Twelve heads and three material swaps a frame costs nothing.
        if (drive == null) drive = FindObjectOfType<TrainDrive>();
        if (drive == null) return;
        // The locomotive's nose, not its centre. He was explicit: the signal goes red the moment the
        // locomotive passes it, and the locomotive only, not the whole train. The nose is 5.04 m
        // ahead of the consist origin, so that is the point tested against the block boundary. The
        // pass trigger and the occupancy rule are the same test, so they cannot disagree.
        float train = drive.Chainage + NoseAhead;

        // Which block the train is standing in, on its own road. The other road carries nothing, so
        // its blocks are clear and its signals stay green: a signal on the other road must never go
        // red because of this train. The two roads are joined only at the Ramses throat and at the
        // Hadra sidings, and neither is signalled as one block, so they stay independent here.
        int occupied = -1;
        for (int i = 0; i < Boundaries.Length; i++)
        {
            float from = Boundaries[i];
            float to = i + 1 < Boundaries.Length ? Boundaries[i + 1] : LineEnd;
            if (train >= from && train < to) { occupied = i; break; }
        }
        int occupiedHere = occupied;

        for (int i = 0; i < heads.Count; i++)
        {
            var h = heads[i];
            int block = BlockOf(h.chainage);
            if (block < 0) continue;
            bool ahead = OccupiedOn(h.road, block, occupiedHere);
            bool next = OccupiedOn(h.road, block + 1, occupiedHere);
            if (ahead) Set(h, 2);
            else if (next) Set(h, 1);
            else Set(h, 0);
        }

        if (occupiedHere != lastOccupied)
        {
            lastOccupied = occupiedHere;
            Debug.Log("[SIGNALS] locomotive nose at " + train.ToString("F0") + " m, block " + occupiedHere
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
        // Each road is checked on its own: walking both roads in one line would read a green on the
        // other road as a green in front of a red, which is not what the rule says.
        var text = "";
        int breaks = 0;
        for (int road = 0; road < Roads; road++)
        {
            var order = new List<Head>();
            for (int i = 0; i < heads.Count; i++) if (heads[i].road == road) order.Add(heads[i]);
            order.Sort((a, b) => a.chainage.CompareTo(b.chainage));
            if (text.Length > 0) text += " / ";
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
        }
        return text + (breaks == 0 ? " consistent" : " " + breaks + " breaks");
    }
}
