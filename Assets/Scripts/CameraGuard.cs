using UnityEngine;

// One camera, always.
//
// A model that carries its own camera takes the picture over the moment it is instantiated, and
// Unity does not define a draw order between cameras of equal depth, so the frame can come from a
// camera nobody meant to render. That is what happened with his coach: ten coaches, ten preview
// cameras, and a picture that never moved however far the game camera travelled. The scene build
// stops those cameras being imported, and this makes the game itself keep the promise: on start,
// any camera that is not the one on this object is removed and named in the log.
public class CameraGuard : MonoBehaviour
{
    void Awake()
    {
        int removed = 0;
        foreach (var camera in FindObjectsOfType<Camera>())
        {
            if (camera.transform == transform) continue;
            Debug.Log("[CAM] removing a camera nobody built: " + camera.name + " at " + camera.transform.position.ToString("F0"));
            Destroy(camera.gameObject);
            removed++;
        }
        if (removed > 0) Debug.Log("[CAM] cameras removed on start: " + removed);
    }
}
