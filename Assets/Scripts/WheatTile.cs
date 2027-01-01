using UnityEngine;

// One patch of standing wheat. Cutting it drops it to stubble and says so, which is what the player
// sees change when the count goes up.
public class WheatTile : MonoBehaviour
{
    public bool cut;
    public int sheavesLeft = 3;      // a patch gives three armfuls before it is stubble
    Renderer[] parts;

    // The closest point of this patch to the player, so "reach the field" means the edge of the crop
    // and not the middle of a thirteen metre tile.
    public Vector3 NearestPointTo(Vector3 p)
    {
        var r = GetComponentInChildren<Renderer>();
        if (r == null) return transform.position;
        var b = r.bounds;
        return new Vector3(Mathf.Clamp(p.x, b.min.x, b.max.x), 0f, Mathf.Clamp(p.z, b.min.z, b.max.z));
    }

    public void Cut()
    {
        if (cut) return;
        if (parts == null) parts = GetComponentsInChildren<Renderer>();
        sheavesLeft--;
        if (sheavesLeft > 0)
        {
            // Cut back but still standing: the crop goes down in stages, so a patch is worth walking to.
            float h = 0.22f + 0.22f * sheavesLeft;
            transform.localScale = new Vector3(1f, h, 1f);
            return;
        }
        cut = true;
        transform.localScale = new Vector3(1f, 0.13f, 1f);
        var straw = new Color(0.62f, 0.52f, 0.30f);
        foreach (var r in parts)
        {
            if (r == null) continue;
            foreach (var m in r.materials)
            {
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", straw);
                if (m.HasProperty("_Color")) m.SetColor("_Color", straw);
            }
        }
    }
}
