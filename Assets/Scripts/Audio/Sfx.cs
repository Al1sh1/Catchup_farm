using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Sounds and music. Clips are loaded by name from Resources/Audio (SFX: "sfx_" + name, Music: "music_" + name),
/// so no scene wiring is needed:  Sfx.Play("ui_click");  Sfx.Play("chicken_cluck1", 0.5f, 0.1f);
/// - a pool of audio sources: every sound can have its own pitch / volume / delay;
/// - the same sound is not started again within minGap seconds (a wave of 10 foxes is one yelp, not ten);
/// - volume levels come from Settings (0..10, PlayerPrefs "sound" and "music").
/// Music: Sfx.Music("morning_in_the_garden") crossfades to that track (loops); Sfx.GameMusic() alternates the two tracks.
/// </summary>
public class Sfx : MonoBehaviour
{
    static Sfx inst;
    static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    static readonly Dictionary<string, float> lastPlay = new Dictionary<string, float>();

    const int PoolSize = 16;
    const float DefaultGap = 0.06f;

    AudioSource[] pool;
    int next;
    AudioSource musicA, musicB;    // two sources for crossfades
    bool aActive = true;
    float musicFade = 1f;
    string musicName;
    bool gameMusic;                // alternate the two gameplay tracks
    int gameTrack;

    public static float SoundVolume = 0.8f;   // 0..1 (Settings)
    static float musicVolume = 0.5f;
    public static float MusicVolume
    {
        get { return musicVolume; }
        set { musicVolume = Mathf.Clamp01(value); }
    }

    static Sfx Inst
    {
        get
        {
            if (inst == null)
            {
                var go = new GameObject("Audio");
                DontDestroyOnLoad(go);
                inst = go.AddComponent<Sfx>();
            }
            return inst;
        }
    }

    void Awake()
    {
        inst = this;
        SoundVolume = PlayerPrefs.GetInt("sound", 8) / 10f;
        MusicVolume = PlayerPrefs.GetInt("music", 5) / 10f;
        pool = new AudioSource[PoolSize];
        for (int i = 0; i < PoolSize; i++)
        {
            pool[i] = gameObject.AddComponent<AudioSource>();
            pool[i].playOnAwake = false;
        }
        musicA = gameObject.AddComponent<AudioSource>();
        musicB = gameObject.AddComponent<AudioSource>();
        foreach (var m in new[] { musicA, musicB }) { m.playOnAwake = false; m.loop = true; m.volume = 0f; }
    }

    static AudioClip Clip(string path)
    {
        AudioClip c;
        if (!clips.TryGetValue(path, out c))
        {
            c = Resources.Load<AudioClip>(path);
            clips[path] = c;   // also remembers "missing" (null): no warning spam
            if (c == null) Debug.LogWarning("Sound not found: Resources/" + path);
        }
        return c;
    }

    /// <summary>Play a sound. pitchVar = random pitch +-, minGap = do not restart the same sound sooner than this.</summary>
    public static void Play(string name, float volume = 1f, float pitchVar = 0f, float delay = 0f, float minGap = DefaultGap)
    {
        if (SoundVolume <= 0f || volume <= 0f) return;
        float now = Time.unscaledTime;
        float last;
        if (lastPlay.TryGetValue(name, out last) && now - last < minGap) return;
        lastPlay[name] = now + delay;

        var clip = Clip("Audio/SFX/sfx_" + name);
        if (clip == null) return;
        var s = Inst.FreeSource();
        s.clip = clip;
        s.volume = volume * SoundVolume;
        s.pitch = pitchVar > 0f ? Random.Range(1f - pitchVar, 1f + pitchVar) : 1f;
        if (delay > 0f) s.PlayDelayed(delay); else s.Play();
    }

    /// <summary>Keep a sound quiet for a moment (e.g. the shop's "buy" sound already covers "coins spent").</summary>
    public static void Block(string name, float seconds = 0.15f)
    {
        lastPlay[name] = Time.unscaledTime + seconds;
    }

    AudioSource FreeSource()
    {
        for (int i = 0; i < PoolSize; i++)
        {
            var s = pool[(next + i) % PoolSize];
            if (!s.isPlaying) { next = (next + i + 1) % PoolSize; return s; }
        }
        var r = pool[next];             // all busy: take the oldest
        next = (next + 1) % PoolSize;
        return r;
    }

    // ---------- music ----------
    /// <summary>Crossfade to a music track (looped).</summary>
    public static void Music(string name)
    {
        var i = Inst;
        i.gameMusic = false;
        i.StartTrack(name, true);
    }

    /// <summary>Gameplay music: the two tracks one after the other.</summary>
    public static void GameMusic()
    {
        var i = Inst;
        if (i.gameMusic) return;
        i.gameMusic = true;
        i.gameTrack = 0;
        i.StartTrack(GameTracks[0], false);
    }

    static readonly string[] GameTracks = { "seeds_and_sunshine", "morning_in_the_garden" };

    void StartTrack(string name, bool loop)
    {
        if (name == musicName && Current.isPlaying) { Current.loop = loop; return; }
        var clip = Clip("Audio/Music/music_" + name);
        if (clip == null) return;
        musicName = name;
        aActive = !aActive;
        var s = Current;
        s.clip = clip;
        s.loop = loop;
        s.volume = 0f;
        s.Play();
        musicFade = 0f;
    }

    AudioSource Current { get { return aActive ? musicA : musicB; } }
    AudioSource Other { get { return aActive ? musicB : musicA; } }

    void Update()
    {
        musicFade = Mathf.MoveTowards(musicFade, 1f, Time.unscaledDeltaTime / 1.2f);
        Current.volume = musicFade * musicVolume;
        Other.volume = (1f - musicFade) * musicVolume;
        if (musicFade >= 1f && Other.isPlaying) Other.Stop();

        // gameplay: when one track ends, the other starts
        if (gameMusic && musicFade >= 1f && !Current.loop && !Current.isPlaying && Current.clip != null)
        {
            gameTrack = (gameTrack + 1) % GameTracks.Length;
            musicName = null;
            StartTrack(GameTracks[gameTrack], false);
        }
    }

    /// <summary>Make sure the audio object exists (and loads the volume levels).</summary>
    public static void Init() { Inst.enabled = true; }
}
