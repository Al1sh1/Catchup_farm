using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Trap placement. After a trap / mine / doll is chosen in the shop, dashed "selection" markers appear
/// on the free spots along the roads; tap a marker to put the item there.
/// Seeds work the same way: markers appear on the empty (cleared) plots, tap one to plant there.
/// Bug pills: markers appear on the plots that are not treated yet, tap one to treat it.
/// Automation devices: markers appear between the two plots of a farm cell.
/// Seeds can also be put into a full-automation device (it plants them by itself).
/// </summary>
public class TrapSpots : MonoBehaviour
{
    public static TrapSpots Instance { get; private set; }

    public Vector2[] spots;
    public Sprite markerSprite, trap1Sprite, trap2Sprite, mineSprite, dollSprite;
    public Sprite[] turretBases, turretWeapons;   // wood, crossbow, machine gun
    public Sprite[] devicePictures;               // seeding, watering, all in one

    public bool Active { get { return active; } }
    public ItemType Pending { get { return pending; } }

    bool active;
    ItemType pending;
    SpriteRenderer[] markers;
    bool[] occupied;
    float pulse;
    readonly List<SpriteRenderer> plotMarkers = new List<SpriteRenderer>();
    readonly List<Plot> freePlots = new List<Plot>();

    void Awake() { Instance = this; }

    void Start()
    {
        markers = new SpriteRenderer[spots.Length];
        occupied = new bool[spots.Length];
        for (int i = 0; i < spots.Length; i++)
        {
            var go = new GameObject("Marker" + i);
            go.transform.SetParent(transform, false);
            go.transform.position = spots[i];
            go.transform.localScale = Vector3.one;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = markerSprite;
            sr.sortingOrder = 2000;
            go.SetActive(false);
            markers[i] = sr;
        }
    }

    public static void Free(int index)
    {
        if (Instance == null || index < 0 || index >= Instance.occupied.Length) return;
        Instance.occupied[index] = false;
    }

    /// <summary>True when at least one cleared plot is empty (a seed can be planted).</summary>
    public static bool HasFreePlot()
    {
        foreach (var p in Plot.Active) if (p.State == PlotState.Empty) return true;
        return false;
    }

    /// <summary>True when at least one cleared plot is not treated with pills yet.</summary>
    public static bool HasUntreatedPlot()
    {
        foreach (var p in Plot.Active) if (!p.Treated) return true;
        return false;
    }

    bool IsTarget(Plot p)
    {
        return pending == ItemType.Pills ? !p.Treated : p.State == PlotState.Empty;
    }

    public void Begin(ItemType item)
    {
        active = true;
        pending = item;
        Toast.Show(Inventory.IsTurret(item) ? "Tap a place in a middle cell" :
                   Inventory.IsDevice(item) ? "Tap a place between two plots" :
                   item == ItemType.Pills ? "Tap a plot to treat it" :
                   Inventory.IsSeed(item) ? "Tap a plot to plant" : "Tap a marker to place");
    }

    public void Cancel() { active = false; }

    // ---------- target mode: seeds / pills on plots, automation devices between the plots ----------
    struct Target { public Vector2 pos; public Plot plot; public AutoDevice device; public int spot; }
    readonly List<Target> targets = new List<Target>();

    /// <summary>Free places between two plots for automation devices (set by the scene builder).</summary>
    public Vector2[] deviceSpots;
    public Plot[] devicePlotsA, devicePlotsB;
    bool[] deviceUsed;

    /// <summary>Turret places: 2 in each middle grass cell (set by the scene builder).</summary>
    public Vector2[] turretSpots;
    bool[] turretUsed;

    bool TurretUsed(int i)
    {
        if (turretUsed == null || turretUsed.Length != turretSpots.Length) turretUsed = new bool[turretSpots.Length];
        return turretUsed[i];
    }

    public static bool HasFreeTurretSpot()
    {
        var t = Instance;
        if (t == null || t.turretSpots == null) return false;
        for (int i = 0; i < t.turretSpots.Length; i++) if (!t.TurretUsed(i)) return true;
        return false;
    }

    public static void FreeTurret(int i)
    {
        if (Instance != null && Instance.turretUsed != null && i >= 0 && i < Instance.turretUsed.Length) Instance.turretUsed[i] = false;
    }

    public static bool HasFreeDeviceSpot()
    {
        var t = Instance;
        if (t == null || t.deviceSpots == null) return false;
        for (int i = 0; i < t.deviceSpots.Length; i++) if (!t.DeviceUsed(i)) return true;
        return false;
    }

    bool DeviceUsed(int i)
    {
        if (deviceUsed == null || deviceUsed.Length != deviceSpots.Length) deviceUsed = new bool[deviceSpots.Length];
        return deviceUsed[i];
    }

    public static void FreeDevice(int i)
    {
        if (Instance != null && Instance.deviceUsed != null && i >= 0 && i < Instance.deviceUsed.Length) Instance.deviceUsed[i] = false;
    }

    /// <summary>Somewhere to put a seed: an empty plot or a full-automation device with room for seeds.</summary>
    public static bool HasSeedTarget()
    {
        if (HasFreePlot()) return true;
        foreach (var d in AutoDevice.All) if (d.AcceptsSeeds) return true;
        return false;
    }

    void CollectTargets()
    {
        targets.Clear();
        if (Inventory.IsTurret(pending))
        {
            for (int i = 0; i < turretSpots.Length; i++)
                if (!TurretUsed(i)) targets.Add(new Target { pos = turretSpots[i], spot = i });
            return;
        }
        if (Inventory.IsDevice(pending))
        {
            for (int i = 0; i < deviceSpots.Length; i++)
                if (!DeviceUsed(i)) targets.Add(new Target { pos = deviceSpots[i], spot = i });
            return;
        }
        foreach (var p in Plot.Active)
            if (IsTarget(p)) targets.Add(new Target { pos = p.transform.position, plot = p, spot = -1 });
        if (Inventory.IsSeed(pending))
            foreach (var d in AutoDevice.All)
                if (d.AcceptsSeeds) targets.Add(new Target { pos = d.transform.position, device = d, spot = -1 });
    }

    void UpdateTargetMode()
    {
        bool show = GameManager.Instance.IsPlaying;
        pulse += Time.deltaTime * 6f;
        float a = 0.65f + 0.35f * Mathf.Sin(pulse);   // markers pulse by transparency (no scaling: pixels stay square)

        for (int i = 0; i < markers.Length; i++)
            if (markers[i].gameObject.activeSelf) markers[i].gameObject.SetActive(false);

        CollectTargets();
        while (plotMarkers.Count < targets.Count)
        {
            var go = new GameObject("PlotMarker" + plotMarkers.Count);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = markerSprite;
            sr.sortingOrder = 2000;
            plotMarkers.Add(sr);
        }
        for (int i = 0; i < plotMarkers.Count; i++)
        {
            bool vis = show && i < targets.Count;
            if (plotMarkers[i].gameObject.activeSelf != vis) plotMarkers[i].gameObject.SetActive(vis);
            if (!vis) continue;
            plotMarkers[i].transform.position = targets[i].pos;
            plotMarkers[i].color = new Color(1f, 1f, 1f, a);
        }
        if (targets.Count == 0) { active = false; return; }
        if (!show) return;

        Vector2 sp;
        if (!PointerInput.TryTap(out sp)) return;
        Vector3 w = PointerInput.ToWorld(sp);
        int best = -1;
        float bestD = 0.9f;
        for (int i = 0; i < targets.Count; i++)
        {
            float d = Vector2.Distance(w, targets[i].pos);
            if (d < bestD) { bestD = d; best = i; }
        }
        if (best < 0) return;

        PointerInput.Consume();
        var t = targets[best];
        if (Inventory.Instance.TryRemove(pending, 1))
        {
            Sfx.Play("trap_set");
            if (Inventory.IsTurret(pending))
            {
                TurretUsed(t.spot);
                turretUsed[t.spot] = true;
                int ti = pending == ItemType.TurretWood ? 0 : (pending == ItemType.TurretBow ? 1 : 2);
                Turret.Create(pending, turretBases[ti], turretWeapons[ti], turretSpots[t.spot], t.spot);
            }
            else if (Inventory.IsDevice(pending))
            {
                DeviceUsed(t.spot);
                deviceUsed[t.spot] = true;
                int di = pending == ItemType.AutoSeed ? 0 : (pending == ItemType.AutoWater ? 1 : 2);
                AutoDevice.Create(pending, devicePictures[di], deviceSpots[t.spot], devicePlotsA[t.spot], devicePlotsB[t.spot], t.spot);
            }
            else if (t.device != null) t.device.AddSeed(pending);
            else if (pending == ItemType.Pills) t.plot.Treat(Random.value < 0.5f ? 4 : 5);
            else t.plot.Plant(pending);
        }
        active = false;
        HidePlotMarkers();
    }

    void HidePlotMarkers()
    {
        foreach (var m in plotMarkers) m.gameObject.SetActive(false);
    }

    void Update()
    {
        if (active && (Inventory.TargetsPlot(pending) || Inventory.IsDevice(pending) || Inventory.IsTurret(pending))) { UpdateTargetMode(); return; }
        if (plotMarkers.Count > 0 && plotMarkers[0].gameObject.activeSelf) HidePlotMarkers();

        bool show = active && GameManager.Instance.IsPlaying;
        pulse += Time.deltaTime * 6f;
        float a = 0.65f + 0.35f * Mathf.Sin(pulse);   // markers pulse by transparency (no scaling: pixels stay square)
        for (int i = 0; i < markers.Length; i++)
        {
            bool vis = show && !occupied[i];
            if (markers[i].gameObject.activeSelf != vis) markers[i].gameObject.SetActive(vis);
            if (vis) markers[i].color = new Color(1f, 1f, 1f, a);
        }
        if (!show) return;

        Vector2 sp;
        if (!PointerInput.TryTap(out sp)) return;
        Vector3 w = PointerInput.ToWorld(sp);

        int best = -1;
        float bestD = 1.6f;
        for (int i = 0; i < spots.Length; i++)
        {
            if (occupied[i]) continue;
            float d = Vector2.Distance(w, spots[i]);
            if (d < bestD) { bestD = d; best = i; }
        }
        if (best < 0) return;

        PointerInput.Consume();
        if (!Inventory.Instance.TryRemove(pending, 1)) { active = false; return; }
        Sfx.Play(pending == ItemType.Doll ? "doll_pop" : "trap_set");
        Place(best, pending);
        occupied[best] = true;
        active = false;
    }

    void Place(int index, ItemType item)
    {
        Vector2 pos = spots[index];
        var go = new GameObject(item.ToString());
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();

        switch (item)
        {
            case ItemType.Trap1:
            case ItemType.Trap2:
            case ItemType.Mine:
                sr.sprite = item == ItemType.Trap1 ? trap1Sprite : (item == ItemType.Trap2 ? trap2Sprite : mineSprite);
                go.transform.localScale = Vector3.one;
                sr.sortingOrder = SpriteUtil.OrderFromY(pos.y - 0.3f);
                var t = go.AddComponent<Trap>();
                t.Setup(item, index);
                break;

            case ItemType.Doll:
                sr.sprite = dollSprite;
                go.transform.localScale = Vector3.one;
                sr.sortingOrder = SpriteUtil.OrderFromY(pos.y);
                var d = go.AddComponent<Doll>();
                d.spotIndex = index;
                break;
        }
    }
}
