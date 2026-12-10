using UnityEngine;

/// <summary>
/// The bottom panel picture (under the shop / order slots) is glued to the bottom of the screen: on tall phones the
/// map is lifted and a meadow fills the space between the road and the panel, the panel itself keeps its size.
/// </summary>
public class BottomPanel : MonoBehaviour
{
    float halfH;

    void Start()
    {
        var sr = GetComponent<SpriteRenderer>();
        halfH = sr != null && sr.sprite != null ? sr.sprite.bounds.extents.y : 3f;
    }

    void LateUpdate()
    {
        var cam = Camera.main;
        if (cam == null) return;
        // the screen bottom is on the pixel grid (CameraFit), so the panel stays on it too
        float bottom = cam.transform.position.y - cam.orthographicSize;
        bottom = Mathf.Round(bottom * PixelFit.PPU) / PixelFit.PPU;
        var p = transform.position;
        p.y = bottom + halfH;
        transform.position = p;
    }
}
