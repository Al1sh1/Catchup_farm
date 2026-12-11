using UnityEngine;

/// <summary>
/// Well: just touch it (stand right next to its edge) and the water fills by itself.
/// A short circle timer (1.5 s) runs above the well; when it ends you get +1 water, repeats while you touch it.
/// </summary>
public class Well : MonoBehaviour
{
    public RadialTimer timer;
    public float touchMargin = 0.9f;     // how far from the well's edge still counts as touching (world units)
    public float gatherTime = 1.5f;

    Collider2D col;
    float t;
    bool active;

    void Awake() { col = GetComponent<Collider2D>(); }

    bool Touching(Vector2 feet)
    {
        Bounds b = col.bounds;
        b.Expand(new Vector3(touchMargin * 2f, touchMargin * 2f, 10f));
        return b.Contains(new Vector3(feet.x, feet.y, b.center.z));
    }

    void Update()
    {
        var player = PlayerController.Instance;
        bool near = player != null && GameManager.Instance.IsPlaying && Touching(player.transform.position)
                    && Inventory.Instance.HasRoom(ItemType.Water);      // the backpack holds 10 water
        if (near)
        {
            if (!active) { active = true; t = 0f; timer.SetVisible(true); Sfx.Play("farm_well_fill", 0.6f, 0f, 0f, 0.5f); }
            t += Time.deltaTime;
            if (t >= gatherTime)
            {
                Inventory.Instance.Add(ItemType.Water, 1);
                t = 0f;
                Sfx.Play("farm_well_fill", 0.6f, 0.05f);
            }
            timer.SetProgress(t / gatherTime);
        }
        else if (active)
        {
            active = false;
            t = 0f;
            timer.SetVisible(false);
        }
    }
}
