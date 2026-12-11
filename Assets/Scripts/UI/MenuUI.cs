using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Main menu (Play / Settings / Exit) and the settings page. Buttons change their look when the cursor
/// (or a finger) touches them. "Play": the buttons slowly fade out, the dark menu background brightens
/// to the normal game look, then the game starts.
/// Settings: character choice, music and sound levels (0..10, Sfx.cs).
/// The pause button of the HUD opens the same menu (ShowPause); settings are kept, "Play" continues the game.
/// This component lives on its own always-active object, the menu canvas is switched on and off.
/// Every change fades smoothly: the menu fades in / out (pause and continue), main buttons and settings cross-fade.
/// </summary>
public class MenuUI : MonoBehaviour
{
    public static MenuUI Instance { get; private set; }

    public CanvasGroup menuGroup;      // everything of the menu
    public CanvasGroup mainGroup;      // the three buttons
    public GameObject settingsPanel;   // settings page
    public CanvasGroup gameGroup;      // HUD, shop, ... (hidden during the menu)

    // main buttons
    public RectTransform playRect, settingsRect, exitRect;
    public Image playImg, settingsImg, exitImg;
    public Sprite play1, play2, setting1, setting2, exit1, exit2;

    // settings page
    public RectTransform backRect, musicMinus, musicPlus, soundMinus, soundPlus, manRect, womanRect;
    public Text musicText, soundText;
    public RectTransform selectedFrame;
    public GameObject logo, pauseTitle;
    public RectTransform debugRect;        // "DEBUG: ON / OFF" at the top of the main menu
    public Text debugText;
    public Image debugBack;    // title above the buttons: the logo in the main menu, "PAUSE" in the pause menu

    public Color dimColor = new Color(0.03f, 0.06f, 0.2f, 0.65f);
    public float fadeButtons = 1.2f;
    public float brighten = 2.0f;
    public float menuFade = 0.3f;      // pause menu in / out
    public float pageFade = 0.18f;     // main buttons <-> settings

    class Btn
    {
        public RectTransform rect;
        public Image img;
        public Sprite normal, hover;
        public Action click;
        public Func<bool> active;
        public float scale = 1f;
    }

    enum M { Main, Settings, Starting, Opening, Closing, Done }
    M mode = M.Main;
    readonly List<Btn> btns = new List<Btn>();
    Btn pressed;
    float startT;
    bool paused;                       // menu opened from the pause button
    float fadeT;                       // time in Opening / Closing
    float mainTarget = 1f, setTarget;  // cross-fade targets (main buttons, settings page)
    CanvasGroup setGroup;

    int music, sound;
    SpriteRenderer dim;                // dark tint over the whole world (created at start)

    void Awake() { Instance = this; }

    void Start()
    {
        // dark tint over the whole world (a 1x1 white sprite stretched over the map)
        var dimGo = new GameObject("MenuDim");
        dimGo.transform.position = new Vector3(-20f, 0f, 0f);
        dimGo.transform.localScale = new Vector3(40f, 80f, 1f);
        dim = dimGo.AddComponent<SpriteRenderer>();
        dim.sprite = SpriteUtil.White();
        dim.sortingOrder = 5000;
        dim.color = new Color(dimColor.r, dimColor.g, dimColor.b, 0f);

        music = PlayerPrefs.GetInt("music", 5);
        sound = PlayerPrefs.GetInt("sound", 8);
        AudioListener.volume = 1f;
        Sfx.Init();
        if (GameManager.SkipMenu) Sfx.GameMusic(); else Sfx.Music("morning_in_the_garden");

        Func<bool> inMain = () => mode == M.Main;
        Func<bool> inSet = () => mode == M.Settings;

        btns.Add(new Btn { rect = playRect, img = playImg, normal = play1, hover = play2, click = StartGame, active = inMain });
        btns.Add(new Btn { rect = settingsRect, img = settingsImg, normal = setting1, hover = setting2, click = OpenSettings, active = inMain });
        btns.Add(new Btn { rect = exitRect, img = exitImg, normal = exit1, hover = exit2, click = Quit, active = inMain });
        if (debugRect != null)
            btns.Add(new Btn { rect = debugRect, img = null, click = ToggleDebug, active = () => mode == M.Main && !paused });

        btns.Add(new Btn { rect = backRect, click = CloseSettings, active = inSet });
        btns.Add(new Btn { rect = musicMinus, click = () => { music = Mathf.Max(0, music - 1); Save(); }, active = inSet });
        btns.Add(new Btn { rect = musicPlus, click = () => { music = Mathf.Min(10, music + 1); Save(); }, active = inSet });
        btns.Add(new Btn { rect = soundMinus, click = () => { sound = Mathf.Max(0, sound - 1); Save(); }, active = inSet });
        btns.Add(new Btn { rect = soundPlus, click = () => { sound = Mathf.Min(10, sound + 1); Save(); }, active = inSet });
        btns.Add(new Btn { rect = manRect, click = () => SetSkin(0), active = inSet });
        btns.Add(new Btn { rect = womanRect, click = () => SetSkin(1), active = inSet });

        setGroup = settingsPanel.GetComponent<CanvasGroup>();
        if (setGroup == null) setGroup = settingsPanel.AddComponent<CanvasGroup>();
        setGroup.alpha = 0f;
        settingsPanel.SetActive(false);
        Save();
        ShowSkinFrame();

        if (GameManager.SkipMenu)
        {
            GameManager.SkipMenu = false;
            FinishStart();
        }
        else
        {
            gameGroup.alpha = 0f;
            BeginOpening();               // the menu fades in when the game starts
        }
    }

    // ---------- actions ----------
    void Save()
    {
        PlayerPrefs.SetInt("music", music);
        PlayerPrefs.SetInt("sound", sound);
        Sfx.SoundVolume = sound / 10f;
        Sfx.MusicVolume = music / 10f;
        musicText.text = music.ToString();
        soundText.text = sound.ToString();
    }

    void SetSkin(int i)
    {
        PlayerPrefs.SetInt("player_skin", i);
        if (PlayerController.Instance != null) PlayerController.Instance.ApplySkin(i);
        ShowSkinFrame();
    }

    void ShowSkinFrame()
    {
        int i = PlayerPrefs.GetInt("player_skin", 0);
        var target = i == 0 ? manRect : womanRect;
        selectedFrame.position = target.position;
    }

    void OpenSettings()
    {
        mode = M.Settings;
        mainTarget = 0f; setTarget = 1f;     // cross-fade, see UpdatePages
        settingsPanel.SetActive(true);
        ShowSkinFrame();
    }

    void CloseSettings()
    {
        mode = M.Main;
        mainTarget = 1f; setTarget = 0f;
        mainGroup.gameObject.SetActive(true);
    }

    void UpdatePages(float dt)
    {
        mainGroup.alpha = Mathf.MoveTowards(mainGroup.alpha, mainTarget, dt / pageFade);
        setGroup.alpha = Mathf.MoveTowards(setGroup.alpha, setTarget, dt / pageFade);
        if (mainTarget == 0f && mainGroup.alpha <= 0f && mainGroup.gameObject.activeSelf) mainGroup.gameObject.SetActive(false);
        if (setTarget == 0f && setGroup.alpha <= 0f && settingsPanel.activeSelf) settingsPanel.SetActive(false);
    }

    // menu fades in (game start or pause)
    void BeginOpening()
    {
        mode = M.Opening;
        fadeT = 0f;
        pressed = null;
        menuGroup.gameObject.SetActive(true);
        menuGroup.alpha = 0f;
        settingsPanel.SetActive(false);
        setGroup.alpha = 0f; setTarget = 0f;
        mainGroup.gameObject.SetActive(true);
        mainGroup.alpha = 1f; mainTarget = 1f;
        if (logo != null) logo.SetActive(!paused);
        if (debugRect != null) debugRect.gameObject.SetActive(!paused);   // the mode is chosen only before a game
        ShowDebug();
        if (pauseTitle != null) pauseTitle.SetActive(paused);
    }

    static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

    void StartGame()
    {
        if (paused) { ResumeGame(); return; }
        mode = M.Starting;
        startT = 0f;
        Sfx.GameMusic();
    }

    /// <summary>Pause button: show the main menu again (nothing is reset).</summary>
    public void ShowPause()
    {
        var gm = GameManager.Instance;
        if (gm == null || gm.State != GameState.Playing || gm.Paused) return;
        gm.SetPaused(true);
        paused = true;
        BeginOpening();
    }

    // "Play" in the pause menu: the menu fades out, then the game goes on
    void ResumeGame()
    {
        paused = false;
        mode = M.Closing;
        fadeT = 0f;
        pressed = null;
    }

    // debug mode: 999 coins + debug counters; normal game: 0 coins
    void ToggleDebug()
    {
        Inventory.DebugMode = !Inventory.DebugMode;
        if (Inventory.Instance != null) Inventory.Instance.ApplyMode();
        ShowDebug();
    }

    void ShowDebug()
    {
        if (debugText == null) return;
        bool on = Inventory.DebugMode;
        debugText.text = on ? "DEBUG: ON" : "DEBUG: OFF";
        if (debugBack != null) debugBack.color = on ? new Color(0.75f, 0.3f, 0.2f, 0.85f) : new Color(0.1f, 0.1f, 0.15f, 0.7f);
    }

    // "Exit": in the pause menu it goes back to the main menu; in the main menu it closes the game
    void Quit()
    {
        if (paused) { GameManager.Instance.ToMainMenu(); return; }
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void FinishStart()
    {
        mode = M.Done;
        menuGroup.gameObject.SetActive(false);
        dim.color = new Color(dimColor.r, dimColor.g, dimColor.b, 0f);
        gameGroup.alpha = 1f;
        GameManager.Instance.StartGame();
    }

    // ---------- update ----------
    Btn At(Vector2 p)
    {
        foreach (var b in btns)
            if (b.active() && PixelFit.Hit(b.rect, p)) return b;
        return null;
    }

    void Update()
    {
        if (mode == M.Done) return;
        float udt = Time.unscaledDeltaTime;

        if (mode == M.Opening || mode == M.Closing)
        {
            fadeT += udt;
            float e = Ease(fadeT / menuFade);
            float shown = mode == M.Opening ? e : 1f - e;
            menuGroup.alpha = shown;
            dim.color = new Color(dimColor.r, dimColor.g, dimColor.b, dimColor.a * shown);
            if (paused || mode == M.Closing) gameGroup.alpha = 1f - shown;
            if (fadeT < menuFade) return;
            if (mode == M.Opening) { mode = M.Main; return; }
            // closing finished: hide the menu, the game goes on
            mode = M.Done;
            menuGroup.alpha = 1f;
            menuGroup.gameObject.SetActive(false);
            gameGroup.alpha = 1f;
            GameManager.Instance.SetPaused(false);
            return;
        }
        UpdatePages(udt);

        if (mode == M.Starting)
        {
            startT += Time.unscaledDeltaTime;
            mainGroup.alpha = Mathf.Clamp01(1f - startT / fadeButtons);
            float b = Mathf.Clamp01((startT - 0.2f) / brighten);
            b = b * b * (3f - 2f * b);
            dim.color = new Color(dimColor.r, dimColor.g, dimColor.b, dimColor.a * (1f - b));
            gameGroup.alpha = Mathf.Clamp01((startT - brighten * 0.6f) / (brighten * 0.5f));
            if (startT >= brighten + 0.4f) FinishStart();
            return;
        }

        // hover / touch look
        Vector2 hp;
        Btn hovered = PointerInput.HoverPosition(out hp) ? At(hp) : null;
        foreach (var b in btns)
        {
            if (!b.active()) continue;
            bool h = b == hovered;
            if (b.img != null && b.hover != null) b.img.sprite = h ? b.hover : b.normal;
            float target = 1f;           // hover = the sprite changes (no scaling: pixels stay square)
            b.scale = Mathf.Lerp(b.scale, target, 1f - Mathf.Exp(-16f * Time.unscaledDeltaTime));
            b.rect.localScale = Vector3.one * b.scale;
        }

        // click = press and release on the same button
        Vector2 p;
        if (PointerInput.PressedThisFrame(out p)) pressed = At(p);
        if (PointerInput.ReleasedThisFrame(out p))
        {
            var rel = At(p);
            if (pressed != null && rel == pressed)
            {
                Sfx.Play(pressed.rect == backRect ? "ui_back" : "ui_click");
                pressed.click();
            }
            pressed = null;
        }
    }
}
