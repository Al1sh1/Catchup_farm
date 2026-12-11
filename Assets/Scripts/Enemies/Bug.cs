using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Bug: comes in from the left or the right edge and walks straight to a plot with a crop (it walks through
/// everything, nothing blocks it). Standing on the plot it slowly bites the crop (same bite for every kind).
/// A plot treated with pills hurts it: 2 damage per hit (one hidden use of the pills per hit).
/// When there is no crop left it walks to the opposite edge and disappears.
/// Kinds: grey = light and fragile (fast, 1-2 HP), brown = medium (2-4 HP), black = fat (slow, 4-6 HP).
/// </summary>
public class Bug : MonoBehaviour
{
    public static readonly List<Bug> All = new List<Bug>();

    public int hp = 1;
    public float speed = 0.7f;
    public float biteInterval = 2.5f;
    public int biteDamage = 1;
    public int pillDamage = 2;
    public float pillInterval = 1f;
    public float touchRange = 0.35f;
    public int reward;          // coins when killed: grey 0, brown 1, black 2

    Plot target;
    float biteTimer, pillTimer;
    float exitX;
    bool leaving;
    SpriteRenderer sr;
    HitFlash flash;
    HopAnimator hop;

    public static Bug Spawn(Sprite sprite, int hp, float speed, Vector2 from, float exitX)
    {
        var go = new GameObject("Bug");
        go.transform.position = from;
        var vis = new GameObject("Visual");
        vis.transform.SetParent(go.transform, false);
        var r = vis.AddComponent<SpriteRenderer>();
        r.sprite = sprite;
        go.AddComponent<SortByY>();
        go.AddComponent<HitFlash>();
        var h = go.AddComponent<HopAnimator>();
        h.visual = vis.transform;
        h.hopHeight = 0.06f;      // small, fast steps: it crawls
        h.hopSpeed = 18f;
        h.tiltDegrees = 3f;
        h.squash = 0.06f;
        var b = go.AddComponent<Bug>();
        b.hp = hp;
        b.speed = speed;
        b.exitX = exitX;
        b.reward = speed < 0.6f ? 2 : (speed < 0.9f ? 1 : 0);
        return b;
    }

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    void Awake()
    {
        sr = SpriteUtil.Visual(transform);
        flash = GetComponent<HitFlash>();
        hop = GetComponent<HopAnimator>();
    }

    void Update()
    {
        if (!GameManager.Instance.IsPlaying) { hop.moving = false; return; }

        if (!leaving && (target == null || !target.isActiveAndEnabled || !target.HasCrop)) target = FindCrop();
        if (target == null) leaving = true;

        Vector2 pos = transform.position;
        if (leaving)
        {
            MoveTo(new Vector2(exitX, pos.y));
            if (Mathf.Abs(transform.position.x - exitX) < 0.05f) Destroy(gameObject);
            return;
        }

        Vector2 dest = target.transform.position;
        if (Vector2.Distance(pos, dest) > touchRange)
        {
            MoveTo(dest);
            return;
        }

        // on the plot
        hop.moving = false;
        if (target.Treated)
        {
            pillTimer -= Time.deltaTime;
            if (pillTimer <= 0f)
            {
                pillTimer = pillInterval;
                if (target.PillHit()) { TakeDamage(pillDamage); if (hp <= 0) return; }
            }
        }
        biteTimer += Time.deltaTime;
        if (biteTimer >= biteInterval)
        {
            biteTimer = 0f;
            target.Bite(biteDamage);
            Sfx.Play("bug_bite", 0.6f, 0.12f, 0f, 0.3f);
        }
    }

    void MoveTo(Vector2 dest)
    {
        Vector2 pos = transform.position;
        Vector2 d = dest - pos;
        if (Mathf.Abs(d.x) > 0.01f) sr.flipX = d.x < 0f;
        transform.position = Vector2.MoveTowards(pos, dest, speed * Time.deltaTime);
        hop.moving = true;
    }

    Plot FindCrop()
    {
        Plot best = null;
        float bestD = float.MaxValue;
        foreach (var p in Plot.Active)
        {
            if (!p.HasCrop) continue;
            float d = Vector2.Distance(transform.position, p.transform.position);
            if (d < bestD) { bestD = d; best = p; }
        }
        return best;
    }

    public void TakeDamage(int dmg)
    {
        hp -= dmg;
        if (flash != null) flash.Flash();
        Effects.DamageHeart(transform.position + Vector3.up * 0.6f);
        if (hp > 0) { Sfx.Play("hit_enemy", 0.6f, 0.15f); return; }
        Sfx.Play("bug_die", 0.9f, 0.1f);
        Effects.DropCoins(transform.position + Vector3.up * 0.3f, reward);
        Destroy(gameObject);
    }
}
