using UnityEngine;
using UnityEngine.Rendering;

// Three views the player can cycle with the camera button: standing beside the train at the
// platform, looking over the driver's shoulder out of the cab, and following behind the tail.
// Each one reads the consist every frame, so the view travels with the train instead of
// watching it leave.
public class TrainCameras : MonoBehaviour
{
    public TrainDrive drive;
    public Camera cam;
    public int view;

    static readonly string[] Names = { "platform", "cab", "behind", "coach" };
    bool reportedMissing;

    // Free look: a drag orbits the camera around the train from wherever the last view left it,
    // which is what he meant by the camera turning. The button still snaps between the four views.
    public static int TouchesSeen;
    // Head angles for the cab view: a drag turns the driver's head instead of orbiting the train,
    // which is what he asked for when he said he wants to look left and right from inside.
    public float cabYaw, cabPitch;
    public static float LastDelta;
    public static float Yaw;

    bool freeLook;
    bool dragging;
    bool candidate;
    float yaw, pitch, distance = 34f;

    void Start()
    {
        if (drive == null) drive = FindObjectOfType<TrainDrive>();
        if (cam == null) cam = GetComponent<Camera>();
        if (cam == null) cam = Camera.main;
        if (cam == null) Debug.LogWarning("[CAM] no main camera for the train views");
        else if (cam.transform != transform)
            Diag.Note("cameras: the rig is not on the camera it drives");
    }

    public bool HasCamera { get { return cam != null; } }

    public string DebugState
    {
        get
        {
            return (freeLook ? "free" : "preset") + " yaw " + yaw.ToString("F0")
                   + " pitch " + pitch.ToString("F0") + " d " + distance.ToString("F0");
        }
    }

    public string ViewName { get { return Names[Mathf.Clamp(view, 0, Names.Length - 1)]; } }

    // The cab view starts looking straight down the line each time it is selected.
    public void ResetCabLook() { cabYaw = 0f; cabPitch = 0f; }

    // Driven by the HUD's pointer, which is the input path that works on the phone.
    public void BeginOrbit()
    {
        if (drive == null || drive.consist == null || cam == null) return;
        AdoptCurrentPose(drive.consist.position);
    }

    public void OrbitBy(Vector2 delta)
    {
        if (view == 1)
        {
            // Inside the cab the drag turns the head, not the whole camera round the train.
            cabYaw = Mathf.Clamp(cabYaw + delta.x * 0.22f, -115f, 115f);
            cabPitch = Mathf.Clamp(cabPitch - delta.y * 0.18f, -35f, 30f);
            freeLook = false;
            LastDelta = delta.magnitude;
            TouchesSeen++;
            return;
        }
        yaw += delta.x * 0.22f;
        pitch = Mathf.Clamp(pitch - delta.y * 0.18f, 4f, 78f);
        freeLook = true;
        Yaw = yaw;
        LastDelta = delta.magnitude;
        TouchesSeen++;
    }

    // Used by the capture to prove the orbit path itself, without a finger.
    public void SimulateDrag(float dx, float dy)
    {
        if (drive == null || drive.consist == null) return;
        BeginOrbit();
        OrbitBy(new Vector2(dx, dy));
        Place();
        Debug.Log("[CAM] simulated drag: yaw now " + yaw.ToString("F1") + ", pitch " + pitch.ToString("F1")
                  + ", camera at " + cam.transform.position.ToString("F1"));
    }

    // Pinch zoom, from the same event stream as the drag so it cannot fight the rig. A scale above
    // one pushes the camera away from the train, below one brings it in. Clamped so he cannot pinch
    // through the train or out past the sky.
    public static float Distance;

    public void ZoomBy(float scale)
    {
        if (drive == null || drive.consist == null || cam == null) return;
        if (!freeLook) AdoptCurrentPose(drive.consist.position);
        distance = Mathf.Clamp(distance * scale, 6f, 160f);
        freeLook = true;
        Distance = distance;
        ZoomCount++;
    }

    public static int ZoomCount;

    public void Cycle()
    {
        view = (view + 1) % Names.Length;
        if (view == 1) ResetCabLook();
        freeLook = false;          // the view preset takes over until the next drag
        Debug.Log("[CAM] view " + Names[view]);
    }

    Vector3 Focus(Vector3 centre) { return centre + Vector3.up * 2.2f; }

    // No input here any more. Every Input.* call on his phone came back as garbage, and the yaw
    // blew up to -168196800 from a touch delta that was never real, so the camera is driven only
    // by the HUD's event stream, which is the path his buttons already prove works.


    float lastPinch;

    // Start the orbit from where the camera already stands, so a drag takes over from the view
    // the button left instead of jumping.
    void AdoptCurrentPose(Vector3 centre)
    {
        if (cam == null) return;
        var rel = cam.transform.position - Focus(centre);
        distance = Mathf.Clamp(rel.magnitude, 10f, 70f);
        pitch = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(rel.y / Mathf.Max(0.01f, rel.magnitude), -1f, 1f)) * Mathf.Rad2Deg, 4f, 78f);
        yaw = Mathf.Atan2(-rel.x, -rel.z) * Mathf.Rad2Deg;
    }

    // The standard construction: the rig sits on the camera object itself and places it in
    // LateUpdate, after everything else in the frame has moved. Unity's own issue tracker records
    // that a camera moved inside beginCameraRendering is not drawn where it was moved to, which is
    // why this is not done from a render hook.
    void LateUpdate()
    {
        SafePlace("late");
    }

    int enabledCameras = 1;
    int rigs = 1;

    // Counted now and then rather than on every probe draw: the line is redrawn twice a frame and
    // a scene search that often would cost more than the whole camera.
    void CountCameras()
    {
        if (Time.frameCount % 120 != 1) return;
        int count = 0;
        foreach (var c in FindObjectsOfType<Camera>()) if (c.enabled) count++;
        enabledCameras = count;
        rigs = FindObjectsOfType<TrainCameras>().Length;
    }

    void SafePlace(string from)
    {
        try
        {
            CountCameras();
            Place();
            placedBy = from;
        }
        catch (System.Exception e)
        {
            if (!reportedMissing) { Diag.Fault("cameras", e); reportedMissing = true; }
        }
    }

    // What the probe line prints: where the camera really stands and which way it looks, taken
    // from the transform itself rather than from the orbit's own numbers. If the picture ever
    // stops following a drag again, this says whether the transform moved and something else
    // rendered, or the transform never moved at all.
    public string CameraState
    {
        get
        {
            if (cam == null) return "no cam";
            var e = cam.transform.eulerAngles;
            return "cams " + enabledCameras + (cam.enabled ? "" : " (off)") + " rigs " + rigs
                   + " at " + cam.transform.position.x.ToString("F0") + "," + cam.transform.position.y.ToString("F0")
                   + "," + cam.transform.position.z.ToString("F0")
                   + " look " + Mathf.DeltaAngle(0f, e.y).ToString("F0") + "/" + Mathf.DeltaAngle(0f, e.x).ToString("F0")
                   + " " + placedBy;
        }
    }

    string placedBy = "none";

    // Public so the build's proof renderer places the camera with this exact code instead of a
    // second copy of the numbers: the still is then the game's own view by construction.
    public void Place()
    {
        if (drive == null) drive = FindObjectOfType<TrainDrive>();
        if (cam == null) cam = Camera.main;
        if (cam == null)
        {
            foreach (var c in FindObjectsOfType<Camera>()) { cam = c; break; }
        }
        if (cam == null)
        {
            if (!reportedMissing) { Diag.Note("cameras: no camera to drive"); reportedMissing = true; }
            return;
        }
        if (drive == null || drive.consist == null) return;
        Vector3 centre = drive.consist.position;
        float dir = drive.reverser >= 0 ? 1f : -1f;

        if (freeLook)
        {
            LocoCab.ShowExterior(true);
            var focus = Focus(centre);
            var rotation = Quaternion.Euler(pitch, yaw, 0f);
            var position = focus + rotation * new Vector3(0f, 0f, -distance);
            position.y = Mathf.Max(position.y, 1.2f);      // never under the ground
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(focus - position, Vector3.up));
            return;
        }

        // Every other view looks at the train from outside, so the shell is back on.
        LocoCab.ShowExterior(true);
        switch (view)
        {
            case 1: // inside the cab, at the driver's seat, looking out over the desk
            {
                // Read off the locomotive every frame, so the view is fixed to the body and travels
                // with it rather than sitting in the world while the train pulls away.
                // The locomotive is the child of the consist that carries the body: looked up by name
                // rather than through the drive's vehicle list, which is private to it.
                Transform body = drive.consist;
                var loco = drive.consist.Find("Egyptian diesel");
                if (loco != null) body = loco;
                // The cab end of the model is its -z, so the seat sits just behind that end and the
                // view looks out along -z.
                LocoCab.ShowExterior(false);
                var seat = body.TransformPoint(new Vector3(-0.35f, LocoCab.FloorY + 1.45f, LocoCab.CabZ + 0.75f));
                var look = body.rotation * Quaternion.Euler(cabPitch, cabYaw, 0f) * Vector3.back;
                transform.SetPositionAndRotation(seat, Quaternion.LookRotation(look, Vector3.up));
                break;
            }
            case 3: // alongside a coach, low and close: the bogies and the wheels
            {
                var from = centre + new Vector3(9f, 1.9f, -60f * dir);
                var at = centre + new Vector3(0f, 1.3f, -62f * dir);
                transform.SetPositionAndRotation(from, Quaternion.LookRotation((at - from).normalized, Vector3.up));
                break;
            }
            case 2: // behind the tail, following
            {
                // Beyond the tail, not inside it: the train is 276 m long behind the locomotive.
                var from = centre + new Vector3(0f, 13f, -330f * dir);
                transform.SetPositionAndRotation(from, Quaternion.LookRotation((centre + Vector3.up * 2.5f) - from, Vector3.up));
                break;
            }
            default: // standing on the platform beside the train, looking along it
            {
                // Chosen from Blender previews: on the platform at x = 14.5, eye height, a little
                // ahead of the locomotive looking back down the train under the shed.
                // Beside the locomotive, a little ahead of it, looking back down the coaches:
                // the classic platform view, with the station behind the train.
                // Backed off to a front three-quarter: at 14 m ahead of the nose the whole
                // train sat outside the frame and the view read as an empty station.
                // Further back and higher, looking down the train toward the station, so the
                // platform frame shows the train AT the platform rather than empty track with
                // the station out of shot behind the camera.
                var from = centre + new Vector3(26f, 9f, 62f * dir);
                var at = centre + new Vector3(0f, 2.2f, -70f * dir);
                transform.SetPositionAndRotation(from, Quaternion.LookRotation((at - from).normalized, Vector3.up));
                break;
            }
        }
    }
}
