using UnityEngine;

/// <summary>
/// Press feedback for UI buttons. 'pulse' starts at 1 on a tap and decays to 0 (exp).
/// The button first squeezes in (pressed), then springs out a bit bigger and settles back: it feels like a press.
/// </summary>
public static class ButtonFx
{
    public static float Scale(float pulse)
    {
        if (pulse <= 0.001f) return 1f;
        float t = 1f - pulse;                       // 0 -> 1 over the animation
        if (t < 0.18f) return 1f - 0.12f * (t / 0.18f);          // squeeze: 1 -> 0.88
        float u = (t - 0.18f) / 0.82f;                            // spring: 0.88 -> 1.12 -> 1
        return 1f + Mathf.Sin(u * Mathf.PI * 1.5f) * 0.14f * (1f - u) - 0.12f * Mathf.Pow(1f - u, 6f);
    }
}
