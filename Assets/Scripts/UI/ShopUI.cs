using System;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class ShopSlot
{
    public string id;
    public float x;
    public RectTransform rect;
    public Image bg;
    public Image icon;
    public Image priceIcon;
    public Text priceText;
    public Text countText;      // small "x N" (owned) in the corner
    public Text maxText;        // big "MAX" instead of the icon when an upgrade is maxed
    public Text label;          // placeholder slots: a number instead of an icon

    [NonSerialized] public bool open;
    [NonSerialized] public float pulse, flash;
    [NonSerialized] public Color baseColor;
}

[Serializable]
public class ShopPage
{
    public RectTransform root;
    public ShopSlot[] slots;
}

/// <summary>
/// Shop at the bottom of the screen. Hidden below the screen; near the shop the slots slide up
/// (exponential ease-out) and slide down when the player leaves.
/// Page 1: seeds (coins; after buying you choose the plot). Page 2: upgrades. Page 3: traps, mine, doll.
/// Swipe left/right (mouse drag or finger) to change page, tap a slot to buy.
/// </summary>
public class ShopUI : MonoBehaviour
{
    public static ShopUI Instance { get; private set; }

    public ShopPage[] pages;
    public RectTransform dots;
    public Image[] dotImages;
    public Sprite dotOn, dotOff;

    public Sprite eggIcon, coinIcon;
    public Sprite[] weaponIcons;   // weapon1..7
    public Sprite[] fenceIcons;    // wood, stone, copper, iron (with arrow), gold fence (max)

    public Vector2 shopPoint;
    public float openRange = 3.6f;
    public float closeRange = 4.4f;
    public float easeRate = 9f;
    public float stagger = 0.07f;
    // canvas units = art pixels (288 x 512 design); the bottom panel of the map is 96 units tall
    public float shownY = 62f;
    public float hiddenY = -70f;
    public float dotsShownY = 104f;
    public float dotsHiddenY = -20f;
    public float panelTopUnits = 124f;   // presses below this line belong to the shop
    public int iconScale = 2;            // whole-number scale for icons that change at runtime

    public int pillsPrice = 5;
    public int turretWoodPrice = 25, turretBowPrice = 55, turretGunPrice = 120;   // turrets
    public int autoSeedPrice = 25, autoWaterPrice = 30, autoFarmPrice = 100;   // automation: 1 seeding, 2 watering, 3 all in one
    public int wheatSeedCost = 2, tomatoSeedCost = 4, cornSeedCost = 6;   // coins
    public int trap1Price = 4, trap2Price = 10, minePrice = 15, dollPrice = 8; // coins

    public float swipeStartPixels = 20f;
    public float swipeFraction = 0.12f;

    static readonly string[] FenceNames = { "Wood", "Stone", "Copper", "Iron", "Gold" };

    bool open, dotsOpen;
    float changeTime;
    float pageFloat;
    int pageTarget;
    bool pressActive, swiping;
    Vector2 pressStart, lastPos;
    int pageAtPress;
    int lastCoins = -1, lastEggs = -1, lastChickens = -1, lastItems = -1;

    /// <summary>True while the shop wants the bottom panel (the order panel stays closed then).</summary>
    public bool WantsOpen { get { return open; } }

    Canvas canvas;

    void Awake() { Instance = this; canvas = GetComponent<Canvas>(); }

    void Start()
    {
        foreach (var page in pages)
            foreach (var s in page.slots)
            {
                s.baseColor = s.bg.color;
                s.rect.anchoredPosition = new Vector2(s.x, hiddenY - LiftWithMap.Offset);
            }
        dots.anchoredPosition = new Vector2(dots.anchoredPosition.x, dotsHiddenY - LiftWithMap.Offset);
        RefreshAll();
        UpdateDots();
    }

    void Update()
    {
        float dt = Time.deltaTime;
        var player = PlayerController.Instance;

        if (player != null && GameManager.Instance.IsPlaying)
        {
            float d = Vector2.Distance(player.transform.position, shopPoint);
            bool near = d < (open ? closeRange : openRange);
            if (near && OrderUI.Instance != null && OrderUI.Instance.WantsOpen) near = false;
            if (near != open) { open = near; changeTime = Time.time; }
        }
        else if (open && GameManager.Instance.IsGameOver)
        {
            open = false;
            changeTime = Time.time;
        }

        HandleInput(player, dt);

        float canvasW = ((RectTransform)transform).rect.width;
        float k = 1f - Mathf.Exp(-easeRate * Mathf.Min(dt, 0.05f)); // exponential: fast start, slow end

        for (int p = 0; p < pages.Length; p++)
        {
            pages[p].root.anchoredPosition = new Vector2((p - pageFloat) * canvasW, 0f);

            for (int i = 0; i < pages[p].slots.Length; i++)
            {
                var s = pages[p].slots[i];
                if (s.open != open && Time.time - changeTime >= i * stagger) s.open = open;

                float ty = s.open ? shownY : hiddenY - LiftWithMap.Offset;
                Vector2 pos = s.rect.anchoredPosition;
                pos.y = Mathf.Lerp(pos.y, ty, k);
                if (Mathf.Abs(pos.y - ty) < 0.5f) pos.y = ty;
                s.rect.anchoredPosition = pos;

                s.pulse = Mathf.MoveTowards(s.pulse, 0f, dt / 0.35f);   // linear: ButtonFx plays the press over 0.35 s
                s.flash *= Mathf.Exp(-6f * dt);
                s.rect.localScale = Vector3.one * ButtonFx.Scale(s.pulse);
                s.bg.color = Color.Lerp(s.baseColor, new Color(1f, 0.4f, 0.4f, 1f), s.flash);
            }
        }

        if (dotsOpen != open && Time.time - changeTime >= 3 * stagger) dotsOpen = open;
        float dty = dotsOpen ? dotsShownY : dotsHiddenY - LiftWithMap.Offset;
        Vector2 dp = dots.anchoredPosition;
        dp.y = Mathf.Lerp(dp.y, dty, k);
        if (Mathf.Abs(dp.y - dty) < 0.5f) dp.y = dty;
        dots.anchoredPosition = dp;

        // keep prices / affordability / owned counts up to date
        var inv = Inventory.Instance;
        int items = inv.Get(ItemType.Trap1) * 1 + inv.Get(ItemType.Trap2) * 7 + inv.Get(ItemType.Mine) * 31 +
                    inv.Get(ItemType.Doll) * 127 + inv.Get(ItemType.WheatSeed) + inv.Get(ItemType.TomatoSeed) * 3 + inv.Get(ItemType.CornSeed) * 5 + inv.Get(ItemType.Pills) * 211 + inv.Get(ItemType.AutoWater) * 401 + inv.Get(ItemType.AutoSeed) * 809 + inv.Get(ItemType.AutoFarm) * 1601 + inv.Get(ItemType.TurretWood) * 3203 + inv.Get(ItemType.TurretBow) * 6421 + inv.Get(ItemType.TurretGun) * 12853;
        if (inv.Get(ItemType.Coin) != lastCoins || inv.Get(ItemType.Egg) != lastEggs ||
            Chicken.All.Count != lastChickens || items != lastItems)
            RefreshAll();
    }

    // ---------- swipe + tap ----------
    void HandleInput(PlayerController player, float dt)
    {
        Vector2 pos;
        bool down = PointerInput.TryGetPosition(out pos);
        Vector2 pp;
        bool pressed = PointerInput.TryTap(out pp);

        if (pressed && open && GameManager.Instance.IsPlaying && pp.y < panelTopUnits)
        {
            pressActive = true;
            swiping = false;
            pressStart = lastPos = pp;
            pageAtPress = pageTarget;
        }

        if (!pressActive)
        {
            pageFloat = Mathf.Lerp(pageFloat, pageTarget, 1f - Mathf.Exp(-10f * Mathf.Min(dt, 0.05f)));
            return;
        }

        PointerInput.Consume(); // this press belongs to the shop, not to the player

        if (down)
        {
            lastPos = pos;
            float dx = pos.x - pressStart.x;
            if (!swiping && Mathf.Abs(dx) > swipeStartPixels) swiping = true;
            if (swiping)
                pageFloat = Mathf.Clamp(pageAtPress - dx / PixelFit.VirtualWidth, -0.3f, pages.Length - 1 + 0.3f);
        }
        else
        {
            pressActive = false;
            if (swiping)
            {
                swiping = false;
                float f = (lastPos.x - pressStart.x) / PixelFit.VirtualWidth;
                int t = pageAtPress;
                if (f < -swipeFraction) t++;
                else if (f > swipeFraction) t--;
                int newPage = Mathf.Clamp(t, 0, pages.Length - 1);
                if (newPage != pageTarget) Sfx.Play("ui_swipe");
                pageTarget = newPage;
                UpdateDots();
            }
            else
            {
                TapAt(lastPos);
            }
        }
    }

    void TapAt(Vector2 screenPos)
    {
        var slots = pages[pageTarget].slots;
        for (int i = 0; i < slots.Length; i++)
        {
            var s = slots[i];
            if (!s.open || s.rect.anchoredPosition.y < shownY - 40f) continue;
            if (PixelFit.Hit(s.rect, screenPos))
            {
                Click(s);
                RefreshAll();
                return;
            }
        }
    }

    void UpdateDots()
    {
        for (int i = 0; i < dotImages.Length; i++)
        {
            bool on = i == pageTarget;
            dotImages[i].sprite = on ? dotOn : dotOff;
            dotImages[i].rectTransform.sizeDelta = on ? new Vector2(12f, 12f) : new Vector2(8f, 8f);
        }
    }

    // ---------- buying ----------
    bool PayCoins(int price, ShopSlot s)
    {
        if (!Inventory.Instance.TryRemove(ItemType.Coin, price))
        {
            s.flash = 1f;
            Sfx.Play("ui_error");
            Toast.Show("Need " + price + " coins");
            return false;
        }
        s.pulse = 1f;
        Sfx.Play("ui_buy");
        Sfx.Block("ui_spend");
        Effects.CoinsSpent(price);
        return true;
    }

    // eggs are the second currency (new chicken, health upgrade)
    bool PayEggs(int price, ShopSlot s)
    {
        if (!Inventory.Instance.TryRemove(ItemType.Egg, price))
        {
            s.flash = 1f;
            Sfx.Play("ui_error");
            Toast.Show("Need " + price + " eggs");
            return false;
        }
        s.pulse = 1f;
        Sfx.Play("ui_buy");
        Effects.EggsSpent(price);
        return true;
    }

    // icon that changes at runtime: always an exact whole-number multiple of its art
    void SetIcon(ShopSlot s, Sprite sp)
    {
        if (s.icon.sprite == sp) return;
        s.icon.sprite = sp;
        s.icon.rectTransform.sizeDelta = sp.rect.size * iconScale;
    }

    // seed: costs coins, then choose the plot where to plant it (markers on the empty plots)
    void BuySeed(ShopSlot s, ItemType seed, int price)
    {
        var inv = Inventory.Instance;
        var spots = TrapSpots.Instance;

        if (spots.Active)
        {
            spots.Cancel();
            Sfx.Play("ui_back");
            Toast.Show("Cancelled");
            return;
        }
        if (!TrapSpots.HasSeedTarget())
        {
            s.flash = 1f;
            Sfx.Play("ui_error");
            Toast.Show("Clear a plot first");
            return;
        }
        if (inv.Get(seed) > 0)          // already bought: just choose the plot
        {
            s.pulse = 0.5f;
            spots.Begin(seed);
            return;
        }
        if (!PayCoins(price, s)) return;
        inv.Add(seed, 1);
        spots.Begin(seed);
    }

    // pills from bugs: buy, then choose the plot to treat (markers on the plots that are not treated yet)
    void BuyPills(ShopSlot s)
    {
        var inv = Inventory.Instance;
        var spots = TrapSpots.Instance;

        if (spots.Active)
        {
            spots.Cancel();
            Sfx.Play("ui_back");
            Toast.Show("Cancelled");
            return;
        }
        if (!TrapSpots.HasUntreatedPlot())
        {
            s.flash = 1f;
            Sfx.Play("ui_error");
            Toast.Show(Plot.Active.Count == 0 ? "Clear a plot first" : "All plots are treated");
            return;
        }
        if (inv.Get(ItemType.Pills) > 0)
        {
            s.pulse = 0.5f;
            spots.Begin(ItemType.Pills);
            return;
        }
        if (!PayCoins(pillsPrice, s)) return;
        inv.Add(ItemType.Pills, 1);
        spots.Begin(ItemType.Pills);
    }

    // turret: buy, then choose a place in a middle grass cell
    void BuyTurret(ShopSlot s, ItemType item, int price)
    {
        var inv = Inventory.Instance;
        var spots = TrapSpots.Instance;

        if (spots.Active)
        {
            spots.Cancel();
            Sfx.Play("ui_back");
            Toast.Show("Cancelled");
            return;
        }
        if (!TrapSpots.HasFreeTurretSpot())
        {
            s.flash = 1f;
            Sfx.Play("ui_error");
            Toast.Show("No free turret place");
            return;
        }
        if (inv.Get(item) > 0)
        {
            s.pulse = 0.5f;
            spots.Begin(item);
            return;
        }
        if (!PayCoins(price, s)) return;
        inv.Add(item, 1);
        spots.Begin(item);
    }

    // automation device: buy, then choose a place between two plots
    void BuyDevice(ShopSlot s, ItemType item, int price)
    {
        var inv = Inventory.Instance;
        var spots = TrapSpots.Instance;

        if (spots.Active)
        {
            spots.Cancel();
            Sfx.Play("ui_back");
            Toast.Show("Cancelled");
            return;
        }
        if (!TrapSpots.HasFreeDeviceSpot())
        {
            s.flash = 1f;
            Sfx.Play("ui_error");
            Toast.Show("No free place between plots");
            return;
        }
        if (inv.Get(item) > 0)
        {
            s.pulse = 0.5f;
            spots.Begin(item);
            return;
        }
        if (!PayCoins(price, s)) return;
        inv.Add(item, 1);
        spots.Begin(item);
    }

    // trap / mine / doll: buy it, then choose its place on the map
    void BuyPlaceable(ShopSlot s, ItemType item, int price)
    {
        var inv = Inventory.Instance;
        var spots = TrapSpots.Instance;

        if (spots.Active)
        {
            spots.Cancel();
            Sfx.Play("ui_back");
            Toast.Show("Cancelled");
            return;
        }
        if (inv.Get(item) > 0)          // you already own one: put it down first
        {
            s.pulse = 0.5f;
            spots.Begin(item);
            return;
        }
        if (!PayCoins(price, s)) return;
        inv.Add(item, 1);
        spots.Begin(item);
    }

    void Click(ShopSlot s)
    {
        var inv = Inventory.Instance;
        var up = Upgrades.Instance;

        switch (s.id)
        {
            case "wheat_seed": BuySeed(s, ItemType.WheatSeed, wheatSeedCost); break;
            case "tomato_seed": BuySeed(s, ItemType.TomatoSeed, tomatoSeedCost); break;
            case "corn_seed": BuySeed(s, ItemType.CornSeed, cornSeedCost); break;

            case "weapon":
                if (up.weaponLevel >= Upgrades.MaxWeaponLevel) { Toast.Show("Weapon is maxed"); break; }
                if (!PayCoins(up.WeaponPrice, s)) break;
                up.weaponLevel++;
                Toast.Show("Damage " + up.Damage);
                break;

            case "fence":
                if (up.fenceTier >= Upgrades.MaxFenceTier) { Toast.Show("Fence is maxed"); break; }
                if (!PayCoins(up.FencePrice, s)) break;
                up.fenceTier++;
                Fence.Instance.SetTier(up.fenceTier);
                Toast.Show(FenceNames[up.fenceTier] + " fence");
                break;

            case "chicken_hp":
                if (up.hpLevel >= Upgrades.MaxHpLevel) { Toast.Show("Health is maxed"); break; }
                if (!PayEggs(up.HpEggPrice, s)) break;
                up.hpLevel++;
                ChickenManager.Instance.SetMaxHp(up.ChickenMaxHp);
                Toast.Show("Chicken HP " + up.ChickenMaxHp);
                break;

            case "chicken_count":
                if (!ChickenManager.Instance.CanAdd) { Toast.Show("Pen is full"); break; }
                if (!PayCoins(up.ChickenPrice, s)) break;
                up.chickenBuys++;
                ChickenManager.Instance.Spawn();
                Toast.Show("+1 Chicken");
                break;

            case "trap1": BuyPlaceable(s, ItemType.Trap1, trap1Price); break;
            case "trap2": BuyPlaceable(s, ItemType.Trap2, trap2Price); break;
            case "mine": BuyPlaceable(s, ItemType.Mine, minePrice); break;
            case "doll": BuyPlaceable(s, ItemType.Doll, dollPrice); break;
            case "pills": BuyPills(s); break;
            case "auto1": BuyDevice(s, ItemType.AutoSeed, autoSeedPrice); break;
            case "auto2": BuyDevice(s, ItemType.AutoWater, autoWaterPrice); break;
            case "auto3": BuyDevice(s, ItemType.AutoFarm, autoFarmPrice); break;
            case "tur4": BuyTurret(s, ItemType.TurretWood, turretWoodPrice); break;
            case "tur5": BuyTurret(s, ItemType.TurretBow, turretBowPrice); break;
            case "tur6": BuyTurret(s, ItemType.TurretGun, turretGunPrice); break;
        }
    }

    // ---------- slot visuals ----------
    void RefreshAll()
    {
        var inv = Inventory.Instance;
        if (inv == null) return;
        lastCoins = inv.Get(ItemType.Coin);
        lastEggs = inv.Get(ItemType.Egg);
        lastChickens = Chicken.All.Count;
        lastItems = inv.Get(ItemType.Trap1) * 1 + inv.Get(ItemType.Trap2) * 7 + inv.Get(ItemType.Mine) * 31 +
                    inv.Get(ItemType.Doll) * 127 + inv.Get(ItemType.WheatSeed) + inv.Get(ItemType.TomatoSeed) * 3 + inv.Get(ItemType.CornSeed) * 5 + inv.Get(ItemType.Pills) * 211 + inv.Get(ItemType.AutoWater) * 401 + inv.Get(ItemType.AutoSeed) * 809 + inv.Get(ItemType.AutoFarm) * 1601 + inv.Get(ItemType.TurretWood) * 3203 + inv.Get(ItemType.TurretBow) * 6421 + inv.Get(ItemType.TurretGun) * 12853;
        foreach (var page in pages)
            foreach (var s in page.slots) Refresh(s);
    }

    void SetPrice(ShopSlot s, string text, Sprite icon, bool affordable)
    {
        bool showIcon = icon != null;
        // a maxed upgrade shows only "MAX" (no sprite of the last level)
        bool isMax = text == "MAX";
        s.icon.enabled = !isMax && s.label == null;
        if (s.maxText != null) s.maxText.gameObject.SetActive(isMax);
        s.priceIcon.enabled = showIcon;
        if (showIcon && s.priceIcon.sprite != icon)
        {
            s.priceIcon.sprite = icon;
            s.priceIcon.rectTransform.sizeDelta = icon.rect.size * iconScale;   // whole-number multiple of the art
        }
        s.priceText.rectTransform.anchoredPosition = new Vector2(showIcon ? -4f : -17f, s.priceText.rectTransform.anchoredPosition.y);
        if (s.priceText.text != text) s.priceText.text = text;
        s.priceText.color = affordable ? Color.white : new Color(1f, 0.45f, 0.45f, 1f);
    }

    void SetCount(ShopSlot s, int n)
    {
        s.countText.text = n > 0 ? "x" + n : "";
    }

    void Refresh(ShopSlot s)
    {
        var inv = Inventory.Instance;
        var up = Upgrades.Instance;
        int coins = inv.Get(ItemType.Coin);
        int eggs = inv.Get(ItemType.Egg);

        switch (s.id)
        {
            case "wheat_seed": SetPrice(s, wheatSeedCost.ToString(), coinIcon, coins >= wheatSeedCost); SetCount(s, inv.Get(ItemType.WheatSeed)); break;
            case "tomato_seed": SetPrice(s, tomatoSeedCost.ToString(), coinIcon, coins >= tomatoSeedCost); SetCount(s, inv.Get(ItemType.TomatoSeed)); break;
            case "corn_seed": SetPrice(s, cornSeedCost.ToString(), coinIcon, coins >= cornSeedCost); SetCount(s, inv.Get(ItemType.CornSeed)); break;

            case "weapon":
                SetIcon(s, weaponIcons[Mathf.Min(up.weaponLevel, weaponIcons.Length - 1)]);
                if (up.weaponLevel >= Upgrades.MaxWeaponLevel) SetPrice(s, "MAX", null, true);
                else SetPrice(s, up.WeaponPrice.ToString(), coinIcon, coins >= up.WeaponPrice);
                break;

            case "fence":
                SetIcon(s, fenceIcons[Mathf.Min(up.fenceTier, fenceIcons.Length - 1)]);
                if (up.fenceTier >= Upgrades.MaxFenceTier) SetPrice(s, "MAX", null, true);
                else SetPrice(s, up.FencePrice.ToString(), coinIcon, coins >= up.FencePrice);
                break;

            case "chicken_hp":
                if (up.hpLevel >= Upgrades.MaxHpLevel) SetPrice(s, "MAX", null, true);
                else SetPrice(s, up.HpEggPrice.ToString(), eggIcon, eggs >= up.HpEggPrice);
                break;

            case "chicken_count":
                if (!ChickenManager.Instance.CanAdd) SetPrice(s, "MAX", null, true);
                else SetPrice(s, up.ChickenPrice.ToString(), coinIcon, coins >= up.ChickenPrice);
                break;

            case "trap1": SetPrice(s, trap1Price.ToString(), coinIcon, coins >= trap1Price); SetCount(s, inv.Get(ItemType.Trap1)); break;
            case "trap2": SetPrice(s, trap2Price.ToString(), coinIcon, coins >= trap2Price); SetCount(s, inv.Get(ItemType.Trap2)); break;
            case "mine": SetPrice(s, minePrice.ToString(), coinIcon, coins >= minePrice); SetCount(s, inv.Get(ItemType.Mine)); break;
            case "doll": SetPrice(s, dollPrice.ToString(), coinIcon, coins >= dollPrice); SetCount(s, inv.Get(ItemType.Doll)); break;
            case "pills": SetPrice(s, pillsPrice.ToString(), coinIcon, coins >= pillsPrice); SetCount(s, inv.Get(ItemType.Pills)); break;
            case "auto1": SetPrice(s, autoSeedPrice.ToString(), coinIcon, coins >= autoSeedPrice); SetCount(s, inv.Get(ItemType.AutoSeed)); break;
            case "auto2": SetPrice(s, autoWaterPrice.ToString(), coinIcon, coins >= autoWaterPrice); SetCount(s, inv.Get(ItemType.AutoWater)); break;
            case "auto3": SetPrice(s, autoFarmPrice.ToString(), coinIcon, coins >= autoFarmPrice); SetCount(s, inv.Get(ItemType.AutoFarm)); break;
            case "tur4": SetPrice(s, turretWoodPrice.ToString(), coinIcon, coins >= turretWoodPrice); SetCount(s, inv.Get(ItemType.TurretWood)); break;
            case "tur5": SetPrice(s, turretBowPrice.ToString(), coinIcon, coins >= turretBowPrice); SetCount(s, inv.Get(ItemType.TurretBow)); break;
            case "tur6": SetPrice(s, turretGunPrice.ToString(), coinIcon, coins >= turretGunPrice); SetCount(s, inv.Get(ItemType.TurretGun)); break;
        }
    }
}
