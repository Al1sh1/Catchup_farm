using UnityEngine;

public enum OrderItem { Tomato, Wheat, Egg, Corn }

public class OrderSlot
{
    public OrderItem item;
    public int need;
    public int filled;
    public bool required;     // red = must be completed, blue = optional

    public bool Complete { get { return filled >= need; } }
    public ItemType Inv
    {
        get
        {
            switch (item)
            {
                case OrderItem.Tomato: return ItemType.Tomato;
                case OrderItem.Corn: return ItemType.Corn;
                case OrderItem.Egg: return ItemType.Egg;
                default: return ItemType.Wheat;
            }
        }
    }
    public int UnitPrice { get { return TruckFleet.PriceOf(item) + (required ? TruckFleet.RequiredBonus : 0); } }
}

/// <summary>
/// One delivery truck: drives in from the right, stops at its place (parkX), shows its own order
/// (red = required, blue = optional slots). When the order is sent it drives away to the left.
/// Every completed slot puts a box on the truck (iron box = required, wood box = optional).
/// TruckFleet decides how many trucks work (1..3) and keeps the prices.
/// </summary>
public class TruckManager : MonoBehaviour
{
    public enum Mood { Easy, Normal, Hard }

    [Tooltip("0 = first truck; 1 and 2 start working after more orders (TruckFleet)")]
    public int index;
    public Mood CurrentMood { get; private set; }

    public Transform cab;           // the truck sprite
    public Transform back;          // the truckback (railing) sprite
    public Transform boxes;         // container for boxes
    public Sprite woodBox, ironBox;
    // the truck has no collider: it is a ghost, the player can stand where it drives

    public float startX = 14.5f;
    public float parkX = 0f;
    public float leaveX = -14.5f;
    public float truckY = -8.625f;
    public float firstDelay = 4f;      // the first truck; a new 2nd / 3rd truck comes after a few seconds too
    public float minDelay = 10f, maxDelay = 18f;   // the truck comes back sooner

    public enum TState { Away, Arriving, Parked, Leaving }
    public TState State { get; private set; }
    public bool Parked { get { return State == TState.Parked; } }
    public OrderSlot[] Slots { get; private set; }
    public Vector2 DockPoint { get { return (Vector2)transform.position + new Vector2(0.5f, 0.4f); } }   // the truck bed

    float timer;

    int baseOrder;

    void Start()
    {
        timer = firstDelay + index * 2f;
        State = TState.Away;
        transform.position = new Vector3(startX, truckY, 0f);
        baseOrder = SpriteUtil.OrderFromY(truckY - 1f);
        SetOrder(false);
    }

    // a moving truck is drawn in front of the parked ones (they are ghosts and may pass through each other)
    void SetOrder(bool moving)
    {
        int order = baseOrder + (moving ? 6 : 0);
        cab.GetComponent<SpriteRenderer>().sortingOrder = order;
        back.GetComponent<SpriteRenderer>().sortingOrder = order + 2;
        foreach (Transform b in boxes) b.GetComponent<SpriteRenderer>().sortingOrder = order + 1;
    }

    void Update()
    {
        if (!GameManager.Instance.IsPlaying) return;
        Vector3 p = transform.position;

        switch (State)
        {
            case TState.Away:
                var fleet = TruckFleet.Instance;
                if (fleet != null && index >= fleet.ActiveTrucks) break;   // this truck does not work yet
                timer -= Time.deltaTime;
                if (timer <= 0f)
                {
                    NewOrder();
                    p.x = startX;
                    transform.position = p;
                    State = TState.Arriving;
                    SetOrder(true);
                    Sfx.Play("truck_arrive", 0.6f, 0.05f, 0.3f, 0.5f);
                }
                break;

            case TState.Arriving:
                float dist = p.x - parkX;
                float speed = Mathf.Clamp(dist * 1.3f, 1.2f, 5f);   // slows down when it reaches the stop
                p.x = Mathf.MoveTowards(p.x, parkX, speed * Time.deltaTime);
                transform.position = p;
                if (Mathf.Abs(p.x - parkX) < 0.01f) { State = TState.Parked; SetOrder(false); }
                break;

            case TState.Leaving:
                p.x -= Mathf.Min(7f, 0.8f + (parkX - p.x) * 1.4f) * Time.deltaTime;
                transform.position = p;
                if (p.x <= leaveX)
                {
                    ClearBoxes();
                    Slots = null;
                    State = TState.Away;
                    timer = Random.Range(minDelay, maxDelay);
                }
                break;
        }
    }

    // ---------- order ----------
    // Order difficulty grows with the number of orders sent (TruckFleet.OrdersDone), not with time:
    //   level 0-1 : 2 slots, eggs / wheat only, small amounts, no required (red) slot
    //   level 2-3 : 2-3 slots, + tomatoes, at most 1 red slot
    //   level 4-7 : 3 slots, + corn, 1 red slot (sometimes 2)
    //   level 8+  : 3-4 slots, any mix of red / blue, bigger amounts
    // The truck's character moves the level: easy -3 and never red, hard +3 and at least one red.
    // One favourite item gets more pieces, the other slots get fewer.
    // Items the player already carries are picked a bit more often.
    void NewOrder()
    {
        var fleet = TruckFleet.Instance;
        CurrentMood = fleet != null ? fleet.PickMood(this) : Mood.Normal;
        int done = fleet != null ? fleet.OrdersDone : 0;
        int lv = Mathf.Max(0, done + (CurrentMood == Mood.Easy ? -3 : (CurrentMood == Mood.Hard ? 3 : 0)));

        var pool = new System.Collections.Generic.List<OrderItem> { OrderItem.Egg, OrderItem.Wheat };
        if (lv >= 2) pool.Add(OrderItem.Tomato);
        if (lv >= 4) pool.Add(OrderItem.Corn);

        int n = lv < 2 ? 2 : (lv < 4 ? Random.Range(2, 4) : (lv < 8 ? 3 : Random.Range(3, 5)));
        n = Mathf.Min(n, pool.Count);

        int reds;
        if (lv < 2) reds = 0;
        else if (lv < 4) reds = Random.Range(0, 2);
        else if (lv < 8) reds = Random.value < 0.7f ? 1 : 2;
        else { int mode = Random.Range(0, 3); reds = mode == 0 ? 0 : (mode == 1 ? n : Random.Range(1, 3)); }
        if (CurrentMood == Mood.Easy) reds = 0;
        if (CurrentMood == Mood.Hard && done >= 1) reds = Mathf.Max(reds, 1);
        reds = Mathf.Min(reds, n);

        var redIdx = new System.Collections.Generic.List<int>();
        for (int i = 0; i < n; i++) redIdx.Add(i);
        for (int i = 0; i < n - reds; i++) redIdx.RemoveAt(Random.Range(0, redIdx.Count)); // keep 'reds' indexes

        int fav = Random.Range(0, n);   // the favourite slot: more of this item
        Slots = new OrderSlot[n];
        var inv = Inventory.Instance;
        for (int i = 0; i < n; i++)
        {
            // pick distinct items; what the player carries counts double
            var bag = new System.Collections.Generic.List<OrderItem>();
            foreach (var p in pool)
            {
                bag.Add(p);
                var probe = new OrderSlot { item = p };
                if (inv != null && inv.Get(probe.Inv) > 0) bag.Add(p);
            }
            var it = bag[Random.Range(0, bag.Count)];
            pool.Remove(it);

            bool rare = it == OrderItem.Tomato || it == OrderItem.Corn;
            int lo = rare ? 1 : 1 + lv / 4;
            int hi = rare ? Mathf.Min(3, 1 + lv / 4) : Mathf.Min(6, 2 + lv / 2);
            if (i == fav) { lo = hi; hi += rare ? 1 : 2; }         // a lot of the favourite item
            else if (n > 2) hi = Mathf.Max(lo, hi - 1);           // a bit less of the rest
            Slots[i] = new OrderSlot
            {
                item = it,
                need = Random.Range(lo, Mathf.Max(lo, hi) + 1),
                required = redIdx.Contains(i),
            };
        }
        ClearBoxes();
    }

    public bool TryFill(int i)
    {
        if (!Parked || Slots == null || i < 0 || i >= Slots.Length) return false;
        var s = Slots[i];
        if (s.Complete) return false;
        if (!Inventory.Instance.TryRemove(s.Inv, 1)) return false;
        s.filled++;
        if (s.Complete) RefreshBoxes();
        return true;
    }

    public bool RequiredDone
    {
        get
        {
            if (Slots == null) return false;
            foreach (var s in Slots) if (s.required && !s.Complete) return false;
            return true;
        }
    }

    public int TotalFilled { get { int n = 0; if (Slots != null) foreach (var s in Slots) n += s.filled; return n; } }

    public int Payout
    {
        get { int c = 0; if (Slots != null) foreach (var s in Slots) c += s.filled * s.UnitPrice; return c; }
    }

    public bool CanSend { get { return Parked && RequiredDone && TotalFilled > 0; } }

    public bool Send()
    {
        if (!CanSend) return false;
        int coins = Payout;
        Inventory.Instance.Add(ItemType.Coin, coins);
        Effects.CoinsGained(coins);
        Toast.Show("Order sent! +" + coins + " coins");
        if (TruckFleet.Instance != null) TruckFleet.Instance.OrderSent();
        Sfx.Play("farm_sell", 0.9f, 0f, 0.25f);
        Sfx.Play("truck_leave", 0.6f, 0.05f, 0.5f);
        State = TState.Leaving;
        SetOrder(true);
        return true;
    }

    // ---------- boxes ----------
    void ClearBoxes()
    {
        for (int i = boxes.childCount - 1; i >= 0; i--) Destroy(boxes.GetChild(i).gameObject);
    }

    void RefreshBoxes()
    {
        ClearBoxes();
        if (Slots == null) return;
        int k = 0;
        // box positions in the truck bed (pixels from the truck centre): two on the floor, then stacked on top
        Vector2[] pos = { new Vector2(5.5f, 1.5f), new Vector2(20.5f, 1.5f), new Vector2(5.5f, 14.5f), new Vector2(20.5f, 14.5f) };   // on the bed floor (5 px below the truck centre)
        int order = cab.GetComponent<SpriteRenderer>().sortingOrder + 1;
        foreach (var s in Slots)
        {
            if (!s.Complete) continue;
            var go = new GameObject("Box");
            go.transform.SetParent(boxes, false);
            go.transform.localPosition = new Vector3(pos[k].x / 16f, pos[k].y / 16f, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s.required ? ironBox : woodBox;
            sr.sortingOrder = order;   // (SetOrder keeps it between the cab and the railing)
            k++;
            if (k >= pos.Length) break;
        }
    }
}
