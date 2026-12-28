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

        // One sun as well. The scene is lit by a single directional light at the root, and a model
        // that carries a light brings its own: the running game was found lit by five of them,
        // which is why the colours wash out to white. Anything that is not the root sun goes.
        int extra = 0;
        foreach (var light in FindObjectsOfType<Light>())
        {
            if (light.type != LightType.Directional) continue;
            if (light.transform.parent == null || light.name == "Sun") continue;
            Debug.Log("[CAM] removing a light that came in with a model: " + light.name);
            Destroy(light.gameObject);
            extra++;
        }
        if (extra > 0) Debug.Log("[CAM] lights removed on start: " + extra);
    }
}
