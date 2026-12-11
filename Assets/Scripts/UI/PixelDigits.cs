using UnityEngine;

/// <summary>Tiny 3 x 5 pixel font for numbers drawn in the world (each cell = one art pixel, 1/16 unit).</summary>
public static class PixelDigits
{
    static readonly string[] Glyphs =
    {
        "111101101101111", "010110010010111", "111001111100111", "111001111001111", "101101111001001",
        "111100111001111", "111100111101111", "111001001001001", "111101111101111", "111101111001111",
        "000000111000000", "000010111010000",
    };

    /// <summary>Draws the number under 'parent' (old cells are removed). Top-left corner at (x, y) in pixels.</summary>
    public static void Draw(Transform parent, string text, int x, int y, Color color, int order)
    {
        for (int i = parent.childCount - 1; i >= 0; i--) Object.Destroy(parent.GetChild(i).gameObject);
        int cx = x;
        foreach (char ch in text)
        {
            int g = ch == '-' ? 10 : (ch == '+' ? 11 : ch - '0');
            if (g < 0 || g > 11) { cx += 2; continue; }
            for (int r = 0; r < 5; r++)
                for (int c = 0; c < 3; c++)
                {
                    if (Glyphs[g][r * 3 + c] != '1') continue;
                    var go = new GameObject("px");
                    go.transform.SetParent(parent, false);
                    go.transform.localPosition = new Vector3((cx + c) / 16f, (y - r - 0.5f) / 16f, 0f);
                    go.transform.localScale = new Vector3(1f / 16f, 1f / 16f, 1f);
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = SpriteUtil.White();
                    sr.color = color;
                    sr.sortingOrder = order;
                }
            cx += 4;
        }
    }
}
