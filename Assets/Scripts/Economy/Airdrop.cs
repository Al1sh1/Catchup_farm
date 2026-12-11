using UnityEngine;

/// <summary>
/// Airdrop: enters the sky from one side and slowly floats to the other side. The crate sways under the balloon.
/// If the player does not tap it before it leaves, it simply disappears.
/// Tap it: it falls straight down, gets squashed on the ground and drops coins.
/// </summary>
public class Airdrop : MonoBehaviour
{
    public static Airdrop Current { get; private set; }

    public float swingAngle = 9f;
    public float swingPeriod = 5f;
    public float flySpeed = 1.5f;   // units per second

    enum S { Flying, Falling, Squash, Wait, Fade }
    S state;

    Sprite coinSprite;
    int coinValue;
    Transform sway, visual;
    SpriteRenderer sr;
    float scale, pivotLocal, extY;
    float t, vy, landRootY, groundY, squashT;
    float dir;       // +1 = flying to the right, -1 = to the left
    float baseY;

    public static void Spawn(Sprite sprite, Sprite coin, int value, bool fromLeft, float y, float scale, float speed)
    {
        var go = new GameObject("Airdrop");
        float startX = fromLeft ? -13.5f : 13.5f;
        go.transform.position = new Vector3(startX, y, 0f);
        var a = go.AddComponent<Airdrop>();
        a.Init(sprite, coin, value, scale, fromLeft ? 1f : -1f, speed);
    }

    void Init(Sprite sprite, Sprite coin, int value, float sc, float direction, float speed)
    {
        coinSprite = coin;
        coinValue = value;
        scale = sc;
        dir = direction;
        flySpeed = speed;
        baseY = transform.position.y;
        transform.localScale = Vector3.one * sc;

        extY = sprite.bounds.extents.y;
        pivotLocal = extY - 4.5f / sprite.pixelsPerUnit; // balloon center (4.5 px from the top)

        var swayGo = new GameObject("Sway");
        swayGo.transform.SetParent(transform, false);
        sway = swayGo.transform;

        var vGo = new GameObject("Visual");
        vGo.transform.SetParent(sway, false);
        vGo.transform.localPosition = new Vector3(0f, -pivotLocal, 0f);
        visual = vGo.transform;
        sr = vGo.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 5;  // in the sky band, in front of the clouds AND the bushes (never hidden by them)

        Current = this;
    }

    void OnDestroy() { if (Current == this) Current = null; }

    void Update()
    {
        float dt = Time.deltaTime;
        switch (state)
        {
            case S.Flying:
                if (!GameManager.Instance.IsPlaying) break;
                t += dt;
                Vector3 p0 = transform.position;
                p0.x += dir * flySpeed * dt;
                p0.y = baseY + Mathf.Sin(t * 1.3f) * 0.12f;
                transform.position = p0;
                sway.localRotation = Quaternion.Euler(0f, 0f, -swingAngle * Mathf.Sin(t * 2f * Mathf.PI / swingPeriod));
                if (Mathf.Abs(p0.x) > 14f && Mathf.Sign(p0.x) == dir) { Destroy(gameObject); return; } // missed it
                TryTap();
                break;

            case S.Falling:
                vy += 30f * dt;
                Vector3 p = transform.position;
                p.y -= vy * dt;
                sway.localRotation = Quaternion.Slerp(sway.localRotation, Quaternion.identity, 1f - Mathf.Exp(-12f * dt));
                if (p.y <= landRootY)
                {
                    p.y = landRootY;
                    sway.localRotation = Quaternion.identity;
                    sr.sortingOrder = 2400;
                    state = S.Squash;
                    Sfx.Play("airdrop_land");
                    squashT = 0f;
                }
                transform.position = p;
                break;

            case S.Squash:
                squashT += dt / 0.2f;
                float e = 1f - Mathf.Pow(1f - Mathf.Clamp01(squashT), 3f);
                float sy = Mathf.Lerp(1f, 0.3f, e);
                float sx = Mathf.Lerp(1f, 1.5f, e);
                visual.localScale = new Vector3(sx, sy, 1f);
                visual.localPosition = new Vector3(0f, -pivotLocal - extY * (1f - sy), 0f); // bottom stays on the ground
                if (squashT >= 1f)
                {
                    // a little coin shower
                    int n = Mathf.Max(1, coinValue / 5);
                    for (int i = 0; i < n; i++)
                        WheatDrop.Spawn(coinSprite, new Vector3(transform.position.x, groundY + 0.5f, 0f), ItemType.Coin, 5, 1f);
                    state = S.Wait;
                    t = 0f;
                }
                break;

            case S.Wait:
                t += dt;
                if (t > 1f) { state = S.Fade; t = 0f; }
                break;

            case S.Fade:
                t += dt / 0.6f;
                sr.color = new Color(1f, 1f, 1f, 1f - Mathf.Clamp01(t));
                if (t >= 1f) Destroy(gameObject);
                break;
        }
    }

    void TryTap()
    {
        if (Camera.main == null) return;
        Vector2 sp;
        if (!PointerInput.TryTap(out sp)) return;

        Vector3 wp = PointerInput.ToWorld(sp);
        Bounds b = sr.bounds;
        b.Expand(1.2f); // generous for a finger
        if (!b.Contains(new Vector3(wp.x, wp.y, b.center.z))) return;

        PointerInput.Consume();
        Fall();
    }

    void Fall()
    {
        groundY = Random.Range(-7f, 4f);
        Vector3 p = transform.position;
        p.x = Mathf.Clamp(p.x, -7.5f, 7.5f);
        transform.position = p;
        landRootY = groundY + (pivotLocal + extY) * scale;
        vy = 1f;
        sr.sortingOrder = 2400;   // while falling it is in front of the bushes and the animals
        Sfx.Play("airdrop_fall", 0.8f);
        state = S.Falling;
    }
}
