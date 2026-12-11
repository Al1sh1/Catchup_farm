using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Turret: a base picture (16 x 32, two tiles) standing on a spot of the middle grass cells (2 per cell), and a
/// weapon (16 x 16, drawn pointing right) in the middle of the upper tile. The weapon turns towards the nearest
/// animal in range (in 22.5 degree steps; flipped when it aims to the left so it is never upside down) and shoots.
/// Every shot wears the turret out; after its last shot it breaks and disappears.
///   1 Wooden slingshot  - cheapest: weak, slow, breaks soon
///   2 Wooden crossbow   - medium price, medium damage
///   3 Iron machine gun  - most expensive, fastest, lasts longest
/// All numbers are in Stats() (one place to balance). Damage per coin over a turret's life grows with the price:
///   wood 30 dmg / 20 coins = 1.5, crossbow 90 / 45 = 2.0, machine gun 240 / 110 = 2.2;
///   damage per second: 0.25 / 0.8 / 1.33.
/// </summary>
public class Turret : MonoBehaviour
{
    public static readonly List<Turret> All = new List<Turret>();

    public struct TurretStats
    {
        public int damage; public float cooldown; public float range; public int shots;
        public float shotSpeed; public Color shotColor; public int shotW, shotH;
    }

    public static TurretStats Stats(ItemType k)
    {
        switch (k)
        {
            case ItemType.TurretWood:
                return new TurretStats { damage = 1, cooldown = 4.0f, range = 4.0f, shots = 30, shotSpeed = 7f,
                                         shotColor = new Color(0.55f, 0.55f, 0.55f), shotW = 2, shotH = 2 };
            case ItemType.TurretBow:
                return new TurretStats { damage = 2, cooldown = 2.5f, range = 5.0f, shots = 45, shotSpeed = 11f,
                                         shotColor = new Color(0.55f, 0.35f, 0.15f), shotW = 3, shotH = 1 };
            default:
                return new TurretStats { damage = 2, cooldown = 1.5f, range = 4.5f, shots = 120, shotSpeed = 15f,
                                         shotColor = new Color(1f, 0.9f, 0.3f), shotW = 1, shotH = 1 };
        }
    }

    public ItemType kind;
    public int spot;

    TurretStats st;
    int shotsLeft;
    float cool, angle, recoil;
    Transform weapon, barRoot, barFill;
    SpriteRenderer weaponSr;
    Vector3 weaponHome;

    public static Turret Create(ItemType kind, Sprite basePic, Sprite weaponPic, Vector2 pos, int spot)
    {
        var go = new GameObject("Turret_" + kind);
        go.transform.position = pos;
        var t = go.AddComponent<Turret>();
        t.kind = kind;
        t.spot = spot;
        t.st = Stats(kind);
        t.shotsLeft = t.st.shots;
        t.Build(basePic, weaponPic);
        return t;
    }

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    // base stands on the bottom of the spot's tile (8 px below the spot), weapon in the middle of the upper tile
    void Build(Sprite basePic, Sprite weaponPic)
    {
        float feetY = transform.position.y - 0.5f;
        int order = SpriteUtil.OrderFromY(feetY);

        var b = new GameObject("Base");
        b.transform.SetParent(transform, false);
        b.transform.position = new Vector3(transform.position.x, feetY, 0f);
        var bsr = b.AddComponent<SpriteRenderer>();
        bsr.sprite = basePic;
        bsr.sortingOrder = order;

        weapon = new GameObject("Weapon").transform;
        weapon.SetParent(transform, false);
        weaponHome = new Vector3(transform.position.x, feetY + 1.5f, 0f);      // 24 px up = centre of the upper tile
        weapon.position = weaponHome;
        weaponSr = weapon.gameObject.AddComponent<SpriteRenderer>();
        weaponSr.sprite = weaponPic;
        weaponSr.sortingOrder = order + 1;

        barRoot = new GameObject("Wear").transform;
        barRoot.SetParent(transform, false);
        barRoot.localPosition = Vector3.zero;
        Rect("BarBack", -6, -10, 12, 1, new Color(0f, 0f, 0f, 0.7f), order + 1);
        barFill = Rect("BarFill", -6, -10, 12, 1, new Color(1f, 0.8f, 0.3f), order + 2).transform;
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

    void Update()
    {
        if (!GameManager.Instance.IsPlaying) return;
        cool -= Time.deltaTime;

        Enemy best = null;
        float bestD = st.range;
        foreach (var e in Enemy.All)
        {
            if (e == null) continue;
            float d = Vector2.Distance(weaponHome, e.transform.position);
            if (d < bestD) { bestD = d; best = e; }
        }

        // turn towards the target (snapped to 22.5 degree steps so the pixels stay clean)
        if (best != null)
        {
            Vector2 to = (Vector2)(best.transform.position + Vector3.up * 0.5f) - (Vector2)weaponHome;
            float want = Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg;
            angle = Mathf.MoveTowardsAngle(angle, want, 540f * Time.deltaTime);
        }
        float snapped = Mathf.Round(angle / 22.5f) * 22.5f;
        bool left = Mathf.Abs(Mathf.DeltaAngle(0f, snapped)) > 90f;
        weaponSr.flipY = left;
        weapon.rotation = Quaternion.Euler(0f, 0f, snapped);
        recoil = Mathf.MoveTowards(recoil, 0f, Time.deltaTime * 6f);
        Vector3 dir = new Vector3(Mathf.Cos(snapped * Mathf.Deg2Rad), Mathf.Sin(snapped * Mathf.Deg2Rad), 0f);
        weapon.position = weaponHome - dir * Mathf.Round(recoil * 2f) / 16f;          // kicks back 1-2 px on a shot

        if (best == null || cool > 0f) return;
        if (Mathf.Abs(Mathf.DeltaAngle(angle, Mathf.Atan2(best.transform.position.y + 0.5f - weaponHome.y,
                                                           best.transform.position.x - weaponHome.x) * Mathf.Rad2Deg)) > 25f) return;

        cool = st.cooldown;
        recoil = 1f;
        Projectile.Fire(weaponHome + dir * 0.5f, best, st.damage, st.shotSpeed, st.shotColor, st.shotW, st.shotH);
        if (kind == ItemType.TurretWood) Sfx.Play("shot_wood", 0.6f, 0.1f);
        else if (kind == ItemType.TurretBow) Sfx.Play("shot_crossbow", 0.6f, 0.1f);
        else Sfx.Play("shot_machinegun", 0.4f, 0.12f, 0f, 0.05f);
        shotsLeft--;
        barFill.localScale = new Vector3(Mathf.Round(12f * shotsLeft / st.shots) / 16f, 1f / 16f, 1f);
        if (shotsLeft <= 0)
        {
            TrapSpots.FreeTurret(spot);
            Effects.Dust(transform.position);
            Toast.Show("A turret broke");
            Destroy(gameObject);
        }
    }
}
