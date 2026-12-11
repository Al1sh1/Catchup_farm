using UnityEngine;

/// <summary>
/// The game is drawn into a small "virtual screen" with one texel per art pixel (world AND interface), then shown on
/// the real screen enlarged by a WHOLE number k: every art pixel is exactly k x k screen pixels, with no smoothing.
/// The virtual screen is about 288 px wide (the map: 18 tiles of 16 px). To get a whole number on any phone it may be
/// a little narrower (up to 16 px cut on each side), a little wider (up to 8 px of edge colour at each side), or
/// a little lower (up to 32 px of the top sky cut).
/// Only if no whole number fits, the picture is fitted exactly (fallback, slightly soft).
/// All pointer positions are converted to virtual-screen pixels (PointerInput does it): 1 canvas unit = 1 art pixel.
/// </summary>
public static class PixelFit
{
    public const float MapWidth = 288f;
    public const float MapHeight = 512f;
    public const float PPU = 16f;
    public const int MaxCrop = 16;      // art pixels that may be cut off at each side of the map
    public const int MaxBars = 8;       // art pixels beyond the map that may show at each side (edge colour)
    public const int MinHeight = 480;   // the top 32 px of sky may be cut (9:16 screens like 1080 x 1920 -> x4)

    static int cw = -1, ch = -1;
    static int vw, vh, k;
    static bool exact;

    static void Compute()
    {
        if (Screen.width == cw && Screen.height == ch) return;
        cw = Screen.width; ch = Screen.height;
        int W = Mathf.Max(1, cw), H = Mathf.Max(1, ch);

        exact = false;
        int bestDiff = int.MaxValue;
        int k0 = Mathf.Max(1, W / (int)MapWidth);
        for (int kk = k0; kk <= k0 + 1; kk++)
        {
            int w = W / kk, h = H / kk;
            if (h < MinHeight) continue;
            int diff = w - (int)MapWidth;
            bool ok = diff <= 0 ? -diff <= 2 * MaxCrop : diff <= 2 * MaxBars;
            if (!ok || Mathf.Abs(diff) >= bestDiff) continue;
            bestDiff = Mathf.Abs(diff);
            vw = w; vh = h; k = kk; exact = true;
        }
        if (exact) return;

        // fallback: fit the map exactly (enlarged by a whole number first, then a soft final fit)
        if ((float)H / W >= MapHeight / MapWidth) { vw = (int)MapWidth; vh = Mathf.RoundToInt(H * MapWidth / W); }
        else { vh = (int)MapHeight; vw = Mathf.RoundToInt(W * MapHeight / H); }
        k = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max((float)W / vw, (float)H / vh) - 0.01f));
    }

    /// <summary>On the shortest screens everything below map y 48 is visible (2 tiles of sky above the bushes).</summary>
    public const int SkyTop = 48;
    /// <summary>Taller screens first get up to 2 more tiles of sky...</summary>
    public const int MaxExtraSky = 32;
    /// <summary>...and the rest becomes a meadow between the road and the bottom panel (world_ground.png has 320 px of it).</summary>
    public const int MaxLift = 320;

    static int ExtraHeight { get { Compute(); return Mathf.Max(0, vh - ((int)MapHeight - SkyTop)); } }

    /// <summary>Extra sky above the bushes on taller screens (0..32 px).</summary>
    public static int ExtraSky { get { return Mathf.Min(MaxExtraSky, ExtraHeight); } }

    /// <summary>Art pixels of meadow between the road and the bottom panel (the map is lifted by this much; 0 on short screens).
    /// The bottom panel (shop / orders) always stays at the bottom of the screen with its normal size.</summary>
    public static int BottomLift { get { return Mathf.Clamp(ExtraHeight - ExtraSky, 0, MaxLift); } }

    public static int VirtualWidth { get { Compute(); return vw; } }
    public static int VirtualHeight { get { Compute(); return vh; } }
    /// <summary>Screen pixels per art pixel (the whole-number upscale).</summary>
    public static int Scale { get { Compute(); return k; } }
    /// <summary>True when the picture is shown at an exact whole-number scale (no smoothing at all).</summary>
    public static bool Exact { get { Compute(); return exact; } }

    /// <summary>Where the picture is shown on the real screen (pixels).</summary>
    public static Rect DisplayRect
    {
        get
        {
            Compute();
            if (!exact) return new Rect(0f, 0f, Screen.width, Screen.height);
            float w = vw * k, h = vh * k;
            return new Rect(Mathf.Floor((Screen.width - w) * 0.5f), Mathf.Floor((Screen.height - h) * 0.5f), w, h);
        }
    }

    /// <summary>Real screen pixels -> virtual-screen pixels.</summary>
    public static Vector2 ToVirtual(Vector2 p)
    {
        Rect r = DisplayRect;
        return new Vector2((p.x - r.x) * vw / r.width, (p.y - r.y) * vh / r.height);
    }

    static Camera ui;
    /// <summary>The camera that draws the interface (the main camera): pass it to RectangleContainsScreenPoint.</summary>
    public static Camera UICamera
    {
        get { if (ui == null) ui = Camera.main; return ui; }
    }

    /// <summary>Does a UI rect contain this pointer position (virtual-screen pixels)?</summary>
    public static bool Hit(RectTransform r, Vector2 virtualPos)
    {
        return RectTransformUtility.RectangleContainsScreenPoint(r, virtualPos, UICamera);
    }
}
