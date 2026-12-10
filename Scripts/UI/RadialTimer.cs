using UnityEngine;
using UnityEngine.UI;

/// <summary>World-space circle that shrinks (radial wipe) while a timer runs. Built at runtime.</summary>
public class RadialTimer : MonoBehaviour
{
    public Sprite icon;
    public float diameter = 1.6f;

    GameObject root;
    Image fill;

    Image MakeImage(string n, Sprite s, Color c, float inset)
    {
        var go = new GameObject(n, typeof(RectTransform));
        go.transform.SetParent(root.transform, false);
        var r = (RectTransform)go.transform;
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(inset, inset);
        r.offsetMax = new Vector2(-inset, -inset);
        var im = go.AddComponent<Image>();
        im.sprite = s;
        im.color = c;
        im.raycastTarget = false;
        return im;
    }

    void Awake()
    {
        root = new GameObject("RadialTimerCanvas", typeof(RectTransform));
        root.transform.SetParent(transform, false);
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 2700;
        var rt = (RectTransform)root.transform;
        rt.sizeDelta = new Vector2(100f, 100f);
        rt.localScale = Vector3.one * (diameter / 100f);

        MakeImage("Back", SpriteUtil.Disc(), new Color(0f, 0f, 0f, 0.6f), 0f);
        fill = MakeImage("Fill", SpriteUtil.Disc(), new Color(0.4f, 0.75f, 1f, 1f), 8f);
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Radial360;
        fill.fillOrigin = 2; // top
        fill.fillClockwise = true;
        fill.fillAmount = 1f;
        if (icon != null)
        {
            var ic = MakeImage("Icon", icon, Color.white, 26f);
            ic.preserveAspect = true;
        }
        root.SetActive(false);
    }

    public void SetVisible(bool v) { if (root != null) root.SetActive(v); }

    /// <summary>elapsed 0..1 -> circle shrinks from full to empty.</summary>
    public void SetProgress(float elapsed01) { fill.fillAmount = 1f - Mathf.Clamp01(elapsed01); }
}
