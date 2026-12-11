using System.Collections.Generic;
using UnityEngine;

/// <summary>Chicken doll: animals go for it first and waste time on it. 7 HP.</summary>
public class Doll : MonoBehaviour
{
    public static readonly List<Doll> All = new List<Doll>();

    public int hp = 7;
    public int maxHp = 7;
    public int spotIndex = -1;
    public bool Alive { get { return hp > 0; } }

    SpriteRenderer sr;
    Color baseColor;
    float flashT;
    Transform barFill;
    GameObject barRoot;

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        baseColor = sr.color;

        barRoot = new GameObject("HpBar");
        barRoot.transform.SetParent(transform, false);
        barRoot.transform.localPosition = new Vector3(0f, 1.35f, 0f);
        barRoot.transform.localScale = Vector3.one / transform.localScale.x;
        Part("Back", new Color(0f, 0f, 0f, 0.8f), new Vector3(-0.55f, 0f, 0f), new Vector3(1.1f, 0.2f, 1f), 3100);
        var f = Part("Fill", new Color(0.3f, 0.9f, 0.3f), new Vector3(-0.5f, 0f, 0f), new Vector3(1f, 0.12f, 1f), 3101);
        barFill = f.transform;
    }

    SpriteRenderer Part(string n, Color c, Vector3 pos, Vector3 scale, int order)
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
        if (flashT > 0f)
        {
            flashT -= Time.deltaTime;
            sr.color = flashT > 0f ? new Color(1f, 0.35f, 0.35f) : baseColor;
        }
        barRoot.SetActive(hp < maxHp);
        barFill.localScale = new Vector3(Mathf.Clamp01((float)hp / maxHp), 0.12f, 1f);
    }

    public void TakeDamage(int amount)
    {
        if (!Alive) return;
        hp -= amount;
        flashT = 0.12f;
        Effects.DamageHeart(transform.position + Vector3.up * 1.4f);
        Sfx.Play("doll_pop", 0.5f, 0.15f, 0f, 0.3f);
        if (hp <= 0)
        {
            TrapSpots.Free(spotIndex);
            Destroy(gameObject);
        }
    }
}
