using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Shows a title picture (logo, "PAUSE", "SETTINGS") bigger than the x2 interface without uneven pixels.
/// The interface is drawn into the small pixel screen, where only whole scales (x2, x3) stay sharp, and x3 is too
/// wide for the logo. So the picture is drawn once more on the real-resolution screen canvas, where every art pixel
/// is a whole number of SCREEN pixels (e.g. x2.5 of the interface on a x4 phone = 10 screen pixels per art pixel).
/// The original image stays in the interface (it keeps its place, fades and on / off state) but is not drawn.
/// </summary>
[RequireComponent(typeof(Image))]
public class HiResTitle : MonoBehaviour
{
    [Tooltip("Size in interface pixels per art pixel (the normal interface is x2)")]
    public float artScale = 2.5f;
    [Tooltip("At most this part of the screen width")]
    public float maxWidth = 0.92f;

    Image source;
    RectTransform srcRt;
    Image mirror;
    RectTransform mirrorRt;
    Canvas srcCanvas;

    void Awake()
    {
        source = GetComponent<Image>();
        srcRt = source.rectTransform;
        srcCanvas = source.canvas;
    }

    void Start()
    {
#if UNITY_2023_1_OR_NEWER
        var fit = FindFirstObjectByType<CameraFit>();
#else
        var fit = FindObjectOfType<CameraFit>();
#endif
        if (fit == null || fit.screenImage == null) return;   // no screen canvas: keep the normal image

        var go = new GameObject(name + "_HiRes", typeof(RectTransform));
        go.transform.SetParent(fit.screenImage.canvas.transform, false);
        go.transform.SetAsLastSibling();
        mirrorRt = (RectTransform)go.transform;
        mirrorRt.anchorMin = mirrorRt.anchorMax = Vector2.zero;
        mirrorRt.pivot = Vector2.zero;
        mirror = go.AddComponent<Image>();
        mirror.sprite = source.sprite;
        mirror.raycastTarget = false;
        source.enabled = false;   // the interface copy is not drawn any more
    }

    void OnDestroy() { if (mirror != null) Destroy(mirror.gameObject); }
    void OnDisable() { if (mirror != null) mirror.enabled = false; }   // switched off together with the source

    // the alpha of all canvas groups above the source
    float Alpha()
    {
        float a = source.color.a;
        Transform t = transform;
        while (t != null)
        {
            var g = t.GetComponent<CanvasGroup>();
            if (g != null && g.enabled)
            {
                a *= g.alpha;
                if (g.ignoreParentGroups) break;
            }
            t = t.parent;
        }
        return a;
    }

    void LateUpdate()
    {
        if (mirror == null) return;
        bool show = gameObject.activeInHierarchy && srcCanvas != null && srcCanvas.isActiveAndEnabled;
        float a = show ? Alpha() : 0f;
        if (a <= 0.001f) { if (mirror.enabled) mirror.enabled = false; return; }
        if (!mirror.enabled) mirror.enabled = true;
        mirror.sprite = source.sprite;
        var c = source.color; c.a = a; mirror.color = c;

        // where the source is on the pixel screen -> real screen pixels
        Rect r = PixelFit.DisplayRect;
        float ppx = r.width / PixelFit.VirtualWidth;      // screen pixels per interface pixel
        Vector2 v = RectTransformUtility.WorldToScreenPoint(PixelFit.UICamera, srcRt.TransformPoint(srcRt.rect.center));
        Vector2 centre = new Vector2(r.x + v.x * ppx, r.y + v.y * r.height / PixelFit.VirtualHeight);

        // a whole number of screen pixels per art pixel
        Vector2 art = source.sprite.rect.size;
        float scaleNow = srcRt.lossyScale.x / Mathf.Max(0.0001f, srcCanvas.transform.lossyScale.x);   // pops / pulses of the source
        int px = Mathf.Max(1, Mathf.RoundToInt(artScale * ppx));
        int maxPx = Mathf.Max(1, Mathf.FloorToInt(maxWidth * r.width / art.x));
        px = Mathf.Min(px, maxPx);
        float w = art.x * px * scaleNow, h = art.y * px * scaleNow;
        mirrorRt.sizeDelta = new Vector2(w, h);
        mirrorRt.anchoredPosition = new Vector2(Mathf.Round(centre.x - w * 0.5f), Mathf.Round(centre.y - h * 0.5f));
    }
}
