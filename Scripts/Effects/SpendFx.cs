using UnityEngine;

/// <summary>
/// Money feedback: a coin (or egg) appears in the player, slowly floats up over the head with "-5" next to it and
/// fades away - the player sees that the money was spent. Gains float up as "+12".
/// </summary>
public class SpendFx : MonoBehaviour
{
    float t;
    SpriteRenderer[] parts;
    Color[] baseColors;
    Vector3 start;
    public float life = 1.1f;
    public float rise = 1.1f;

    public static void Spawn(Vector3 from, Sprite icon, string text, Color textColor)
    {
        var go = new GameObject("MoneyFx");
        go.transform.position = from;
        int order = 3200;
        if (icon != null)
        {
            var ic = new GameObject("Icon");
            ic.transform.SetParent(go.transform, false);
            var sr = ic.AddComponent<SpriteRenderer>();
            sr.sprite = icon;
            sr.sortingOrder = order;
        }
        var digits = new GameObject("Text").transform;
        digits.SetParent(go.transform, false);
        int x = icon != null ? Mathf.CeilToInt(icon.rect.width * 0.5f) + 1 : -text.Length * 2;
        PixelDigits.Draw(digits, text, x, 2, textColor, order + 1);
        go.AddComponent<SpendFx>();
    }

    void Start()
    {
        start = transform.position;
        parts = GetComponentsInChildren<SpriteRenderer>();
        baseColors = new Color[parts.Length];
        for (int i = 0; i < parts.Length; i++) baseColors[i] = parts[i].color;
    }

    void Update()
    {
        t += Time.unscaledDeltaTime;
        float k = Mathf.Clamp01(t / life);
        float ease = 1f - (1f - k) * (1f - k);
        // whole art pixels, so the coin never looks smeared
        transform.position = start + new Vector3(0f, Mathf.Round(ease * rise * 16f) / 16f, 0f);
        float a = k < 0.5f ? 1f : 1f - (k - 0.5f) / 0.5f;
        for (int i = 0; i < parts.Length; i++)
        {
            var c = baseColors[i];
            c.a *= a;
            parts[i].color = c;
        }
        if (k >= 1f) Destroy(gameObject);
    }
}
