using System.Collections.Generic;
using UnityEngine;

// Drives the train the player is sitting in.
//
// The lever is one control, the way a driver's controller is: pushed up it notches the engine
// up through eight power steps, pulled down past the centre it applies the brake. The reverser
// decides which way the power goes. Speed comes out of the notch the engine is sitting at, so
// the sound, the wheels and the movement are all reading the same number instead of each
// guessing at it.
//
// The consist is one rigid thing on the rails: every vehicle hangs off the Consist root at a
// fixed offset, so moving the root moves the whole train and no coupling can stretch.
public class TrainDrive : MonoBehaviour
{
    public Transform consist;
    public float railTop = 0.257f;
    public float forwardLimit = 330f;     // metres the consist centre may run out of the station
    public float reverseLimit = -6f;

    // One row per notch, 0 is the engine idling with no power on.
    public float[] notchAccel = { 0f, 0.28f, 0.42f, 0.58f, 0.74f, 0.90f, 1.06f, 1.22f, 1.40f };
    public float[] notchSpeed = { 0f, 2.4f, 3.8f, 5.4f, 7.2f, 9.2f, 11.6f, 14.4f, 18.0f };

    public float brakeRate = 1.15f;
    public float rollingResistance = 0.10f;

    [Range(0f, 1f)] public float lever = 0.5f;   // 0 full brake, 0.5 neutral, 1 full power
    public int reverser = 1;                     // +1 forward, -1 reverse
    public int notch;
    public float brake;
    public float speed;                          // metres per second, signed
    public float distance;                       // metres run from where the consist started
    public bool hornPressed;

    public TrainCameras cameras;

    readonly List<RollingStockView> vehicles = new List<RollingStockView>();
    Vector3 consistStart;
    float startS;
    Vector3[] vehicleOffset;
    bool ready;

    public void Start()
    {
        if (consist == null)
        {
            var found = GameObject.Find("Consist");
            if (found != null) consist = found.transform;
        }
        if (consist == null)
        {
            Debug.LogError("[DRIVE] no consist to drive");
            enabled = false;
            return;
        }
        // He accepted lower graphics if that is what keeps it running. A 120 m shadow distance
        // on a 600 m station is the cheapest large saving, and nothing in the view is further off.
        QualitySettings.shadowDistance = 120f;
        QualitySettings.shadowCascades = 1;
        consistStart = consist.position;
        startS = consistStart.z;
        // The line runs 26,940 m and the consist may use all of it: the old 330 m limit stopped the
        // train dead a few hundred metres out of the station, which is the "it stops by itself" he
        // hit. It now stops 80 m short of the far end, and may reverse back to where it started.
        forwardLimit = Mathf.Max(330f, AlexandriaPath.Length - startS - 80f);
        reverseLimit = Mathf.Min(-6f, 320f - startS);
        Debug.Log("[DRIVE] forward limit " + forwardLimit.ToString("F0") + " m, reverse limit "
                  + reverseLimit.ToString("F0") + " m, from start " + startS.ToString("F0"));
        vehicles.AddRange(consist.GetComponentsInChildren<RollingStockView>(true));
        // Every vehicle keeps its own offset along the line, so it can be placed at its own
        // chainage. Adding one fixed world offset to the locomotive makes the coaches cut the
        // corner on a bend and bunch up behind it, which is visible on the S curve.
        vehicleOffset = new Vector3[vehicles.Count];
        for (int i = 0; i < vehicles.Count; i++)
            vehicleOffset[i] = vehicles[i].transform.position - consistStart;
        ready = true;
        ApplyLever(0.5f);
        Debug.Log("[DRIVE] consist ready: " + vehicles.Count + " vehicles, start z=" + consistStart.z.ToString("F1"));

        // The locomotive carries the exhaust. It is added here rather than in the scene builder so
        // there is one place that knows which vehicle is the locomotive.
        if (vehicles.Count > 0 && vehicles[0] != null)
        {
            var exhaust = vehicles[0].gameObject.AddComponent<Exhaust>();
            exhaust.drive = this;
        }
    }

    bool reportedFault;

    void Update()
    {
        if (!ready) return;
        // One exception must not stop the train: without this, a single fault in any frame
        // freezes the drive loop and the game looks dead from then on.
        try
        {
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            ReadKeys(dt);
            Step(dt);
            Apply();
        }
        catch (System.Exception e)
        {
            if (!reportedFault) { Diag.Fault("drive", e); reportedFault = true; }
        }
    }

    // Keyboard state as the HUD reports it. Nothing in this project reads the Input class any
    // more: on his phone those calls came back as garbage, and because the whole update is
    // guarded, one exception there stopped the drive before it ever stepped the train.
    bool keyUp, keyDown;

    void ReadKeys(float dt)
    {
        if (keyUp) lever += 0.75f * dt;
        if (keyDown) lever -= 0.75f * dt;
        lever = Mathf.Clamp01(lever);
    }

    public void KeyPressed(KeyCode key)
    {
        if (key == KeyCode.UpArrow || key == KeyCode.W) keyUp = true;
        if (key == KeyCode.DownArrow || key == KeyCode.S) keyDown = true;
        if (key == KeyCode.Space) SetHorn(true);
        if (key == KeyCode.R) CycleReverser();
        if (key == KeyCode.C && cameras != null) cameras.Cycle();
    }

    public void KeyReleased(KeyCode key)
    {
        if (key == KeyCode.UpArrow || key == KeyCode.W) keyUp = false;
        if (key == KeyCode.DownArrow || key == KeyCode.S) keyDown = false;
        if (key == KeyCode.Space) SetHorn(false);
    }

    // Runs the drive for one step without a frame loop. The CI check uses this to prove the
    // lever actually moves the train instead of only drawing a knob that moves.
    public void Simulate(float dt)
    {
        Step(dt);
        Apply();
    }

    void Step(float dt)
    {
        notch = Mathf.RoundToInt(Mathf.Clamp01((lever - 0.5f) * 2f) * 8f);
        brake = Mathf.Clamp01((0.5f - lever) * 2f);

        if (brake > 0.01f)
        {
            speed = Mathf.MoveTowards(speed, 0f, (brakeRate * brake + rollingResistance) * dt);
        }
        else if (notch > 0)
        {
            float target = notchSpeed[Mathf.Clamp(notch, 0, notchSpeed.Length - 1)] * reverser;
            // Pulling away, or pulling back after the lever was dropped: the notch sets the
            // speed the engine will hold, not an instant jump to it.
            float rate = notchAccel[Mathf.Clamp(notch, 0, notchAccel.Length - 1)];
            if (Mathf.Abs(speed) < Mathf.Abs(target) || Mathf.Sign(speed) != Mathf.Sign(target))
                speed = Mathf.MoveTowards(speed, target, rate * dt);
            else
                speed = Mathf.MoveTowards(speed, target, rate * 0.35f * dt);
        }
        else
        {
            speed = Mathf.MoveTowards(speed, 0f, rollingResistance * dt);
        }

        float delta = speed * dt;
        distance += delta;
        if (distance > forwardLimit) { distance = forwardLimit; speed = 0f; }
        if (distance < reverseLimit) { distance = reverseLimit; speed = 0f; }

        for (int i = 0; i < vehicles.Count; i++)
            if (vehicles[i] != null) vehicles[i].Advance(delta);
    }

    // The line is not straight: it leaves Misr due north and then bends away towards Sidi Gaber.
    // Moving the consist along a fixed forward vector took the train off the rails a few hundred
    // metres out, which is what he saw as the track ending. So the consist is placed on the
    // alignment itself, at the chainage it has run to, and turned to the heading there.
    // Where the locomotive is on the alignment, in metres from the station end. The signals ask this
    // to work out which block is occupied, so it is the same number the train itself is placed from.
    public float Chainage { get { return startS + distance; } }

    void Apply()
    {
        float s = startS + distance;
        Vector3 pos;
        float yaw;
        PointAt(s, out pos, out yaw);
        // The line climbs onto its bank from 4,730 m, so the height comes from the profile at the
        // chainage the train has reached rather than from where it started: held at the start height
        // the train sank into the embankment for the whole run past it.
        float y = railTop + AlexandriaPath.RailLift(s);
        consist.position = new Vector3(pos.x, y, pos.z);
        consist.rotation = Quaternion.Euler(0f, yaw, 0f);

        // Each vehicle on its own chainage: the locomotive's, less its own offset behind it.
        if (vehicleOffset != null)
        {
            for (int i = 0; i < vehicles.Count; i++)
            {
                if (vehicles[i] == null) continue;
                // A vehicle sits on the chord between its two bogie centres, not on its body
                // centre: that is what makes it cross a curve the way a real one does instead of
                // swinging round as a solid block. Half the bogie spacing is taken as seven
                // metres, which is about a third of a coach between pivots.
                const float HalfBogie = 7f;
                float sc = s + vehicleOffset[i].z;
                Vector3 front, rear;
                float yf, yr;
                PointAt(sc + HalfBogie, out front, out yf);
                PointAt(sc - HalfBogie, out rear, out yr);
                var mid = (front + rear) * 0.5f;
                var chord = front - rear;
                float yawV = Mathf.Atan2(chord.x, chord.z) * Mathf.Rad2Deg;

                // How much the line turns over one vehicle: the heading at the front bogie less the
                // heading at the rear one, across the 14 m between them. The square of the speed is
                // what a real vehicle leans by on that curve, so that is what drives the cant.
                float curvature = Mathf.DeltaAngle(yr, yf) / (2f * HalfBogie);   // degrees per metre
                float speed = Mathf.Abs(SpeedKmh);
                float cant = Mathf.Clamp(curvature * speed * speed * 0.0006f, -2.2f, 2.2f);

                // And a small bounce on top: two sine waves at frequencies that do not divide into
                // each other, with a different phase per vehicle, so eleven coaches never move
                // together and the eye does not find the loop. Amplitude grows with speed.
                float t = Time.time;
                float phase = i * 1.7f;
                float fast = Mathf.Sin(t * (7.4f + i * 0.31f) + phase) * 0.010f;
                float slow = Mathf.Sin(t * (3.1f + i * 0.17f) + phase * 2.3f) * 0.016f;
                float speed01 = Mathf.Clamp01(speed / 100f);
                float bob = (fast + slow) * speed01;
                float rock = Mathf.Sin(t * (2.3f + i * 0.21f) + phase) * 0.35f * speed01;

                vehicles[i].transform.position =
                    new Vector3(mid.x, railTop + AlexandriaPath.RailLift(sc) + vehicleOffset[i].y + bob, mid.z);
                vehicles[i].transform.rotation = Quaternion.Euler(0f, yawV, cant + rock);
            }
        }
    }

    // Where the track is at a chainage, and which way it runs there. The station's own roads are
    // straight along +z; past them the corridor is the alignment shifted so its pair lands on the
    // station's pair, and the road he drives is the right-hand one of that pair.
    //
    // It was the left-hand road until 04:26 on 31 Dec, when he asked for the right-hand road at Sidi
    // Gaber, the side by the vaulted white canopy. The two roads are 4.6 m apart at the station end
    // and 3.8 m at Sidi Gaber, so this moves the whole consist half a pair across: it now stops at
    // platform 4's face at Misr instead of platform 3's, and at platform 2's face at Sidi Gaber
    // instead of platform 1's, with the same 1.75 m to the edge. Signals.TrainRoad moved with it.
    void PointAt(float s, out Vector3 pos, out float yaw)
    {
        const float CorridorFrom = 300f;
        const float RailX = 10.85f;
        if (s <= CorridorFrom)
        {
            pos = new Vector3(RailX, 0f, s);
            yaw = 0f;
            return;
        }
        var origin = AlexandriaPath.At(CorridorFrom, 0f, 0f);
        float offsetX = 8.55f - origin.x;
        float offsetZ = CorridorFrom - origin.z;
        var a = AlexandriaPath.At(s, 0f, 0f);
        float rad = AlexandriaPath.Heading(s) * Mathf.Deg2Rad;
        var across = new Vector3(Mathf.Cos(rad), 0f, -Mathf.Sin(rad));
        // The same taper the track itself is laid with, so the train runs on the centre of its own
        // road. At a flat 2.3 m it ran 0.29 m outboard of the road at Sidi Gaber and the coach sides
        // overlapped the platform edge, which is what he saw as the train running on the platform.
        float progress = Mathf.InverseLerp(CorridorFrom, 4723f, s);
        float half = Mathf.Lerp(2.3f, 1.9f, progress);
        pos = new Vector3(a.x + offsetX, 0f, a.z + offsetZ) + across * half;
        yaw = AlexandriaPath.Heading(s);
    }

    // ---- what the controls talk to -------------------------------------------------------

    public void SetLever(float value)
    {
        ApplyLever(value);
    }

    public void NudgeLever(float step)
    {
        ApplyLever(lever + step);
    }

    void ApplyLever(float value)
    {
        lever = Mathf.Clamp01(value);
        notch = Mathf.RoundToInt(Mathf.Clamp01((lever - 0.5f) * 2f) * 8f);
        brake = Mathf.Clamp01((0.5f - lever) * 2f);
    }

    public void CycleReverser()
    {
        reverser = reverser > 0 ? -1 : 1;
        // A reverser is not a brake: the train has to be standing to change ends.
        if (Mathf.Abs(speed) > 0.6f) speed = Mathf.MoveTowards(speed, 0f, 0.4f);
    }

    public void SetHorn(bool down)
    {
        hornPressed = down;
    }

    public float SpeedKmh { get { return Mathf.Abs(speed) * 3.6f; } }
}
