using UnityEngine;

public enum ItemType
{
    Egg, WheatSeed, TomatoSeed, CornSeed, Water, Wheat, Tomato, Corn, Coin,
    Trap1, Trap2, Mine, Doll, Pills, AutoWater, AutoSeed, AutoFarm,
    TurretWood, TurretBow, TurretGun
}

/// <summary>Singleton: simple item counters (a real inventory UI will come later).</summary>
public class Inventory : MonoBehaviour
{
    public static Inventory Instance { get; private set; }

    /// <summary>Storage limit for eggs: more eggs stay lying in the pen (they cannot be picked up) until you spend some.</summary>
    public const int MaxEggs = 30;

    [Tooltip("Debug mode: start with lots of coins (normal game: 0)")]
    public int startCoins = 999;
    [Tooltip("Normal game: coins at the start")]
    public int normalStartCoins = 20;

    /// <summary>Debug mode (switch in the main menu, saved): 999 coins at the start and the debug counters (normal game: 20).</summary>
    public static bool DebugMode
    {
        get { return PlayerPrefs.GetInt("debug_mode", 0) == 1; }
        set { PlayerPrefs.SetInt("debug_mode", value ? 1 : 0); PlayerPrefs.Save(); }
    }

    /// <summary>Backpack capacity of an item (0 = no limit).</summary>
    public static int Capacity(ItemType t)
    {
        switch (t)
        {
            case ItemType.Water: return 10;
            case ItemType.Egg: return MaxEggs;
            case ItemType.Wheat:
            case ItemType.Tomato:
            case ItemType.Corn: return 30;
            default: return 0;
        }
    }

    public bool HasRoom(ItemType t, int n = 1)
    {
        int cap = Capacity(t);
        return cap <= 0 || Get(t) + n <= cap;
    }

    /// <summary>Start coins for the chosen mode (called again when the mode is switched in the menu).</summary>
    public void ApplyMode()
    {
        counts[(int)ItemType.Coin] = DebugMode ? startCoins : normalStartCoins;
        TotalCoinsEarned = 0;
    }

    int[] counts;

    void Awake()
    {
        Instance = this;
        counts = new int[System.Enum.GetValues(typeof(ItemType)).Length];
        ApplyMode();
    }

    public int Get(ItemType t) { return counts[(int)t]; }

    /// <summary>All coins the player got during this game (not counting the start coins).</summary>
    public int TotalCoinsEarned { get; private set; }

    public void Add(ItemType t, int n = 1)
    {
        int cap = Capacity(t);
        counts[(int)t] = cap > 0 ? Mathf.Min(cap, counts[(int)t] + n) : counts[(int)t] + n;   // the backpack is full: the rest is lost
        if (t == ItemType.Coin && n > 0) TotalCoinsEarned += n;
    }

    public bool TryRemove(ItemType t, int n = 1)
    {
        if (counts[(int)t] < n) return false;
        counts[(int)t] -= n;
        return true;
    }

    /// <summary>Items that are put on a plot (chosen with markers on the plots): seeds and the bug pills.</summary>
    public static bool TargetsPlot(ItemType t) { return IsSeed(t) || t == ItemType.Pills; }

    /// <summary>Automation devices: put between the two plots of a farm cell.</summary>
    public static bool IsDevice(ItemType t) { return t == ItemType.AutoWater || t == ItemType.AutoSeed || t == ItemType.AutoFarm; }

    /// <summary>Turrets: put on the two spots of the middle grass cells.</summary>
    public static bool IsTurret(ItemType t) { return t == ItemType.TurretWood || t == ItemType.TurretBow || t == ItemType.TurretGun; }

    public static bool IsSeed(ItemType t)
    {
        return t == ItemType.WheatSeed || t == ItemType.TomatoSeed || t == ItemType.CornSeed;
    }
}
