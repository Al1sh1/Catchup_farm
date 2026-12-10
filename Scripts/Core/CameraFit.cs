using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Pixel-perfect output. The main camera draws the world and the interface into a small render texture with one
/// texel per art pixel (see PixelFit). On the screen it is shown enlarged by a whole number with point filtering:
/// every art pixel is an exact square, nothing is smoothed or distorted.
/// (Fallback for odd screens: whole-number point upscale first, then a soft fit to the screen.)
/// The map (288 x 512 px, world x -9..9, y -16..16): 2 tiles of sky above the bushes on short screens; on taller
/// screens up to 2 more tiles of sky, then the map is lifted and a meadow shows between the road and the bottom
/// panel, which stays at the bottom of the screen (see PixelFit.BottomLift, BottomPanel.cs).
/// </summary>
[RequireComponent(typeof(Camera))]
public class CameraFit : MonoBehaviour
{
    public float mapBottom = -16f;
    public RawImage screenImage;     // image on the "Screen" canvas that shows the picture

    Camera cam;
    RenderTexture low, high;
    int lowW, lowH, sw, sh;

    void Awake() { cam = GetComponent<Camera>(); }

    void LateUpdate()
    {
        int vw = PixelFit.VirtualWidth, vh = PixelFit.VirtualHeight;
        if (low == null || vw != lowW || vh != lowH || Screen.width != sw || Screen.height != sh) Rebuild(vw, vh);

        float size = vh / (2f * PixelFit.PPU);
        cam.orthographicSize = size;
        // tall screens: up to 4 tiles of sky, then the map is lifted (a meadow under the road, the panel stays at the bottom)
        float bottom = mapBottom - PixelFit.BottomLift / PixelFit.PPU;
        transform.position = new Vector3(0f, bottom + size, -10f);

        if (high != null) Graphics.Blit(low, high);   // fallback only
    }

    void Rebuild(int vw, int vh)
    {
        Release();
        lowW = vw; lowH = vh; sw = Screen.width; sh = Screen.height;

        low = new RenderTexture(vw, vh, 16, RenderTextureFormat.ARGB32);
        low.filterMode = FilterMode.Point;
        low.name = "PixelScreen";
        low.Create();
        cam.targetTexture = low;
        if (screenImage == null) return;

        var rt = screenImage.rectTransform;
        if (PixelFit.Exact)
        {
            // exact whole-number scale: the image is exactly vw*k x vh*k screen pixels, centred
            Rect r = PixelFit.DisplayRect;
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = Vector2.zero;
            rt.anchoredPosition = new Vector2(r.x, r.y);
            rt.sizeDelta = new Vector2(r.width, r.height);
            screenImage.texture = low;
        }
        else
        {
            int k = PixelFit.Scale;
            high = new RenderTexture(vw * k, vh * k, 0, RenderTextureFormat.ARGB32);
            high.filterMode = FilterMode.Bilinear;
            high.name = "PixelScreenX" + k;
            high.Create();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            screenImage.texture = high;
        }
    }

    void Release()
    {
        if (cam != null && cam.targetTexture == low) cam.targetTexture = null;
        if (low != null) { low.Release(); Destroy(low); low = null; }
        if (high != null) { high.Release(); Destroy(high); high = null; }
    }

    void OnDestroy() { Release(); }
}
