using UnityEngine;

/// <summary>Expanding orange blast circle (mine explosion).</summary>
public class Blast : MonoBehaviour
{
    public float radius = 2f;
    float t;
    SpriteRenderer sr;

    void Start() { sr = GetComponent<SpriteRenderer>(); }

    void Update()
    {
        t += Time.deltaTime / 0.35f;
        if (t >= 1f) { Destroy(gameObject); return; }
        float e = 1f - (1f - t) * (1f - t);
        transform.localScale = Vector3.one * radius * 2f * e;
        sr.color = Color.Lerp(new Color(1f, 0.95f, 0.5f, 0.9f), new Color(1f, 0.35f, 0.1f, 0f), t);
    }
}
