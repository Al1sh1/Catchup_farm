using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The delivery trucks. The game starts with one truck; after a few sent orders a second one comes,
/// later a third (three in a row on the road). Every truck has its own order and its own "character":
///   easy   - small amounts, no red (required) slots
///   normal - like the single truck
///   hard   - more pieces and more red slots, but every item in a red slot pays +1 coin
/// Every order has a favourite item (more of it, a little of the rest).
/// Order difficulty grows with the NUMBER of orders sent (OrdersDone), not with time.
/// </summary>
public class TruckFleet : MonoBehaviour
{
    public static TruckFleet Instance { get; private set; }

    public TruckManager[] trucks;          // 0 = middle (the first one), 1 = right, 2 = left
    [Tooltip("Orders sent before the 2nd and the 3rd truck start coming")]
    public int secondTruckAt = 3, thirdTruckAt = 8;

    [Header("Coins paid for one item in an order (balance)")]
    public int wheatPrice = 4;
    public int eggPrice = 3;
    public int tomatoPrice = 9;
    public int cornPrice = 14;
    [Tooltip("Extra coins for every item in a red (required) slot")]
    public int requiredBonus = 1;

    /// <summary>Orders sent so far (all trucks together).</summary>
    public int OrdersDone { get; private set; }

    /// <summary>How many trucks are working now (1..3).</summary>
    public int ActiveTrucks
    {
        get { return 1 + (OrdersDone >= secondTruckAt ? 1 : 0) + (OrdersDone >= thirdTruckAt ? 1 : 0); }
    }

    void Awake() { Instance = this; }

    public static int PriceOf(OrderItem i)
    {
        var t = Instance;
        switch (i)
        {
            case OrderItem.Tomato: return t != null ? t.tomatoPrice : 9;
            case OrderItem.Corn: return t != null ? t.cornPrice : 14;
            case OrderItem.Egg: return t != null ? t.eggPrice : 3;
            default: return t != null ? t.wheatPrice : 4;
        }
    }

    public static int RequiredBonus { get { return Instance != null ? Instance.requiredBonus : 1; } }

    public void OrderSent()
    {
        int before = ActiveTrucks;
        OrdersDone++;
        if (ActiveTrucks > before) Toast.Show("One more truck is coming!");
    }

    /// <summary>The parked truck the player stands next to (null if none).</summary>
    public TruckManager NearestParked(Vector2 pos, float range)
    {
        TruckManager best = null;
        float bd = range;
        foreach (var t in trucks)
        {
            if (t == null || !t.Parked || t.Slots == null) continue;
            float d = Vector2.Distance(pos, t.DockPoint);
            if (d < bd) { bd = d; best = t; }
        }
        return best;
    }

    /// <summary>A character for a new order that the other trucks on the road do not have yet.</summary>
    public TruckManager.Mood PickMood(TruckManager forTruck)
    {
        if (ActiveTrucks <= 1) return TruckManager.Mood.Normal;
        var free = new List<TruckManager.Mood> { TruckManager.Mood.Easy, TruckManager.Mood.Normal, TruckManager.Mood.Hard };
        foreach (var t in trucks)
            if (t != null && t != forTruck && t.Slots != null) free.Remove(t.CurrentMood);
        if (free.Count == 0) free.Add(TruckManager.Mood.Normal);
        return free[Random.Range(0, free.Count)];
    }
}
