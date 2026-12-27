using UnityEngine;

// The track has to be in the player, not only in the editor's still.
//
// His phone showed coaches standing on grass with no rails while the still from the same scene
// showed them. So at run time this counts what the player actually has under the train, puts the
// count on the diagnostic strip, and if the imported track did not survive the build it lays a
// plain track of its own: two bright rails on pale sleepers over a gravel shoulder, the colours
// of his reference frames. A game with a plain track beats a game with none.
public class TrackGuard : MonoBehaviour
{
    public float railX = 6.25f;
    public float railTop = 0.257f;
    public float fromZ = 0f;
    public float toZ = 620f;

    public static int Chunks;
    public static int WithMaterial;
    public static bool Rebuilt;

    void Start()
    {
        var track = GameObject.Find("Road 5, his 1435 mm track");
        Chunks = 0;
        WithMaterial = 0;
        if (track != null)
        {
            foreach (var r in track.GetComponentsInChildren<Renderer>())
            {
                Chunks++;
                var mats = r.sharedMaterials;
                bool ok = mats != null && mats.Length > 0;
                if (ok) foreach (var m in mats) if (m == null) ok = false;
                if (ok) WithMaterial++;
            }
        }
        if (WithMaterial == 0)
        {
            Rebuilt = true;
            LayOwnTrack(track != null ? track.transform.parent : transform.parent);
        }
        Debug.Log("[TRACK] " + Chunks + " renderers under the line, " + WithMaterial
                  + " with material" + (Rebuilt ? ", laid a plain track" : ""));
    }

    static Material Plain(Color colour, float smoothness, float metallic)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var material = new Material(shader) { name = "track plain" };
        material.SetColor("_BaseColor", colour);
        material.SetFloat("_Smoothness", smoothness);
        material.SetFloat("_Metallic", metallic);
        return material;
    }

    void LayOwnTrack(Transform parent)
    {
        var root = new GameObject("Track laid at run time");
        root.transform.SetParent(parent, false);
        float length = toZ - fromZ;

        var gravel = Plain(new Color(0.40f, 0.35f, 0.29f), 0.12f, 0f);
        var sleeper = Plain(new Color(0.62f, 0.60f, 0.56f), 0.18f, 0f);
        var rail = Plain(new Color(0.85f, 0.86f, 0.88f), 0.78f, 0.55f);

        var bed = GameObject.CreatePrimitive(PrimitiveType.Cube);
        bed.name = "ballast";
        bed.transform.SetParent(root.transform, false);
        bed.transform.localScale = new Vector3(4.8f, 0.16f, length);
        bed.transform.localPosition = new Vector3(railX, 0.06f, fromZ + length * 0.5f);
        bed.GetComponent<Renderer>().sharedMaterial = gravel;
        Destroy(bed.GetComponent<Collider>());

        for (float z = fromZ; z < toZ; z += 0.65f)
        {
            var s = GameObject.CreatePrimitive(PrimitiveType.Cube);
            s.name = "sleeper";
            s.transform.SetParent(root.transform, false);
            s.transform.localScale = new Vector3(2.6f, 0.12f, 0.26f);
            s.transform.localPosition = new Vector3(railX, 0.20f, z);
            s.GetComponent<Renderer>().sharedMaterial = sleeper;
            Destroy(s.GetComponent<Collider>());
        }

        for (int side = -1; side <= 1; side += 2)
        {
            var r = GameObject.CreatePrimitive(PrimitiveType.Cube);
            r.name = "rail";
            r.transform.SetParent(root.transform, false);
            r.transform.localScale = new Vector3(0.07f, 0.12f, length);
            r.transform.localPosition = new Vector3(railX + side * 0.7175f, railTop - 0.06f, fromZ + length * 0.5f);
            r.GetComponent<Renderer>().sharedMaterial = rail;
            Destroy(r.GetComponent<Collider>());
        }
        Debug.Log("[TRACK] laid a plain track from z=" + fromZ + " to z=" + toZ + " at x=" + railX);
    }
}
