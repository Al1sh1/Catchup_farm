using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Virtual stick (like in mobile games). When the finger touches the screen, a semi-transparent base
/// (controller1) appears under the finger and STAYS there; the ring (controller2) in the middle follows the finger,
/// limited to the edge of the base.
/// Sizes are whole multiples of the art (base 32 px x3, ring 16 px x3). It only shows what PlayerController reads (no input logic here).
/// </summary>
public class Joystick : MonoBehaviour
{
    public Canvas canvas;
    public RectTransform baseRect, knobRect;
    public Image baseImage, knobImage;
    public float alpha = 0.55f;

    float shown;

    void Start() { SetAlpha(0f); }

    void Update()
    {
        var pc = PlayerController.Instance;
        bool on = pc != null && pc.StickVisible && GameManager.Instance.IsPlaying;
        shown = Mathf.MoveTowards(shown, on ? 1f : 0f, Time.unscaledDeltaTime * 10f);
        SetAlpha(shown);
        if (!on && shown <= 0f) return;
        if (pc == null) return;

        float k = 1f;   // canvas unit = virtual pixel = pointer unit
        baseRect.anchoredPosition = pc.StickCenter / k;
        knobRect.anchoredPosition = pc.StickKnob / k;
    }

    void SetAlpha(float a)
    {
        baseImage.color = new Color(1f, 1f, 1f, alpha * a);
        knobImage.color = new Color(1f, 1f, 1f, Mathf.Min(1f, alpha * 1.4f) * a);
    }
}
