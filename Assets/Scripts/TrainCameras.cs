using UnityEngine;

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

    void Start()
    {
        if (drive == null) drive = FindObjectOfType<TrainDrive>();
        if (cam == null) cam = Camera.main;
        if (cam == null) Debug.LogWarning("[CAM] no main camera for the train views");
    }

    public bool HasCamera { get { return cam != null; } }

    public string ViewName { get { return Names[Mathf.Clamp(view, 0, Names.Length - 1)]; } }

    public void Cycle()
    {
        view = (view + 1) % Names.Length;
        Debug.Log("[CAM] view " + Names[view]);
    }

    void LateUpdate()
    {
        try
        {
            Place();
        }
        catch (System.Exception e)
        {
            if (!reportedMissing) { Diag.Fault("cameras", e); reportedMissing = true; }
        }
    }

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

        switch (view)
        {
            case 1: // over the driver's shoulder, looking down the line
            {
                // Just ahead of the locomotive's nose rather than inside it: the cab camera at
                // 9 m sat in the body and showed nothing.
                cam.transform.position = centre + new Vector3(0f, 3.6f, 12.2f * dir);
                cam.transform.rotation = Quaternion.LookRotation(new Vector3(0f, -0.04f, dir), Vector3.up);
                break;
            }
            case 3: // alongside a coach, low and close: the bogies and the wheels
            {
                var from = centre + new Vector3(9f, 1.9f, -60f * dir);
                var at = centre + new Vector3(0f, 1.3f, -62f * dir);
                cam.transform.position = from;
                cam.transform.rotation = Quaternion.LookRotation((at - from).normalized, Vector3.up);
                break;
            }
            case 2: // behind the tail, following
            {
                // Beyond the tail, not inside it: the train is 276 m long behind the locomotive.
                var from = centre + new Vector3(0f, 13f, -330f * dir);
                cam.transform.position = from;
                cam.transform.rotation = Quaternion.LookRotation((centre + Vector3.up * 2.5f) - from, Vector3.up);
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
                var from = centre + new Vector3(15f, 5.2f, 44f * dir);
                var at = centre + new Vector3(0f, 2.4f, 4f * dir);
                cam.transform.position = from;
                cam.transform.rotation = Quaternion.LookRotation((at - from).normalized, Vector3.up);
                break;
            }
        }
    }
}
