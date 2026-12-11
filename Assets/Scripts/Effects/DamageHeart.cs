using UnityEngine;

/// <summary>One heart that pops out fast, flies in a short arc and disappears fast.</summary>
public class DamageHeart : MonoBehaviour
{
    public float life = 0.5f;
    public float baseScale = 1.5f;

    SpriteRenderer sr;
    Vector2 vel;
    float age;

    void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        vel = new Vector2(Random.Range(-2.2f, 2.2f), Random.Range(3.5f, 5f));
        transform.localScale = Vector3.zero;
    }

    void Update()
    {
        age += Time.deltaTime;
        float t = age / life;
        if (t >= 1f) { Destroy(gameObject); return; }

        vel.y -= 13f * Time.deltaTime;
        transform.position += (Vector3)(vel * Time.deltaTime);

        float s = t < 0.2f ? Mathf.SmoothStep(0f, 1.2f, t / 0.2f) : Mathf.Lerp(1.2f, 0.9f, (t - 0.2f) / 0.8f);
        transform.localScale = Vector3.one * baseScale * s;

        float a = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;
        sr.color = new Color(1f, 1f, 1f, a);
    }
}
