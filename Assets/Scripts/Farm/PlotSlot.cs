using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// One of the 12 plots (2 per farm cell). Every plot has its OWN junk, picked at random when the game starts
/// (stone, leaves, oak stump or birch). Walk up to a junk: a "5 coins" icon appears above it. Tap the icon:
/// pay and only this junk fades away - only this plot appears.
/// </summary>
public class PlotSlot : MonoBehaviour
{
    public Plot plot;
    public Sprite[] junkSprites;
    public Sprite priceSprite;
    public int price = 3;
    public float showRange = 2.2f;

    /// <summary>All junk colliders still on the map: enemies ignore them (they must never get stuck).</summary>
    public static readonly List<Collider2D> JunkColliders = new List<Collider2D>();

    public bool Cleared { get; private set; }

    SpriteRenderer junk;
    Collider2D junkCollider;
    SpriteRenderer icon;
    float iconShow;
    float shake;
    float clearT = -1f;
    Vector3 junkScale;
    Vector3 iconBase;

    void Start()
    {
        // random junk (created here, so every game / restart gives a different mix)
        Sprite s = junkSprites[Random.Range(0, junkSprites.Length)];
        var jgo = new GameObject("Junk");
        jgo.transform.SetParent(transform, false);
        jgo.transform.localScale = Vector3.one;      // art is drawn at the map scale (16 px tiles)
        junk = jgo.AddComponent<SpriteRenderer>();
        junk.sprite = s;
        junk.sortingOrder = SpriteUtil.OrderFromY(junk.bounds.min.y);
        var box = jgo.AddComponent<BoxCollider2D>();
        box.offset = new Vector2(0f, -s.bounds.size.y * 0.2f);
        box.size = new Vector2(s.bounds.size.x * 0.8f, s.bounds.size.y * 0.45f);
        junkCollider = box;
        JunkColliders.Add(box);
        foreach (var e in Enemy.All) Physics2D.IgnoreCollision(box, e.Col);
        junkScale = jgo.transform.localScale;

        var go = new GameObject("PriceIcon");
        go.transform.SetParent(transform, false);
        iconBase = new Vector3(junk.bounds.center.x, junk.bounds.max.y + 0.75f, 0f);
        go.transform.position = iconBase;
        go.transform.localScale = Vector3.zero;
        icon = go.AddComponent<SpriteRenderer>();
        icon.sprite = priceSprite;
        icon.sortingOrder = 2600;
    }

    void Update()
    {
        if (junk == null) return;
        if (clearT >= 0f) { UpdateClearing(); return; }
        if (Cleared) return;

        var player = PlayerController.Instance;
        bool near = GameManager.Instance.IsPlaying && player != null &&
                    Vector2.Distance(player.transform.position, junk.bounds.center) <= showRange;
        iconShow = Mathf.MoveTowards(iconShow, near ? 1f : 0f, Time.deltaTime * 6f);
        shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime * 4f);

        float e = 1f - Mathf.Pow(1f - iconShow, 3f);
        float bob = Mathf.Round(Mathf.Sin(Time.time * 5f) * 1.5f) / 16f;   // moves in whole art pixels
        icon.transform.localScale = Vector3.one * e;
        icon.transform.position = new Vector3(iconBase.x + Mathf.Round(Mathf.Sin(Time.time * 50f) * 2f * shake) / 16f, iconBase.y + bob, 0f);

        if (iconShow < 0.6f) return;
        Vector2 sp;
        if (!PointerInput.TryTap(out sp)) return;
        Vector3 wp = PointerInput.ToWorld(sp);
        Bounds b = icon.bounds;
        b.Expand(0.6f);
        if (!b.Contains(new Vector3(wp.x, wp.y, b.center.z))) return;

        PointerInput.Consume();
        if (Inventory.Instance.TryRemove(ItemType.Coin, price))
        {
            Effects.CoinsSpent(price);
            Effects.Dust(junk.bounds.center);
            clearT = 0f;
            junkCollider.enabled = false;
            JunkColliders.Remove(junkCollider);
        }
        else
        {
            shake = 1f;
            Toast.Show("Need " + price + " coins");
        }
    }

    void UpdateClearing()
    {
        clearT += Time.deltaTime / 0.6f;
        float t = Mathf.Clamp01(clearT);
        junk.color = new Color(1f, 1f, 1f, 1f - t);
        junk.transform.localScale = junkScale * (1f + 0.25f * t);
        junk.transform.position += Vector3.up * Time.deltaTime * 1.2f;
        icon.transform.localScale = Vector3.Lerp(icon.transform.localScale, Vector3.zero, 1f - Mathf.Exp(-14f * Time.deltaTime));
        if (clearT >= 1f)
        {
            Cleared = true;
            clearT = -1f;
            junk.gameObject.SetActive(false);
            icon.gameObject.SetActive(false);
            plot.gameObject.SetActive(true);     // only THIS plot appears
        }
    }
}
