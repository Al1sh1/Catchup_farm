using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Automation device. It stands between the two plots of a farm cell (picture 16 x 32, standing on the plots' row)
/// and works on those two plots, then breaks and disappears:
///   1 Seeding auto  (3 min): plants the seeds put into it on the empty plots
///   2 Watering auto (3 min): waters planted seeds for free
///   3 All in one    (5 min): plants, waters and harvests (ripe crops fly to the player into the inventory)
/// Seeds go into a device that plants (1 or 3): buy a seed in the shop and tap the device instead of a plot.
/// It holds up to 10 seeds; their number is shown next to it.
/// </summary>
public class AutoDevice : MonoBehaviour
{
    public static readonly List<AutoDevice> All = new List<AutoDevice>();
    public const int MaxSeeds = 10;

    public ItemType kind;
    public Plot[] plots;
    public int spot;
    public float life;

    float left, tick;
    readonly Queue<ItemType> seeds = new Queue<ItemType>();
    Transform barRoot, barFill, seedRoot;
    int shownSeeds = -1;
    int order;

    bool Plants { get { return kind == ItemType.AutoSeed || kind == ItemType.AutoFarm; } }
    bool Waters { get { return kind == ItemType.AutoWater || kind == ItemType.AutoFarm; } }
    bool Harvests { get { return kind == ItemType.AutoFarm; } }

    public bool AcceptsSeeds { get { return Plants && seeds.Count < MaxSeeds; } }

    public static float LifeOf(ItemType k) { return k == ItemType.AutoFarm ? 300f : 180f; }

    public static AutoDevice Create(ItemType kind, Sprite look, Vector2 pos, Plot a, Plot b, int spot)
    {
        var go = new GameObject("Auto_" + kind);
        go.transform.position = pos;
        var d = go.AddComponent<AutoDevice>();
        d.kind = kind;
        d.plots = new[] { a, b };
        d.spot = spot;
        d.life = LifeOf(kind);
        d.left = d.life;
        d.Build(look);
        return d;
    }

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    // the picture stands on the bottom of the plots' tile (8 px below the spot); bar and seed count in whole pixels
    void Build(Sprite look)
    {
        float feetY = transform.position.y - 0.5f;
        order = SpriteUtil.OrderFromY(feetY);
        var pic = new GameObject("Picture");
        pic.transform.SetParent(transform, false);
        pic.transform.position = new Vector3(transform.position.x, feetY, 0f);
        var sr = pic.AddComponent<SpriteRenderer>();
        sr.sprite = look;
        sr.sortingOrder = order;

        barRoot = new GameObject("Life").transform;
        barRoot.SetParent(transform, false);
        barRoot.localPosition = Vector3.zero;
        Rect("BarBack", -6, -10, 12, 1, new Color(0f, 0f, 0f, 0.7f), order + 1);
        barFill = Rect("BarFill", -6, -10, 12, 1, new Color(0.4f, 1f, 0.4f), order + 2).transform;
        seedRoot = new GameObject("Seeds").transform;
        seedRoot.SetParent(transform, false);
    }

    SpriteRenderer Rect(string name, int x, int top, int w, int h, Color c, int ord)
    {
        var go = new GameObject(name);
        go.transform.SetParent(barRoot, false);
        go.transform.localPosition = new Vector3(x / 16f, (top - h * 0.5f) / 16f, 0f);
        go.transform.localScale = new Vector3(w / 16f, h / 16f, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = SpriteUtil.White();
        sr.color = c;
        sr.sortingOrder = ord;
        return sr;
    }

    public void AddSeed(ItemType seed)
    {
        if (!AcceptsSeeds) return;
        seeds.Enqueue(seed);
    }

    void Update()
    {
        if (!GameManager.Instance.IsPlaying) return;

        left -= Time.deltaTime;
        float f = Mathf.Clamp01(left / life);
        barFill.localScale = new Vector3(Mathf.Round(12f * f) / 16f, 1f / 16f, 1f);   // shrinks pixel by pixel
        if (left <= 0f)
        {
            TrapSpots.FreeDevice(spot);
            Effects.Dust(transform.position);
            Toast.Show("Auto device broke");
            Destroy(gameObject);
            return;
        }

        if (Plants && seeds.Count != shownSeeds)
        {
            shownSeeds = seeds.Count;
            PixelDigits.Draw(seedRoot, shownSeeds > 0 ? shownSeeds.ToString() : "", 9, 16, new Color(1f, 0.95f, 0.5f), order + 3);
        }

        tick -= Time.deltaTime;
        if (tick > 0f) return;
        tick = 0.5f;
        foreach (var p in plots)
        {
            if (p == null || !p.isActiveAndEnabled) continue;     // junk not cleared yet
            if (Plants && p.State == PlotState.Empty && seeds.Count > 0) p.Plant(seeds.Dequeue());
            if (Waters) p.Water();
            if (Harvests) p.TryHarvest();
        }
    }
}
