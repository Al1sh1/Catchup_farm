using System;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class OrderSlotUI
{
    public RectTransform rect;
    public Image bg;
    public Image icon;
    public Text count;
    [NonSerialized] public float pulse, flash;
    [NonSerialized] public bool open;
    [NonSerialized] public float x;
}

/// <summary>
/// Order panel at the bottom of the screen (same place as the shop). It slides up when a truck is
/// parked and the player is next to it (with 2-3 trucks: the nearest one; walking to another truck shows its order). Tap a slot to put one item into it, tap "send" to deliver.
/// </summary>
public class OrderUI : MonoBehaviour
{
    public static OrderUI Instance { get; private set; }

    public OrderSlotUI[] slots;
    public RectTransform sendRect;
    public Image sendImage;
    public Text totalText;

    public Sprite blueSlot, redSlot;
    public Sprite sendNormal, sendHover, sendFail;
    public Sprite tomatoIcon, wheatIcon, eggIcon, cornIcon;

    public float openRange = 1.6f;     // only right next to the truck (not from the pen)
    public float closeRange = 2.2f;
    public float easeRate = 9f;
    public float stagger = 0.07f;
    // canvas units = art pixels (288 x 512 design)
    public float shownY = 90f;
    public float hiddenY = -70f;
    public float sendShownY = 22f;
    public float sendHiddenY = -60f;
    public int iconScale = 2;

    bool open;
    float changeTime;
    TruckManager truck;       // the truck whose order is shown
    float sendX;
    float sendPulse, sendFlash;
    bool sendOpen;

    public bool WantsOpen { get { return open; } }

    void Awake() { Instance = this; }

    void Start()
    {
        sendX = sendRect.anchoredPosition.x;
        foreach (var s in slots) { s.x = s.rect.anchoredPosition.x; s.rect.anchoredPosition = new Vector2(s.x, hiddenY - LiftWithMap.Offset); }
        sendRect.anchoredPosition = new Vector2(sendX, sendHiddenY);
    }

    Sprite IconOf(OrderItem i)
    {
        switch (i)
        {
            case OrderItem.Tomato: return tomatoIcon;
            case OrderItem.Corn: return cornIcon;
            case OrderItem.Egg: return eggIcon;
            default: return wheatIcon;
        }
    }

    void Update()
    {
        var fleet = TruckFleet.Instance;
        var player = PlayerController.Instance;
        float dt = Time.deltaTime;

        bool want = false;
        if (fleet != null && player != null && GameManager.Instance.IsPlaying)
        {
            Vector2 pp = player.transform.position;
            // keep the shown truck while the player stays near it, otherwise take the nearest parked one
            TruckManager near = null;
            if (open && truck != null && truck.Parked && truck.Slots != null
                && Vector2.Distance(pp, truck.DockPoint) < closeRange) near = truck;
            if (near == null) near = fleet.NearestParked(pp, openRange);
            want = near != null;
            if (want && ShopUI.Instance != null && ShopUI.Instance.WantsOpen) want = false;
            if (want && near != truck)
            {
                // another truck: its slots slide in again
                truck = near;
                foreach (var s in slots) { s.open = false; s.rect.anchoredPosition = new Vector2(s.rect.anchoredPosition.x, hiddenY - LiftWithMap.Offset); }
                open = false;
            }
        }
        if (want != open) { open = want; changeTime = Time.time; }
        if (truck != null && truck.Slots == null) truck = null;

        int n = (truck != null && truck.Slots != null) ? truck.Slots.Length : 0;
        float[] xs = n == 2 ? new float[] { -36f, 36f } : (n == 3 ? new float[] { -72f, 0f, 72f } : new float[] { -99f, -33f, 33f, 99f });

        float k = 1f - Mathf.Exp(-easeRate * Mathf.Min(dt, 0.05f));
        for (int i = 0; i < slots.Length; i++)
        {
            var s = slots[i];
            bool used = i < n;
            if (s.rect.gameObject.activeSelf != used) s.rect.gameObject.SetActive(used);
            if (!used) continue;

            var data = truck.Slots[i];
            s.x = xs[i];
            s.bg.sprite = data.required ? redSlot : blueSlot;
            var ic = IconOf(data.item);
            if (s.icon.sprite != ic)
            {
                s.icon.sprite = ic;
                s.icon.rectTransform.sizeDelta = ic.rect.size * iconScale;   // whole-number multiple of the art
            }
            s.count.text = data.filled + "/" + data.need;
            s.count.color = data.Complete ? new Color(0.5f, 1f, 0.5f) : Color.white;

            if (s.open != open && Time.time - changeTime >= i * stagger) s.open = open;
            float ty = s.open ? shownY : hiddenY - LiftWithMap.Offset;
            Vector2 p = s.rect.anchoredPosition;
            p.x = s.x;
            p.y = Mathf.Lerp(p.y, ty, k);
            if (Mathf.Abs(p.y - ty) < 0.5f) p.y = ty;
            s.rect.anchoredPosition = p;

            s.pulse = Mathf.MoveTowards(s.pulse, 0f, dt / 0.35f);
            s.flash *= Mathf.Exp(-6f * dt);
            s.rect.localScale = Vector3.one * ButtonFx.Scale(s.pulse);
            s.bg.color = Color.Lerp(Color.white, new Color(1f, 0.5f, 0.5f), s.flash);
        }

        // send button
        if (sendOpen != open && Time.time - changeTime >= n * stagger) sendOpen = open;
        float sty = sendOpen ? sendShownY : sendHiddenY;
        Vector2 sp = sendRect.anchoredPosition;
        sp.y = Mathf.Lerp(sp.y, sty, k);
        if (Mathf.Abs(sp.y - sty) < 0.5f) sp.y = sty;
        sendRect.anchoredPosition = sp;

        sendPulse = Mathf.MoveTowards(sendPulse, 0f, dt / 0.35f);
        sendFlash *= Mathf.Exp(-6f * dt);
        sendRect.localScale = Vector3.one * ButtonFx.Scale(sendPulse);

        bool can = truck != null && truck.CanSend;   // (truck may be null: nothing to show)
        Vector2 hv;
        bool hover = PointerInput.HoverPosition(out hv) && PixelFit.Hit(sendRect, hv);
        sendImage.sprite = !can ? sendFail : (hover && open ? sendHover : sendNormal);
        sendImage.color = Color.Lerp(Color.white, new Color(1f, 0.6f, 0.6f), sendFlash);
        totalText.text = (truck != null && truck.Slots != null) ? "+" + truck.Payout : "";

        HandleTap(truck);
    }

    void HandleTap(TruckManager truck)
    {
        if (!open || truck == null || truck.Slots == null || !GameManager.Instance.IsPlaying) return;
        Vector2 sp;
        if (!PointerInput.TryTap(out sp)) return;

        for (int i = 0; i < slots.Length; i++)
        {
            var s = slots[i];
            if (!s.rect.gameObject.activeSelf || !s.open || s.rect.anchoredPosition.y < shownY - 40f) continue;
            if (!PixelFit.Hit(s.rect, sp)) continue;
            PointerInput.Consume();
            if (truck.Slots[i].Complete) { s.pulse = 0.3f; return; }
            if (truck.TryFill(i)) { s.pulse = 1f; Sfx.Play("farm_pickup", 0.8f, 0.08f); }
            else
            {
                s.flash = 1f;
                Sfx.Play("ui_error");
                Toast.Show("You have no " + truck.Slots[i].item.ToString().ToLower());
            }
            return;
        }

        if (sendOpen && PixelFit.Hit(sendRect, sp))
        {
            PointerInput.Consume();
            if (truck.Send()) { sendPulse = 1f; Sfx.Play("order_ok"); }
            else
            {
                sendFlash = 1f;
                Sfx.Play("order_fail");
                Toast.Show(truck.RequiredDone ? "Put something in first" : "Fill the red orders first");
            }
        }
    }
}
