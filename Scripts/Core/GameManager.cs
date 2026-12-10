using UnityEngine;
using UnityEngine.SceneManagement;

public enum GameState { Menu, Playing, GameOver }

/// <summary>Singleton: global game state (menu / playing / game over) and pause.</summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    /// <summary>After "restart" we skip the main menu.</summary>
    public static bool SkipMenu;

    public GameState State { get; private set; } = GameState.Menu;
    public bool Paused { get; private set; }

    /// <summary>True only while the game really runs (not in menu, not paused, not game over).</summary>
    public bool IsPlaying { get { return State == GameState.Playing && !Paused; } }
    public bool IsGameOver { get { return State == GameState.GameOver; } }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        Time.timeScale = 1f;

        // phones run at 30 fps unless told otherwise: use the screen's own refresh rate (60 / 90 / 120)
        QualitySettings.vSyncCount = 0;
#if UNITY_2022_2_OR_NEWER
        int hz = Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value);
#else
        int hz = Screen.currentResolution.refreshRate;
#endif
        Application.targetFrameRate = hz >= 30 ? hz : 60;
    }

    /// <summary>Seconds the player has survived (only counts while the game really runs).</summary>
    public float TimeAlive { get; private set; }

    void Update() { if (IsPlaying) TimeAlive += Time.deltaTime; }

    public void StartGame() { State = GameState.Playing; }

    public void GameOver() { State = GameState.GameOver; }

    public void SetPaused(bool p)
    {
        if (State != GameState.Playing) return;
        Paused = p;
        Time.timeScale = p ? 0f : 1f;
    }

    /// <summary>Back to the main menu (the "Exit" button in the pause menu): the game starts over from the menu.</summary>
    public void ToMainMenu()
    {
        SkipMenu = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void Restart()
    {
        SkipMenu = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
