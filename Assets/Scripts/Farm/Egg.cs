using UnityEngine;

/// <summary>
/// Egg inside the pen. The player picks it up by standing close to the fence.
/// Eggs do not pile up forever: the storage holds Inventory.MaxEggs, and the pen holds only a few eggs
/// (chickens stop laying while MaxInPen eggs are lying around).
/// </summary>
public class Egg : MonoBehaviour
{
    public const int MaxInPen = 6;
    public static int Count { get; private set; }

    public float pickupRange = 3.1f;
    float fullToast;

    void OnEnable() { Count++; }
    void OnDisable() { Count--; }

    void Update()
    {
        var player = PlayerController.Instance;
        if (player == null || !GameManager.Instance.IsPlaying) return;
        if (Vector2.Distance(player.transform.position, transform.position) > pickupRange) return;

        var inv = Inventory.Instance;
        if (inv.Get(ItemType.Egg) >= Inventory.MaxEggs)
        {
            if (Time.time > fullToast) { fullToast = Time.time + 3f; Toast.Show("Egg storage is full"); }
            return;
        }
        inv.Add(ItemType.Egg, 1);
        Sfx.Play("farm_pickup", 0.9f, 0.1f);
        Destroy(gameObject);
    }
}
