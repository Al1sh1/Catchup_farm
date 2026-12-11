using System.Collections.Generic;
using UnityEngine;

/// <summary>A chicken: wanders inside the pen with little hops, lays an egg every 15 s, can be bitten.</summary>
public class Chicken : MonoBehaviour
{
    public static readonly List<Chicken> All = new List<Chicken>();

    public GameObject eggPrefab;
    public float eggInterval = 15f;
    public float moveSpeed = 1.2f;

    public int Hp { get; private set; }
    public int MaxHp { get; private set; }
    public bool Alive { get; private set; }

    HitFlash flash;
    HopAnimator hop;
    SpriteRenderer sr;
    float layTimer;
    bool moving;
    Vector2 target;
    float idleTimer;

    GameObject barRoot;
    Transform barFill;
    SpriteRenderer barFillSr;

    void Awake()
    {
        Alive = true;
        flash = GetComponent<HitFlash>();
        hop = GetComponent<HopAnimator>();
        sr = SpriteUtil.Visual(transform);
        idleTimer = Random.Range(0.3f, 1.5f);
        layTimer = Random.Range(0f, 4f); // chickens don't all lay at the same moment
        BuildBar();
    }

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    public void Init(int maxHp) { MaxHp = Hp = maxHp; }

    public void SetMaxHp(int newMax)
    {
        int diff = newMax - MaxHp;
        MaxHp = newMax;
        Hp = Mathf.Min(MaxHp, Hp + Mathf.Max(0, diff));
    }

    void BuildBar()
    {
        barRoot = new GameObject("HpBar");
        barRoot.transform.SetParent(transform, false);
        barRoot.transform.localPosition = new Vector3(0f, 1.25f, 0f);
        MakeBarPart("Back", new Color(0f, 0f, 0f, 0.8f), new Vector3(-0.55f, 0f, 0f), new Vector3(1.1f, 0.2f, 1f), 3100);
        var fill = MakeBarPart("Fill", Color.green, new Vector3(-0.5f, 0f, 0f), new Vector3(1f, 0.12f, 1f), 3101);
        barFill = fill.transform;
        barFillSr = fill;
        barRoot.SetActive(false);
    }

    SpriteRenderer MakeBarPart(string n, Color c, Vector3 pos, Vector3 scale, int order)
    {
        var go = new GameObject(n);
        go.transform.SetParent(barRoot.transform, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        var r = go.AddComponent<SpriteRenderer>();
        r.sprite = SpriteUtil.White();
        r.color = c;
        r.sortingOrder = order;
        return r;
    }

    void Update()
    {
        if (!GameManager.Instance.IsPlaying)
        {
            hop.moving = false;
            return;
        }

        // a cluck now and then (one chicken at a time, see the gap)
        clu -= Time.deltaTime;
        if (clu <= 0f)
        {
            clu = Random.Range(6f, 16f);
            Sfx.Play("chicken_cluck" + Random.Range(1, 4), 0.45f, 0.1f, 0f, 2.5f);
        }

        layTimer += Time.deltaTime;
        if (layTimer >= eggInterval)
        {
            layTimer = 0f;
            if (Egg.Count < Egg.MaxInPen) LayEgg();       // the pen holds only a few eggs
        }

        Wander();
        UpdateBar();
    }

    void Wander()
    {
        var pen = PenArea.Instance;
        if (pen == null) return;

        if (moving)
        {
            Vector2 pos = transform.position;
            Vector2 to = target - pos;
            float step = moveSpeed * Time.deltaTime;
            if (to.magnitude <= step)
            {
                transform.position = target;
                moving = false;
                idleTimer = Random.Range(0.6f, 2.2f);
                hop.moving = false;
            }
            else
            {
                transform.position = pen.Clamp(pos + to.normalized * step);
                if (Mathf.Abs(to.x) > 0.02f) sr.flipX = to.x < 0f; // sprite faces right
                hop.moving = true;
            }
        }
        else
        {
            hop.moving = false;
            idleTimer -= Time.deltaTime;
            if (idleTimer <= 0f)
            {
                Vector2 pos = transform.position;
                for (int i = 0; i < 6; i++)
                {
                    target = pen.RandomPoint();
                    if (Vector2.Distance(pos, target) > 0.8f) break;
                }
                moving = true;
            }
        }
    }

    void UpdateBar()
    {
        bool show = Hp < MaxHp;
        if (barRoot.activeSelf != show) barRoot.SetActive(show);
        if (!show) return;
        float f = MaxHp > 0 ? (float)Hp / MaxHp : 0f;
        barFill.localScale = new Vector3(1f * f, 0.12f, 1f);
        barFillSr.color = Color.Lerp(new Color(1f, 0.25f, 0.2f), new Color(0.3f, 0.9f, 0.3f), f);
    }

    float clu = 3f;

    void LayEgg()
    {
        var pen = PenArea.Instance;
        Vector2 p = (Vector2)transform.position + new Vector2(Random.Range(-0.5f, 0.5f), Random.Range(0.1f, 0.5f));
        if (pen != null)
        {
            p.x = Mathf.Clamp(p.x, pen.min.x, pen.max.x);
            p.y = Mathf.Clamp(p.y, pen.min.y, pen.max.y + 0.3f);
        }
        Instantiate(eggPrefab, p, Quaternion.identity);
        Sfx.Play("chicken_egg", 0.7f, 0.1f);
    }

    public void TakeDamage(int amount)
    {
        if (!Alive) return;
        Hp = Mathf.Max(0, Hp - amount);
        if (flash != null) flash.Flash();
        Effects.DamageHeart(transform.position + Vector3.up * 0.7f);
        Sfx.Play("chicken_cluck3", 1f, 0.05f, 0f, 0.25f);   // a scared, high cluck
        if (Hp == 0) Die();
    }

    void Die()
    {
        Alive = false;
        All.Remove(this);
        Sfx.Play("player_hurt");   // a chicken is lost
        Destroy(gameObject);
        if (All.Count == 0) GameManager.Instance.GameOver();
    }
}
