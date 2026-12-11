using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Backpack: the button under the pause button opens a panel (backpackui, art x2) with 6 slots:
///   water | weapon (current weapon, a heart and its damage)
///   eggs  | wheat
///   corn  | tomatoes
/// Every slot shows how many the player carries and the backpack's capacity ("12/40").
/// Tap the button again, or anywhere outside the panel, to close it. The game goes on while it is open.
/// Opening is animated: the panel grows out of the backpack button with a small spring and fades in;
/// closing shrinks it back into the button (positions stay on whole pixels).
/// </summary>
public class BackpackUI : MonoBehaviour
{
    public RectTransform buttonRect;
    public GameObject panel;
    public RectTransform panelRect;
    public Image weaponIcon;
    public Text weaponDamage;
    public Text[] counts;             // water, egg, wheat, corn, tomato
    public Sprite[] weaponIcons;      // weapon1..7

    static readonly ItemType[] Kinds = { ItemType.Water, ItemType.Egg, ItemType.Wheat, ItemType.Corn, ItemType.Tomato };

    public float openTime = 0.28f, closeTime = 0.16f;

    bool isOpen;
    float t;                 // 0 = closed, 1 = open
    float buttonPulse;
    Vector2 home;            // where the open panel stands
    CanvasGroup group;

    public bool IsOpen { get { return isOpen; } }
    int shownWeapon = -1;

    void Start()
    {
        home = panelRect.anchoredPosition;
        group = panel.GetComponent<CanvasGroup>();
        if (group == null) group = panel.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        panel.SetActive(false);
    }

    void SetOpen(bool o)
    {
        if (o == isOpen) return;
        isOpen = o;
        buttonPulse = 1f;
        Sfx.Play(o ? "ui_open_backpack" : "ui_close_backpack");
        if (o) { panel.SetActive(true); Refresh(); }
    }

    // spring ease: overshoots a little (1.08) and settles on 1
    static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        float u = x - 1f;
        return 1f + c3 * u * u * u + c1 * u * u;
    }

    void Animate(float dt)
    {
        t = Mathf.MoveTowards(t, isOpen ? 1f : 0f, dt / (isOpen ? openTime : closeTime));
        if (!isOpen && t <= 0f) { if (panel.activeSelf) panel.SetActive(false); }
        else
        {
            float e = isOpen ? EaseOutBack(t) : t * t;          // open: spring, close: quick shrink
            // grow out of the backpack button: centre moves from the button to its place
            Vector3 btnWorld = buttonRect.TransformPoint(buttonRect.rect.center);
            Vector2 btnLocal = ((RectTransform)panelRect.parent).InverseTransformPoint(btnWorld);
            Vector2 from = btnLocal + (Vector2)(panelRect.anchoredPosition - (Vector2)panelRect.localPosition);
            Vector2 p = Vector2.LerpUnclamped(from, home, e);
            panelRect.anchoredPosition = new Vector2(Mathf.Round(p.x), Mathf.Round(p.y));
            float sc = Mathf.LerpUnclamped(0.25f, 1f, e);
            panelRect.localScale = new Vector3(sc, sc, 1f);
            group.alpha = Mathf.Clamp01(t * 2.5f);
            if (isOpen && t >= 1f) { panelRect.anchoredPosition = home; panelRect.localScale = Vector3.one; }
        }

        buttonPulse = Mathf.MoveTowards(buttonPulse, 0f, dt / 0.35f);
        buttonRect.localScale = Vector3.one * ButtonFx.Scale(buttonPulse);
    }

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;
        Animate(Time.unscaledDeltaTime);
        if (!gm.IsPlaying) { if (IsOpen && gm.IsGameOver) SetOpen(false); return; }

        if (IsOpen) Refresh();

        Vector2 p;
        // a press while the panel is open belongs to the backpack (the player must not walk)
        if (IsOpen && PointerInput.PressedThisFrame(out p) && PlayerController.Instance != null)
            PlayerController.Instance.BlockDrag();

        if (!PointerInput.TryTap(out p)) return;
        if (PixelFit.Hit(buttonRect, p))
        {
            PointerInput.Consume();
            SetOpen(!IsOpen);
            return;
        }
        if (IsOpen)
        {
            PointerInput.Consume();
            if (!PixelFit.Hit(panelRect, p)) SetOpen(false);   // tap outside closes it
        }
    }

    void Refresh()
    {
        var inv = Inventory.Instance;
        for (int i = 0; i < Kinds.Length && i < counts.Length; i++)
        {
            int cap = Inventory.Capacity(Kinds[i]);
            int n = inv.Get(Kinds[i]);
            string t = cap > 0 ? n + "/" + cap : n.ToString();
            if (counts[i].text != t) counts[i].text = t;
            counts[i].color = cap > 0 && n >= cap ? new Color(1f, 0.45f, 0.35f) : Color.white;   // full = red
        }

        var up = Upgrades.Instance;
        if (up == null) return;
        if (up.weaponLevel != shownWeapon)
        {
            shownWeapon = up.weaponLevel;
            var s = weaponIcons[Mathf.Min(up.weaponLevel, weaponIcons.Length - 1)];
            weaponIcon.sprite = s;
            weaponIcon.rectTransform.sizeDelta = s.rect.size * 2f;
            weaponDamage.text = up.Damage.ToString();
        }
    }
}
