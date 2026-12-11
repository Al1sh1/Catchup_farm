using System.Collections.Generic;
using UnityEngine;

public enum EnemyKind { Fox, Wolf, Bear }

/// <summary>
/// Animal: comes down one of the roads, then goes for a doll (if there is one) or for ONE chicken.
/// Bites its target every attackInterval seconds. When the target is gone it picks the next one.
/// While the pen fence still stands, the bites meant for a chicken hit the fence instead.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class Enemy : MonoBehaviour
{
    public static readonly List<Enemy> All = new List<Enemy>();

    public EnemyKind kind = EnemyKind.Fox;
    public int hp = 3;
    public float speed = 2.6f;
    public float fenceReach = 0.75f;   // how close to the fence it must be to bite (through it) a chicken
    public float fenceStand = 0.4f;    // where it stands: this far outside the fence (well inside fenceReach)
    public float dollReach = 1.4f;     // how close to a doll it must be to bite it
    public float attackInterval = 5f;
    public int damage = 1;

    /// <summary>The road (world x) the animal walks down; set by the spawner.</summary>
    public float routeX;
    public float routeY = -2.5f;       // the road above the pen

    Rigidbody2D rb;
    HopAnimator hop;
    SpriteRenderer sr;
    HitFlash flash;
    Chicken chickenTarget;
    Doll dollTarget;
    float attackTimer;
    bool onRoute = true;

    public Collider2D Col { get; private set; }

    /// <summary>0, 1, 2 = fox1 / fox2 / fox3 (wolf, bear the same): stronger versions of the same animal.</summary>
    public int Tier { get; private set; }

    // per tier: health x1 / x1.5 / x2, +1 bite damage per tier, a little faster and quicker bites
    static readonly float[] HpMul = { 1f, 1.5f, 2f };

    /// <summary>Called by the spawner right after the animal is created.</summary>
    public void SetTier(int tier, Sprite look)
    {
        Tier = Mathf.Clamp(tier, 0, 2);
        if (look != null && sr != null) sr.sprite = look;
        hp = Mathf.Max(1, Mathf.RoundToInt(hp * HpMul[Tier]));
        damage += Tier;
        speed *= 1f + 0.06f * Tier;
        attackInterval *= 1f - 0.08f * Tier;
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        hop = GetComponent<HopAnimator>();
        sr = SpriteUtil.Visual(transform);
        flash = GetComponent<HitFlash>();
        Col = GetComponent<Collider2D>();
    }

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    void Start()
    {
        // enemies don't push the player or each other (only the fence etc. blocks them)
        if (PlayerController.Instance != null)
            Physics2D.IgnoreCollision(Col, PlayerController.Instance.GetComponent<Collider2D>());
        foreach (var e in All)
            if (e != this) Physics2D.IgnoreCollision(Col, e.Col);
        // uncleared junk must never block (or trap) an enemy, otherwise the player could wall the road in
        foreach (var j in PlotSlot.JunkColliders)
            if (j != null) Physics2D.IgnoreCollision(Col, j);
        // its cry when it comes (a whole wave makes one cry per kind)
        Sfx.Play(kind == EnemyKind.Bear ? "enemy_bear" : (kind == EnemyKind.Wolf ? "enemy_wolf" : "enemy_fox"), 0.7f, 0.08f, 0f, 0.6f);
    }

    bool HasTarget { get { return (dollTarget != null && dollTarget.Alive) || (chickenTarget != null && chickenTarget.Alive); } }

    void PickTarget()
    {
        chickenTarget = null;
        dollTarget = null;
        attackTimer = 0f;

        float bestD = float.MaxValue;
        foreach (var d in Doll.All)
        {
            if (!d.Alive) continue;
            float dist = Vector2.Distance(transform.position, d.transform.position);
            if (dist < bestD) { bestD = dist; dollTarget = d; }
        }
        if (dollTarget != null) return;

        foreach (var c in Chicken.All)
        {
            if (!c.Alive) continue;
            float dist = Vector2.Distance(transform.position, c.transform.position);
            if (dist < bestD) { bestD = dist; chickenTarget = c; }
        }
    }

    Vector2 TargetPos()
    {
        if (dollTarget != null && dollTarget.Alive) return dollTarget.transform.position;
        return chickenTarget.transform.position;
    }

    // a doll appeared while we were heading to a chicken: switch to it
    void CheckDolls()
    {
        if (dollTarget == null && Doll.All.Count > 0) PickTarget();
    }

    bool AtTarget(Vector2 feet)
    {
        if (dollTarget != null && dollTarget.Alive)
            return Vector2.Distance(feet, dollTarget.transform.position) <= dollReach;
        return Fence.Instance == null || Fence.Instance.DistanceTo(feet) <= fenceReach;
    }

    void Update()
    {
        if (!GameManager.Instance.IsPlaying)
        {
            hop.moving = false;
            return;
        }

        if (!HasTarget) PickTarget(); else CheckDolls();
        if (!HasTarget) { hop.moving = false; return; }

        Vector2 feet = transform.position;
        Vector2 to = TargetPos() - feet;
        sr.flipX = to.x < 0f; // sprite faces right by default

        if (onRoute && (dollTarget != null || feet.y <= routeY + 0.1f)) onRoute = false;

        if (!onRoute && AtTarget(feet))
        {
            hop.moving = false;
            attackTimer += Time.deltaTime;
            if (attackTimer >= attackInterval)
            {
                attackTimer = 0f;
                var fence = Fence.Instance;
                if (dollTarget != null && dollTarget.Alive) dollTarget.TakeDamage(damage);
                // the fence takes the bites first (a bear breaks it twice as fast); a broken fence lets them through
                else if (fence != null && !fence.Broken) fence.TakeHit(kind == EnemyKind.Bear ? damage * 2 : damage);
                else if (chickenTarget != null && kind == EnemyKind.Bear) { Sfx.Play("enemy_bear", 0.5f, 0.1f, 0f, 1.5f); chickenTarget.TakeDamage(damage); }
                else if (chickenTarget != null) chickenTarget.TakeDamage(damage);
            }
        }
        else
        {
            hop.moving = true;
            attackTimer = 0f;
        }
    }

    void FixedUpdate()
    {
        if (!GameManager.Instance.IsPlaying || !HasTarget || !hop.moving)
        {
            PhysicsCompat.SetVelocity(rb, Vector2.zero);
            return;
        }
        Vector2 dest;
        if (onRoute) dest = new Vector2(routeX, routeY);
        else if (dollTarget != null && dollTarget.Alive) dest = TargetPos();
        // a chicken: walk to the nearest spot just outside the fence, never into the fence
        else if (Fence.Instance != null) dest = Fence.Instance.ApproachPoint(rb.position, fenceStand);
        else dest = TargetPos();
        Vector2 to = dest - rb.position;
        PhysicsCompat.SetVelocity(rb, to.normalized * speed);
    }

    // coins dropped when killed: the stronger the animal, the more (fox / wolf / bear x tier 1 / 2 / 3)
    static readonly int[,] KillCoins = { { 1, 2, 3 }, { 2, 3, 5 }, { 4, 6, 9 } };

    public int Reward { get { return KillCoins[(int)kind, Tier]; } }

    bool dead;

    public void TakeDamage(int amount)
    {
        if (dead) return;
        hp -= amount;
        if (flash != null) flash.Flash();
        Effects.DamageHeart(transform.position + Vector3.up * 1.6f);
        if (hp > 0) { Sfx.Play("hit_enemy", 0.8f, 0.1f); return; }
        dead = true;
        Sfx.Play("enemy_die", 0.9f, 0.08f);
        Effects.DropCoins(transform.position + Vector3.up * 0.5f, Reward);
        Destroy(gameObject);
    }
}
