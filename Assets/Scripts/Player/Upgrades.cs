using UnityEngine;

/// <summary>Singleton: upgrade levels bought in the shop + price formula + difficulty "power".</summary>
public class Upgrades : MonoBehaviour
{
    public static Upgrades Instance { get; private set; }

    public const int MaxWeaponLevel = 6;  // damage 1 -> 7
    public const int MaxFenceTier = 4;    // wood, stone, copper, iron, gold
    public const int MaxHpLevel = 5;      // chicken HP 5 -> 10

    public int startWeaponPrice = 8;
    public int startFencePrice = 12;
    public int startHpPrice = 3;
    public int startChickenPrice = 20;   // chickens cost coins: 20, 42, 68, 98

    [HideInInspector] public int weaponLevel;
    [HideInInspector] public int fenceTier;
    [HideInInspector] public int hpLevel;
    [HideInInspector] public int chickenBuys;

    public int Damage { get { return 1 + weaponLevel; } }
    public int ChickenMaxHp { get { return 5 + hpLevel; } }

    public int WeaponPrice { get { return Price(startWeaponPrice, weaponLevel); } }
    public int FencePrice { get { return Price(startFencePrice, fenceTier); } }
    public int HpPrice { get { return Price(startHpPrice, hpLevel); } }
    public int ChickenPrice { get { return Price(startChickenPrice, chickenBuys); } }

    // Eggs are the sink for the egg income: the health upgrade is paid in EGGS.
    public int HpEggPrice { get { return Price(startHpPrice, hpLevel); } }            // 3, 8, 17, 30, 47

    /// <summary>How strong the player's defence is. Used by the enemy spawner: stronger = harder game.</summary>
    public int Power { get { return weaponLevel + fenceTier * 2 + hpLevel + chickenBuys; } }

    void Awake() { Instance = this; }

    /// <summary>Price after 'level' purchases: 5, 12, 23, 38 ... (each step is start+2, and every next step is 4 bigger).</summary>
    public static int Price(int start, int level)
    {
        return start + level * (start + 2) + 2 * level * (level - 1);
    }
}
