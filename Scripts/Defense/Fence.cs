using UnityEngine;

/// <summary>
/// The pen fence: 5 tiers (wood, stone, copper, iron, gold) + distance helper for enemies.
/// The fence picture is drawn as TWO layers made from the same sprite (no scaling, same pixels):
///   back  = the upper rail (chickens inside and things below it are drawn in front of it),
///   front = the lower rail (chickens inside are drawn behind it, the player below the pen in front of it).
/// So a chicken can never look like it stands on top of the front rail, and the player behind the pen is hidden
/// behind the back rail.
///
/// Strength: the fence has HP (more on every tier). Animals bite the fence first; only a broken fence (HP 0) lets
/// them hurt the chickens. Repair: stand near the fence and tap the hammer (1 coin per 2 HP), half of it comes back
/// for free when a wave retreats, and buying the next tier repairs it fully.
/// </summary>
public class Fence : MonoBehaviour
{
    public static Fence Instance { get; private set; }

    public Sprite[] tiers;   // wood, stone, copper, iron, gold
    /// <summary>Row (from the top of the picture) where the picture is cut into back / front. It lies in the empty
    /// gap between the two rails of every tier.</summary>
    public int splitRow = 33;
    /// <summary>Last row (from the top) of the back rail of each tier: things whose feet are above it are behind.</summary>
    public int[] backBaseRow = { 22, 17, 17, 17, 17 };
    /// <summary>Collision lines of the pen (set by the scene builder); used for the reach distance of enemies.</summary>
    public Collider2D[] reach;

    public int Tier { get; private set; }

    [Header("Strength")]
    public int[] maxHpByTier = { 12, 25, 40, 60, 90 };
    public int hpPerCoin = 2;
    public float repairRange = 2.6f;
    public Sprite repairIcon;

    public int Hp { get; private set; }
    public int MaxHp { get { return maxHpByTier[Mathf.Min(Tier, maxHpByTier.Length - 1)]; } }
    public bool Broken { get { return Hp <= 0; } }

    float shake, iconShow, iconShake;
    float topY;
    Transform barRoot, barFill;
    SpriteRenderer barFillSr, iconSr;
    Transform costRoot;
    int shownCost = -1;

    SpriteRenderer sr, backSr, frontSr;
    Sprite[] backParts, frontParts;
    float bottomY;

    void Awake()
    {
        Instance = this;
        sr = GetComponent<SpriteRenderer>();
        if (reach == null || reach.Length == 0) reach = GetComponents<Collider2D>();
        bottomY = transform.position.y - sr.sprite.bounds.size.y * 0.5f;
        sr.enabled = false;     // the two layers below draw the fence

        // cut every tier into two sprites (runtime sprites: same texture, same pixels, never saved in the scene)
        backParts = new Sprite[tiers.Length];
        frontParts = new Sprite[tiers.Length];
        for (int i = 0; i < tiers.Length; i++)
        {
            Sprite s = tiers[i];
            Rect r = s.rect;
            float ppu = s.pixelsPerUnit;
            int frontH = Mathf.Clamp((int)r.height - splitRow, 1, (int)r.height - 1);
            frontParts[i] = Sprite.Create(s.texture, new Rect(r.x, r.y, r.width, frontH), new Vector2(0.5f, 0f), ppu);
            backParts[i] = Sprite.Create(s.texture, new Rect(r.x, r.y + frontH, r.width, r.height - frontH), new Vector2(0.5f, 0f), ppu);
        }
        backSr = MakeLayer("FenceBack");
        frontSr = MakeLayer("FenceFront");
        topY = bottomY + sr.sprite.bounds.size.y;
        BuildBar();
        SetTier(0);
    }

    // HP bar (32 x 2 px) and the repair hammer above the fence, all in whole art pixels
    void BuildBar()
    {
        barRoot = new GameObject("FenceHp").transform;
        barRoot.SetParent(transform, false);
        barRoot.position = new Vector3(transform.position.x, Mathf.Round((topY + 0.25f) * 16f) / 16f, 0f);
        Part("Back", -17, 1, 34, 4, new Color(0f, 0f, 0f, 0.75f), 2600);
        barFillSr = Part("Fill", -16, 0, 32, 2, Color.green, 2601);
        barFill = barFillSr.transform;

        var ic = new GameObject("RepairIcon");
        ic.transform.SetParent(transform, false);
        iconSr = ic.AddComponent<SpriteRenderer>();
        iconSr.sprite = repairIcon;
        iconSr.sortingOrder = 2602;
        ic.transform.position = barRoot.position + new Vector3(-0.25f, 0.75f, 0f);
        costRoot = new GameObject("Cost").transform;
        costRoot.SetParent(ic.transform, false);
        ic.transform.localScale = Vector3.zero;
    }

    SpriteRenderer Part(string n, int x, int top, int w, int h, Color c, int order)
    {
        var go = new GameObject(n);
        go.transform.SetParent(barRoot, false);
        go.transform.localPosition = new Vector3(x / 16f, (top - h * 0.5f) / 16f, 0f);
        go.transform.localScale = new Vector3(w / 16f, h / 16f, 1f);
        var r = go.AddComponent<SpriteRenderer>();
        r.sprite = SpriteUtil.White();
        r.color = c;
        r.sortingOrder = order;
        return r;
    }

    /// <summary>An animal bites the fence.</summary>
    public void TakeHit(int dmg)
    {
        if (Broken) return;
        Hp = Mathf.Max(0, Hp - dmg);
        shake = 1f;
        if (Broken) Sfx.Play("fence_break");
        else Sfx.Play("fence_hit", 0.7f, 0.12f, 0f, 0.12f);
        Effects.Dust(new Vector3(transform.position.x + Random.Range(-1.5f, 1.5f), topY - 0.6f, 0f));
        if (Broken) Toast.Show("The fence is broken!");
    }

    public void Repair(int hp)
    {
        if (hp <= 0) return;
        bool wasBroken = Broken;
        Hp = Mathf.Min(MaxHp, Hp + hp);
        if (wasBroken && !Broken) Toast.Show("Fence repaired");
    }

    /// <summary>Gives back a part of the missing HP (after a wave).</summary>
    public void RepairFraction(float f)
    {
        Repair(Mathf.CeilToInt((MaxHp - Hp) * f));
    }

    int RepairCost { get { return Mathf.CeilToInt((MaxHp - Hp) / (float)hpPerCoin); } }

    void Update()
    {
        var gm = GameManager.Instance;
        bool playing = gm != null && gm.IsPlaying;

        // shake on a hit (whole pixels), darker when weak, grey when broken
        shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime * 4f);
        float dx = Mathf.Round(Mathf.Sin(Time.time * 60f) * 1.5f * shake) / 16f;
        float x = transform.position.x + dx;
        frontSr.transform.position = new Vector3(x, frontSr.transform.position.y, 0f);
        backSr.transform.position = new Vector3(x, backSr.transform.position.y, 0f);
        float f = MaxHp > 0 ? (float)Hp / MaxHp : 0f;
        Color tint = Broken ? new Color(0.45f, 0.42f, 0.42f) : (f < 0.5f ? new Color(0.8f, 0.75f, 0.72f) : Color.white);
        frontSr.color = tint;
        backSr.color = tint;

        // HP bar: only when damaged
        bool damaged = Hp < MaxHp;
        if (barRoot.gameObject.activeSelf != damaged) barRoot.gameObject.SetActive(damaged);
        barFill.localScale = new Vector3(Mathf.Round(32f * f) / 16f, 2f / 16f, 1f);
        barFillSr.color = Color.Lerp(new Color(1f, 0.25f, 0.2f), new Color(0.3f, 0.9f, 0.3f), f);

        // repair hammer: when the player is near and the fence is damaged
        var player = PlayerController.Instance;
        bool near = playing && damaged && player != null && DistanceTo(player.transform.position) <= repairRange;
        iconShow = Mathf.MoveTowards(iconShow, near ? 1f : 0f, Time.deltaTime * 6f);
        iconShake = Mathf.MoveTowards(iconShake, 0f, Time.deltaTime * 4f);
        iconSr.transform.localScale = Vector3.one * (1f - Mathf.Pow(1f - iconShow, 3f));
        iconSr.transform.position = barRoot.position + new Vector3(-0.25f + Mathf.Round(Mathf.Sin(Time.time * 50f) * 2f * iconShake) / 16f, 0.75f, 0f);
        int cost = RepairCost;
        if (cost != shownCost)
        {
            shownCost = cost;
            int w = repairIcon != null ? Mathf.CeilToInt(repairIcon.rect.width * 0.5f) : 4;
            PixelDigits.Draw(costRoot, cost.ToString(), w + 1, 2, new Color(1f, 0.85f, 0.3f), 2603);
        }
        if (!near || iconShow < 0.6f) return;

        Vector2 sp;
        if (!PointerInput.TryTap(out sp)) return;
        Vector3 wp = PointerInput.ToWorld(sp);
        Bounds b = iconSr.bounds;
        b.Expand(new Vector3(1.4f, 0.8f, 10f));      // the number right of the hammer counts too
        b.center += new Vector3(0.3f, 0f, 0f);
        if (!b.Contains(new Vector3(wp.x, wp.y, b.center.z))) return;
        PointerInput.Consume();

        var inv = Inventory.Instance;
        int pay = Mathf.Min(cost, inv.Get(ItemType.Coin));     // not enough coins: repair as much as they pay for
        if (pay <= 0) { iconShake = 1f; Toast.Show("Need coins to repair"); return; }
        inv.TryRemove(ItemType.Coin, pay);
        Effects.CoinsSpent(pay);
        Repair(pay * hpPerCoin);
        shake = 0.4f;
    }

    SpriteRenderer MakeLayer(string n)
    {
        var go = new GameObject(n);
        go.transform.SetParent(transform, false);
        return go.AddComponent<SpriteRenderer>();
    }

    public void SetTier(int i)
    {
        Tier = Mathf.Clamp(i, 0, tiers.Length - 1);
        sr.sprite = tiers[Tier];
        float ppu = tiers[Tier].pixelsPerUnit;
        float h = tiers[Tier].rect.height;
        float frontH = frontParts[Tier].rect.height;
        float x = transform.position.x;

        // every tier stands on the same bottom line (pixel exact, no scaling)
        frontSr.sprite = frontParts[Tier];
        frontSr.transform.position = new Vector3(x, bottomY, 0f);
        backSr.sprite = backParts[Tier];
        backSr.transform.position = new Vector3(x, bottomY + frontH / ppu, 0f);

        Hp = MaxHp;   // a new tier is a new, whole fence
        int baseRow = Tier < backBaseRow.Length ? backBaseRow[Tier] : backBaseRow[backBaseRow.Length - 1];
        float backBaseY = bottomY + (h - baseRow - 1) / ppu;
        backSr.sortingOrder = SpriteUtil.OrderFromY(backBaseY);
        frontSr.sortingOrder = SpriteUtil.OrderFromY(bottomY);
    }

    Bounds Outer()
    {
        Bounds b = reach[0].bounds;
        for (int i = 1; i < reach.Length; i++) b.Encapsulate(reach[i].bounds);
        return b;
    }

    /// <summary>
    /// Where an animal should stand to bite the pen: the point 'margin' outside the fence's outer box that is
    /// closest to the animal. It never walks into the fence (no more pushing into a post and getting stuck).
    /// </summary>
    public Vector2 ApproachPoint(Vector2 from, float margin)
    {
        Bounds b = Outer();
        b.Expand(new Vector3(margin * 2f, margin * 2f, 0f));
        float x = Mathf.Clamp(from.x, b.min.x, b.max.x), y = Mathf.Clamp(from.y, b.min.y, b.max.y);
        if (x > b.min.x && x < b.max.x && y > b.min.y && y < b.max.y)
        {
            // inside the box: go to the nearest side
            float dl = x - b.min.x, dr = b.max.x - x, db = y - b.min.y, dt = b.max.y - y;
            float m = Mathf.Min(Mathf.Min(dl, dr), Mathf.Min(db, dt));
            if (m == dl) x = b.min.x; else if (m == dr) x = b.max.x; else if (m == db) y = b.min.y; else y = b.max.y;
        }
        return new Vector2(x, y);
    }

    /// <summary>Distance from a point to the outer edge of the fence (0 if inside).</summary>
    public float DistanceTo(Vector2 p)
    {
        Bounds b = Outer();
        float dx = Mathf.Max(b.min.x - p.x, 0f, p.x - b.max.x);
        float dy = Mathf.Max(b.min.y - p.y, 0f, p.y - b.max.y);
        return Mathf.Sqrt(dx * dx + dy * dy);
    }
}
