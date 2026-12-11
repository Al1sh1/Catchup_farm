using UnityEngine;

/// <summary>Scene-wide visual effects (holds the sprites they need).</summary>
public class Effects : MonoBehaviour
{
    public static Effects Instance { get; private set; }
    public Sprite damageHeart;
    public Sprite coin, egg;

    static readonly Color[] LeafColors =
    {
        new Color(0.24f, 0.6f, 0.24f), new Color(0.2f, 0.45f, 0.29f), new Color(0.42f, 0.75f, 0.19f), new Color(0.18f, 0.35f, 0.31f)
    };
    static readonly Color[] DustColors =
    {
        new Color(0.6f, 0.45f, 0.3f), new Color(0.5f, 0.5f, 0.5f), new Color(0.75f, 0.6f, 0.4f)
    };

    void Awake() { Instance = this; }

    /// <summary>Throws one damage heart out of the given position.</summary>
    public static void DamageHeart(Vector3 pos)
    {
        if (Instance == null || Instance.damageHeart == null) return;
        var go = new GameObject("DamageHeart");
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Instance.damageHeart;
        sr.sortingOrder = 3000;
        go.AddComponent<DamageHeart>();
    }

    static Vector3 Head()
    {
        var p = PlayerController.Instance;
        return p != null ? p.transform.position + new Vector3(0f, 0.6f, 0f) : Vector3.zero;
    }

    /// <summary>Coins spent: a coin floats up from the player with "-N".</summary>
    public static void CoinsSpent(int n)
    {
        if (n <= 0 || Instance == null) return;
        Sfx.Play("ui_spend", 0.8f);
        SpendFx.Spawn(Head(), Instance.coin, "-" + n, new Color(1f, 0.85f, 0.3f));
    }

    /// <summary>Eggs spent: an egg floats up from the player with "-N".</summary>
    public static void EggsSpent(int n)
    {
        if (n <= 0 || Instance == null) return;
        SpendFx.Spawn(Head(), Instance.egg, "-" + n, Color.white);
    }

    /// <summary>Coins earned (an order sent): "+N" floats up from the player.</summary>
    public static void CoinsGained(int n)
    {
        if (n <= 0 || Instance == null) return;
        SpendFx.Spawn(Head(), Instance.coin, "+" + n, new Color(0.5f, 1f, 0.5f));
    }

    /// <summary>Coins jump out of a killed enemy and fly to the player (one pickup per coin, at most 9).</summary>
    public static void DropCoins(Vector3 pos, int n)
    {
        if (n <= 0 || Instance == null || Instance.coin == null) return;
        int pieces = Mathf.Min(n, 9);
        for (int i = 0; i < pieces; i++)
        {
            int amount = n / pieces + (i < n % pieces ? 1 : 0);
            WheatDrop.Spawn(Instance.coin, pos + new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(0f, 0.3f), 0f), ItemType.Coin, amount, 1f);
        }
    }

    /// <summary>Leaves fly out of the bushes (an animal comes out).</summary>
    public static void Leaves(Vector3 pos) { Bit.Burst(pos, LeafColors, 12, 0.5f, 3.2f, 1500); }

    /// <summary>Dust and chips (junk cleared, something broke).</summary>
    public static void Dust(Vector3 pos) { Bit.Burst(pos, DustColors, 10, 0.4f, 2.6f, 2500); }

    /// <summary>Expanding orange blast (mine).</summary>
    public static void Explosion(Vector3 pos, float radius)
    {
        var go = new GameObject("Explosion");
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = SpriteUtil.Disc();
        sr.sortingOrder = 2900;
        go.AddComponent<Blast>().radius = radius;
    }
}
