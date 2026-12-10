using UnityEngine;

/// <summary>Helpers that work on both old and new Unity versions.</summary>
public static class PhysicsCompat
{
    public static void SetVelocity(Rigidbody2D rb, Vector2 v)
    {
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = v;
#else
        rb.velocity = v;
#endif
    }
}

/// <summary>Mouse + touch input that works with both the old and the new Input System.
/// All positions are in virtual-screen pixels (see PixelFit), the same units as the canvases.</summary>
public static class PointerInput
{
    static int consumedFrame = -1;

    /// <summary>The press of this frame was used by some UI / world object: nobody else may use it.</summary>
    public static void Consume()
    {
        consumedFrame = Time.frameCount;
        if (PlayerController.Instance != null) PlayerController.Instance.BlockDrag();
    }

    /// <summary>True on the frame a press started, unless somebody already consumed it.</summary>
    public static bool TryTap(out Vector2 pos)
    {
        if (consumedFrame == Time.frameCount) { pos = default; return false; }
        return PressedThisFrame(out pos);
    }

    /// <summary>Position of the mouse (always) or of the finger (while touching). Used for button hover.</summary>
    public static bool HoverPosition(out Vector2 pos)
    {
#if ENABLE_INPUT_SYSTEM
        var ts = UnityEngine.InputSystem.Touchscreen.current;
        if (ts != null && ts.primaryTouch.press.isPressed)
        {
            pos = PixelFit.ToVirtual(ts.primaryTouch.position.ReadValue());
            return true;
        }
        var m = UnityEngine.InputSystem.Mouse.current;
        if (m != null)
        {
            pos = PixelFit.ToVirtual(m.position.ReadValue());
            return true;
        }
        pos = default;
        return false;
#else
        if (Input.touchCount > 0)
        {
            pos = PixelFit.ToVirtual(Input.GetTouch(0).position);
            return true;
        }
        pos = PixelFit.ToVirtual(Input.mousePosition);
        return true;
#endif
    }

    /// <summary>True only on the frame the press started.</summary>
    public static bool PressedThisFrame(out Vector2 pos)
    {
#if ENABLE_INPUT_SYSTEM
        var ts = UnityEngine.InputSystem.Touchscreen.current;
        if (ts != null && ts.primaryTouch.press.wasPressedThisFrame)
        {
            pos = PixelFit.ToVirtual(ts.primaryTouch.position.ReadValue());
            return true;
        }
        var m = UnityEngine.InputSystem.Mouse.current;
        if (m != null && m.leftButton.wasPressedThisFrame)
        {
            pos = PixelFit.ToVirtual(m.position.ReadValue());
            return true;
        }
        pos = default;
        return false;
#else
        if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
        {
            pos = PixelFit.ToVirtual(Input.GetTouch(0).position);
            return true;
        }
        if (Input.GetMouseButtonDown(0))
        {
            pos = PixelFit.ToVirtual(Input.mousePosition);
            return true;
        }
        pos = default;
        return false;
#endif
    }

    /// <summary>True only on the frame the press ended (position = where it ended).</summary>
    public static bool ReleasedThisFrame(out Vector2 pos)
    {
#if ENABLE_INPUT_SYSTEM
        var ts = UnityEngine.InputSystem.Touchscreen.current;
        if (ts != null && ts.primaryTouch.press.wasReleasedThisFrame)
        {
            pos = PixelFit.ToVirtual(ts.primaryTouch.position.ReadValue());
            return true;
        }
        var m = UnityEngine.InputSystem.Mouse.current;
        if (m != null && m.leftButton.wasReleasedThisFrame)
        {
            pos = PixelFit.ToVirtual(m.position.ReadValue());
            return true;
        }
        pos = default;
        return false;
#else
        if (Input.touchCount > 0)
        {
            var t = Input.GetTouch(0);
            if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) { pos = PixelFit.ToVirtual(t.position); return true; }
        }
        if (Input.GetMouseButtonUp(0))
        {
            pos = PixelFit.ToVirtual(Input.mousePosition);
            return true;
        }
        pos = default;
        return false;
#endif
    }

    /// <summary>True while the button / finger is held.</summary>
    public static bool TryGetPosition(out Vector2 pos)
    {
#if ENABLE_INPUT_SYSTEM
        var ts = UnityEngine.InputSystem.Touchscreen.current;
        if (ts != null && ts.primaryTouch.press.isPressed)
        {
            pos = PixelFit.ToVirtual(ts.primaryTouch.position.ReadValue());
            return true;
        }
        var m = UnityEngine.InputSystem.Mouse.current;
        if (m != null && m.leftButton.isPressed)
        {
            pos = PixelFit.ToVirtual(m.position.ReadValue());
            return true;
        }
        pos = default;
        return false;
#else
        if (Input.touchCount > 0)
        {
            pos = PixelFit.ToVirtual(Input.GetTouch(0).position);
            return true;
        }
        if (Input.GetMouseButton(0))
        {
            pos = PixelFit.ToVirtual(Input.mousePosition);
            return true;
        }
        pos = default;
        return false;
#endif
    }

    public static Vector3 ToWorld(Vector2 screenPos)
    {
        var cam = Camera.main;
        return cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -cam.transform.position.z));
    }
}

public static class SpriteUtil
{
    /// <summary>The main sprite of a character: child named "Visual" (so extra child sprites like HP bars are ignored).</summary>
    public static SpriteRenderer Visual(Transform t)
    {
        var v = t.Find("Visual");
        if (v != null)
        {
            var r = v.GetComponent<SpriteRenderer>();
            if (r != null) return r;
        }
        return t.GetComponentInChildren<SpriteRenderer>();
    }

    static Sprite white;

    /// <summary>1x1 white sprite, 1 unit wide, pivot on the left edge (for simple bars).</summary>
    public static Sprite White()
    {
        if (white != null) return white;
        var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        tex.filterMode = FilterMode.Point;
        white = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0f, 0.5f), 1f);
        return white;
    }

    static Sprite disc;

    /// <summary>Round white sprite (1 unit wide), centered pivot.</summary>
    public static Sprite Disc()
    {
        if (disc != null) return disc;
        int n = 40;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        float r = n / 2f;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = x + 0.5f - r, dy = y + 0.5f - r;
                tex.SetPixel(x, y, dx * dx + dy * dy <= r * r ? Color.white : Color.clear);
            }
        tex.Apply();
        disc = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
        return disc;
    }

    /// <summary>Sorting order from the feet (bottom) y position: lower on the screen = in front.</summary>
    public static int OrderFromY(float footY) { return Mathf.RoundToInt(1000f - footY * 10f); }
}
