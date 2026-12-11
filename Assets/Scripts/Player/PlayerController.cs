using UnityEngine;

/// <summary>
/// Drag control: press anywhere and drag - the player walks in the drag direction
/// (works the same with a mouse and with a finger). Also auto-hits enemies in range.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    public static PlayerController Instance { get; private set; }

    public Sprite[] skins;          // 0 = man, 1 = woman
    public float speed = 6f;
    [Tooltip("Drag distance for full speed, in canvas (art pixel) units")]
    public float stickTravelUnits = 24f;
    public float deadZone = 0.15f;

    public float attackRange = 1.7f;
    public float attackInterval = 2f;
    public int attackDamage = 1;

    // for the on-screen stick (Joystick.cs): base stays where the finger touched, the knob follows the finger
    public bool StickVisible { get { return dragging && !blocked; } }
    public Vector2 StickCenter { get { return dragStart; } }
    public Vector2 StickKnob { get; private set; }
    public float StickRadiusPixels { get { return Mathf.Max(1f, stickTravelUnits); } }

    Rigidbody2D rb;
    HopAnimator hop;
    SpriteRenderer sr;
    Vector2 dragStart;
    bool dragging;
    bool blocked;
    Vector2 moveInput;
    float nextAttack;

    void Awake()
    {
        Instance = this;
        rb = GetComponent<Rigidbody2D>();
        hop = GetComponent<HopAnimator>();
        sr = SpriteUtil.Visual(transform);
        ApplySkin(PlayerPrefs.GetInt("player_skin", 0));
    }

    public void ApplySkin(int i)
    {
        if (skins != null && skins.Length > 0 && sr != null)
            sr.sprite = skins[Mathf.Clamp(i, 0, skins.Length - 1)];
    }

    void Update()
    {
        if (!GameManager.Instance.IsPlaying)
        {
            moveInput = Vector2.zero;
            hop.moving = false;
            return;
        }

        ReadDrag();
        hop.moving = moveInput.sqrMagnitude > 0.0001f;
        if (moveInput.x > 0.05f) sr.flipX = false;
        else if (moveInput.x < -0.05f) sr.flipX = true;

        TryAttack();

        // footsteps: two sounds in turn while walking
        if (hop.moving)
        {
            stepT -= Time.deltaTime;
            if (stepT <= 0f)
            {
                stepT = 0.26f;
                stepAlt = !stepAlt;
                Sfx.Play(stepAlt ? "step1" : "step2", 0.3f, 0.08f, 0f, 0.1f);
            }
        }
        else stepT = 0.05f;
    }

    float stepT;
    bool stepAlt;

    /// <summary>Called by UI: the current press belongs to the UI, so it must not move the player.</summary>
    public void BlockDrag()
    {
        blocked = true;
        dragging = false;
        moveInput = Vector2.zero;
    }

    void ReadDrag()
    {
        Vector2 pos;
        if (PointerInput.TryGetPosition(out pos))
        {
            if (blocked) { moveInput = Vector2.zero; return; }
            if (!dragging) { dragging = true; dragStart = pos; }
            float radius = StickRadiusPixels;
            Vector2 d = pos - dragStart;
            if (d.magnitude > radius) d = d.normalized * radius;   // the base stays fixed, the knob stops at its edge
            StickKnob = dragStart + d;
            Vector2 n = d / radius;
            moveInput = n.magnitude < deadZone ? Vector2.zero : n;
        }
        else
        {
            dragging = false;
            blocked = false;
            moveInput = Vector2.zero;
        }
    }

    void TryAttack()
    {
        if (Time.time < nextAttack) return;
        Enemy target = null;
        float best = attackRange;
        foreach (var e in Enemy.All)
        {
            float d = Vector2.Distance(transform.position, e.transform.position);
            if (d < best) { best = d; target = e; }
        }
        if (target != null)
        {
            int dmg = Upgrades.Instance != null ? Upgrades.Instance.Damage : attackDamage;
            target.TakeDamage(dmg);   // (Enemy plays the hit / death sound)
            nextAttack = Time.time + attackInterval;
        }
    }

    void FixedUpdate()
    {
        Vector2 v = moveInput.normalized * speed * Mathf.Clamp01(moveInput.magnitude * 1.5f);
        PhysicsCompat.SetVelocity(rb, v);

        var area = WalkArea.Instance;
        if (area != null)
        {
            Vector2 p = rb.position;
            Vector2 c = area.Clamp(p);
            if (c != p) rb.position = c;
        }
    }
}
