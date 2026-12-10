using UnityEngine;
using UnityEngine.UI;

/// <summary>One shared message line above the bottom panel.</summary>
public class Toast : MonoBehaviour
{
    public static Toast Instance { get; private set; }
    public Text text;
    float timer;

    void Awake() { Instance = this; }
    void Start() { text.color = new Color(1f, 1f, 1f, 0f); }

    public static void Show(string msg)
    {
        if (Instance == null) return;
        Instance.text.text = msg;
        Instance.timer = 1.4f;
        Instance.text.color = Color.white;
    }

    void Update()
    {
        if (timer <= 0f) return;
        timer -= Time.unscaledDeltaTime;
        text.color = new Color(1f, 1f, 1f, Mathf.Clamp01(timer / 0.4f));
    }
}
