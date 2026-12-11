using UnityEngine;

/// <summary>
/// Parent of the bottom interface (shop, order panel, page dots, messages). The bottom panel now always stays at the
/// bottom of the screen (tall phones get a meadow above it, see PixelFit.BottomLift), so the offset is 0; kept as one
/// place to move the bottom interface if the layout changes again.
/// </summary>
public class LiftWithMap : MonoBehaviour
{
    RectTransform rt;

    /// <summary>How far the bottom interface is lifted; hidden (slid-down) panels go this much lower to stay off screen.</summary>
    /// The bottom panel now always stays at the bottom of the screen (taller screens get a meadow above it), so: 0.
    public static float Offset { get { return 0f; } }

    void Awake() { rt = (RectTransform)transform; }

    void LateUpdate()
    {
        float y = Offset;
        if (rt.anchoredPosition.y != y) rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, y);
    }
}
