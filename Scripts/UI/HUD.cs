using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// In-game HUD: coins (top right), pause button (top left), debug counters (will be removed later),
/// pause button (opens the main menu in "pause" mode), wave + time (top middle) and the game over screen with the
/// results of the run: wave reached, time survived, all coins earned, and the best run (saved).
/// </summary>
public class HUD : MonoBehaviour
{
    public Text coinText;
    public Text[] counterTexts;
    public RectTransform[] counterRects;
    public int[] counterKinds;               // ItemType value, or -1 = chicken count
    public RectTransform pauseRect;
    public GameObject gameOverPanel;
    public Text gameOverText;
    public Text waveText;

    int[] last;
    float[] pulse;
    int lastCoins = -1;
    float coinPulse;
    float shownAt;
    int lastSec = -1, lastWave = -1;

    void Start()
    {
        last = new int[counterTexts.Length];
        pulse = new float[counterTexts.Length];
        for (int i = 0; i < last.Length; i++) last[i] = -1;
        gameOverPanel.SetActive(false);
    }

    int ValueOf(int kind)
    {
        if (kind < 0) return Chicken.All.Count;
        return Inventory.Instance.Get((ItemType)kind);
    }

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null || Inventory.Instance == null) return;

        // coins
        int coins = Inventory.Instance.Get(ItemType.Coin);
        if (coins != lastCoins)
        {
            if (lastCoins >= 0) coinPulse = 1f;
            lastCoins = coins;
            coinText.text = coins.ToString();
        }
        coinPulse = Mathf.MoveTowards(coinPulse, 0f, Time.unscaledDeltaTime * 3f);
        coinText.transform.localScale = Vector3.one * (1f + 0.25f * coinPulse);

        // debug counters (only in debug mode; the backpack shows the items in a normal game)
        bool dbg = Inventory.DebugMode;
        for (int i = 0; i < counterTexts.Length; i++)
        {
            if (counterTexts[i].gameObject.activeSelf != dbg)
            {
                counterTexts[i].gameObject.SetActive(dbg);
                if (counterRects != null && i < counterRects.Length) counterRects[i].gameObject.SetActive(dbg);
            }
            if (!dbg) continue;
            int v = ValueOf(counterKinds[i]);
            if (v != last[i])
            {
                if (last[i] >= 0) pulse[i] = 1f;
                last[i] = v;
                counterTexts[i].text = "x" + v;
            }
            pulse[i] = Mathf.MoveTowards(pulse[i], 0f, Time.unscaledDeltaTime * 3f);
            counterTexts[i].transform.localScale = Vector3.one * (1f + 0.3f * pulse[i]);
        }

        // wave + time survived
        int sec = Mathf.FloorToInt(gm.TimeAlive);
        int wave = EnemySpawner.Instance != null ? EnemySpawner.Instance.Wave : 0;
        if (waveText != null && (sec != lastSec || wave != lastWave))
        {
            lastSec = sec; lastWave = wave;
            waveText.text = "WAVE " + wave + "   " + Clock(sec);
        }

        HandleTaps(gm);

        if (gm.IsGameOver)
        {
            if (!gameOverPanel.activeSelf) { gameOverPanel.SetActive(true); shownAt = Time.unscaledTime; ShowResults(gm); }
            Vector2 p;
            if (Time.unscaledTime - shownAt > 0.8f && PointerInput.PressedThisFrame(out p)) gm.Restart();
        }
    }

    static string Clock(int sec) { return (sec / 60).ToString("00") + ":" + (sec % 60).ToString("00"); }

    // results of this run + the best run (kept between games)
    void ShowResults(GameManager gm)
    {
        if (gameOverText == null) return;
        int wave = EnemySpawner.Instance != null ? EnemySpawner.Instance.Wave : 0;
        int sec = Mathf.FloorToInt(gm.TimeAlive);
        int coins = Inventory.Instance.TotalCoinsEarned;

        int bestWave = PlayerPrefs.GetInt("best_wave", 0);
        int bestSec = PlayerPrefs.GetInt("best_time", 0);
        int bestCoins = PlayerPrefs.GetInt("best_coins", 0);
        bool record = sec > bestSec;
        if (wave > bestWave) PlayerPrefs.SetInt("best_wave", bestWave = wave);
        if (sec > bestSec) PlayerPrefs.SetInt("best_time", bestSec = sec);
        if (coins > bestCoins) PlayerPrefs.SetInt("best_coins", bestCoins = coins);
        PlayerPrefs.Save();

        gameOverText.text = "GAME OVER\n\n" +
                            "Wave: " + wave + "\n" +
                            "Time: " + Clock(sec) + "\n" +
                            "Coins earned: " + coins + "\n\n" +
                            (record ? "NEW RECORD!\n" : "") +
                            "Best: wave " + bestWave + ", " + Clock(bestSec) + "\n\n" +
                            "Tap to restart";
    }

    void HandleTaps(GameManager gm)
    {
        if (gm.State != GameState.Playing || gm.Paused) return;   // while paused the menu takes the taps
        Vector2 sp;
        if (!PointerInput.TryTap(out sp)) return;
        if (PixelFit.Hit(pauseRect, sp))
        {
            PointerInput.Consume();
            Sfx.Play("ui_click");
            if (MenuUI.Instance != null) MenuUI.Instance.ShowPause();
        }
    }
}
