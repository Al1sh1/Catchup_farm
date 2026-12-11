using UnityEngine;

/// <summary>One small pixel particle (a leaf, a bit of dust): flies out, falls, fades. Size in whole art pixels.</summary>
public class Bit : MonoBehaviour
{
    Vector2 vel;
    float life, t;
    SpriteRenderer sr;
    Color c;

    public static void Burst(Vector3 pos, Color[] colors, int count, float spread, float up, int order)
    {
        for (int i = 0; i < count; i++)
        {
            var go = new GameObject("Bit");
            go.transform.position = pos + new Vector3(Random.Range(-spread, spread), Random.Range(-0.1f, 0.3f), 0f);
            int px = Random.value < 0.6f ? 1 : 2;
            go.transform.localScale = new Vector3(px / 16f, px / 16f, 1f);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = SpriteUtil.White();
            r.color = colors[Random.Range(0, colors.Length)];
            r.sortingOrder = order;
            var b = go.AddComponent<Bit>();
            b.vel = new Vector2(Random.Range(-1.6f, 1.6f), Random.Range(up * 0.5f, up));
            b.life = Random.Range(0.5f, 0.95f);
        }
    }

    void Start() { sr = GetComponent<SpriteRenderer>(); c = sr.color; }

    void Update()
    {
        t += Time.deltaTime;
        vel.y -= 7f * Time.deltaTime;
        vel.x *= 1f - 2f * Time.deltaTime;               // leaves drift and slow down
        transform.position += (Vector3)(vel * Time.deltaTime);
        float a = t < life * 0.6f ? 1f : 1f - (t - life * 0.6f) / (life * 0.4f);
        sr.color = new Color(c.r, c.g, c.b, c.a * Mathf.Clamp01(a));
        if (t >= life) Destroy(gameObject);
    }
}
