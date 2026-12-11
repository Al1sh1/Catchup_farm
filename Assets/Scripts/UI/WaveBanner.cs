using UnityEngine;
using UnityEngine.UI;

/// <summary>Big blinking message in the middle of the screen ("THEY'RE COMING!", "THE ANIMALS RETREAT!").</summary>
public class WaveBanner : MonoBehaviour
{
    static WaveBanner instance;
    public Text text;
    float left;
    Color color = new Color(1f, 0.35f, 0.25f);

    void Awake() { instance = this; text.text = ""; }

    public static void Show(string msg, float seconds) { Show(msg, seconds, new Color(1f, 0.35f, 0.25f)); }

    public static void Show(string msg, float seconds, Color c)
    {
        if (instance == null) { Toast.Show(msg); return; }
        instance.text.text = msg;
        instance.left = seconds;
        instance.color = c;
    }

    void Update()
    {
        if (left <= 0f) return;
        left -= Time.deltaTime;
        bool on = Mathf.Repeat(left, 0.6f) > 0.2f;           // blinks
        text.color = new Color(color.r, color.g, color.b, on ? 1f : 0.35f);
        if (left <= 0f) text.text = "";
    }
}
