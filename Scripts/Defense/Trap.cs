using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Wooden trap: 1 or 2 damage, breaks after 2 uses.
/// Iron spikes: 3 or 5 damage, breaks after 3 or 5 uses.
/// Mine: explodes at once, 10 or 15 damage to everything near.
/// </summary>
public class Trap : MonoBehaviour
{
    public ItemType type;
    public int uses;
    public float triggerRadius = 1.0f;
    public float blastRadius = 2.6f;

    int spotIndex;
    int minDmg, maxDmg;
    readonly Dictionary<Enemy, float> cooldown = new Dictionary<Enemy, float>();
    SpriteRenderer sr;
    bool dead;
    float fade = -1f;

    public void Setup(ItemType t, int spot)
    {
        type = t;
        spotIndex = spot;
        sr = GetComponent<SpriteRenderer>();
        switch (t)
        {
            case ItemType.Trap1: uses = 2; minDmg = 1; maxDmg = 2; break;
            case ItemType.Trap2: uses = Random.value < 0.5f ? 3 : 5; minDmg = 3; maxDmg = 5; break;
            case ItemType.Mine: uses = 1; minDmg = 10; maxDmg = 15; break;
        }
    }

    // two-value damage: exactly "a or b" (1/2 and 3/5 and 10/15), as in the design
    int RollDamage()
    {
        return Random.value < 0.5f ? minDmg : maxDmg;
    }

    void Update()
    {
        if (fade >= 0f)
        {
            fade += Time.deltaTime / 0.4f;
            sr.color = new Color(1f, 1f, 1f, 1f - Mathf.Clamp01(fade));
            if (fade >= 1f) Destroy(gameObject);
            return;
        }
        if (dead || !GameManager.Instance.IsPlaying) return;

        foreach (var e in Enemy.All)
        {
            if (e == null) continue;
            if (Vector2.Distance(e.transform.position, transform.position) > triggerRadius) continue;
            float until;
            if (cooldown.TryGetValue(e, out until) && Time.time < until) continue;
            cooldown[e] = Time.time + 1.2f;

            if (type == ItemType.Mine) { Explode(); return; }

            Sfx.Play("trap_snap", 1f, 0.08f);
            e.TakeDamage(RollDamage());
            uses--;
            transform.localScale *= 1.15f;
            if (uses <= 0) { Break(); return; }
            break; // one trigger per frame
        }

        // restore the little "hit" pop
        float baseScale = 1f;
        transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * baseScale, 1f - Mathf.Exp(-12f * Time.deltaTime));
    }

    void Explode()
    {
        dead = true;
        Sfx.Play("fence_break", 1f);   // the mine goes off
        Sfx.Play("trap_snap", 0.8f, 0f, 0f, 0f);
        int dmg = RollDamage();
        Effects.Explosion(transform.position, blastRadius);
        var victims = new List<Enemy>(Enemy.All);
        foreach (var e in victims)
            if (e != null && Vector2.Distance(e.transform.position, transform.position) <= blastRadius)
                e.TakeDamage(dmg);
        TrapSpots.Free(spotIndex);
        Destroy(gameObject);
    }

    void Break()
    {
        dead = true;
        TrapSpots.Free(spotIndex);
        fade = 0f;
    }
}
