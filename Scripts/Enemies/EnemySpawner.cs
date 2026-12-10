using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Spawns animals out of the bushes at the top of the map, they walk down the two vertical roads.
/// Difficulty grows with TIME and WAVES only (buying upgrades never makes the animals stronger):
///   Difficulty = 1 per minute survived + 1 per wave.
/// Kinds: fox always, wolf from difficulty 5 (or wave 2), bear from wave 5.
/// Tiers are capped by the wave: tier 2 not before wave 3, tier 3 not before wave 5 (a gentle start).
/// Tiers: every animal has 3 looks (fox1 / fox2 / fox3 ...). Higher tier = more health, harder bites. At the start
/// everything is tier 1; the higher the difficulty, the more tier 2 / 3.
/// Leaves fly out of the bushes where an animal comes out.
/// Waves: every ~2 minutes "THEY'RE COMING!" is shown, a few seconds later many animals come at once;
/// when the last animal of the wave is gone: "THE ANIMALS RETREAT!".
/// </summary>
public class EnemySpawner : MonoBehaviour
{
    public static EnemySpawner Instance { get; private set; }

    /// <summary>Game difficulty: 1 per minute survived + 1 per wave (bugs use it too).</summary>
    public static int Difficulty
    {
        get
        {
            float minutes = GameManager.Instance != null ? GameManager.Instance.TimeAlive / 60f : 0f;
            int wave = Instance != null ? Instance.Wave : 0;
            return Mathf.FloorToInt(minutes) + wave;
        }
    }

    void Awake() { Instance = this; }

    public GameObject foxPrefab, wolfPrefab, bearPrefab;
    public Sprite[] foxTiers, wolfTiers, bearTiers;     // 3 each: tier 1, 2, 3
    // the four vertical roads: far left edge, the two inner roads, far right edge (map x 14, 104, 184, 274: the edge ones stay visible on 270 px wide screens)
    public float[] roadX = { -8.125f, -2.5f, 2.5f, 8.125f };
    public float spawnY = 6.4f;
    public float firstDelay = 6f;

    [Header("Waves")]
    public float firstWave = 150f;
    public float waveGapMin = 120f, waveGapMax = 160f;
    public float warnTime = 6f;                        // the message is shown this long before the wave
    public int waveBase = 3, wavePerWave = 2, waveMax = 14;
    public float waveSpawnGap = 0.45f;

    public int Wave { get; private set; }

    float timer, waveTimer, waveSpawnTimer;
    int toSpawn;
    bool announced, warnedMissing;
    bool waveActive;                 // a wave is on until all its animals are gone
    readonly List<Enemy> waveEnemies = new List<Enemy>();

    void Start()
    {
        timer = firstDelay;
        waveTimer = firstWave;
    }

    void Update()
    {
        if (!GameManager.Instance.IsPlaying) return;
        int power = Difficulty;
        bool gold = Wave >= 5;            // bears from wave 5

        // ----- waves -----
        waveTimer -= Time.deltaTime;
        if (!announced && waveTimer <= warnTime)
        {
            announced = true;
            WaveBanner.Show("THEY'RE COMING!", warnTime);
            Sfx.Play("wave_start");
        }
        if (waveTimer <= 0f)
        {
            Wave++;
            toSpawn = Mathf.Min(waveBase + wavePerWave * (Wave - 1), waveMax);
            waveSpawnTimer = 0f;
            waveTimer = Random.Range(waveGapMin, waveGapMax);
            announced = false;
            waveActive = true;
            waveEnemies.Clear();
        }
        if (waveActive && toSpawn == 0 && waveEnemies.TrueForAll(w => w == null))
        {
            waveActive = false;
            WaveBanner.Show("THE ANIMALS RETREAT!", 3f, new Color(0.45f, 1f, 0.45f));
            if (Fence.Instance != null) Fence.Instance.RepairFraction(0.5f);     // half of the damage comes back
        }
        if (toSpawn > 0)
        {
            waveSpawnTimer -= Time.deltaTime;
            if (waveSpawnTimer <= 0f)
            {
                waveSpawnTimer = waveSpawnGap;
                toSpawn--;
                var we = SpawnOne(power, gold, true);
                if (we != null) waveEnemies.Add(we);
            }
            return;   // no normal spawns during a wave
        }

        // ----- normal spawns -----
        timer -= Time.deltaTime;
        if (timer > 0f) return;
        float p = Mathf.Clamp01(power / 20f);
        timer = Random.Range(Mathf.Lerp(10f, 4f, p), Mathf.Lerp(19f, 8f, p));
        int maxAlive = Mathf.Clamp(2 + power / 6, 2, 5);
        if (Enemy.All.Count >= maxAlive) return;
        SpawnOne(power, gold, false);
    }

    Enemy SpawnOne(int power, bool gold, bool inWave)
    {
        EnemyKind kind = PickKind(power, gold);
        GameObject prefab = kind == EnemyKind.Fox ? foxPrefab : (kind == EnemyKind.Wolf ? wolfPrefab : bearPrefab);
        if (prefab == null)
        {
            if (!warnedMissing) { warnedMissing = true; Debug.LogError("Enemy prefabs are missing: run the menu 'Chicken Defense > Build Scene'."); }
            return null;
        }
        float x = roadX[Random.Range(0, roadX.Length)];
        float y = spawnY + (inWave ? Random.Range(0f, 0.6f) : 0f);
        var go = Instantiate(prefab, new Vector3(x + (inWave ? Random.Range(-0.3f, 0.3f) : 0f), y, 0f), Quaternion.identity);
        var e = go.GetComponent<Enemy>();
        e.routeX = x;
        Effects.Leaves(new Vector3(go.transform.position.x, spawnY + 0.4f, 0f));

        int tier = PickTier(power + (inWave && Wave > 3 ? 3 : 0));
        int maxTier = Wave >= 5 ? 2 : (Wave >= 3 ? 1 : 0);
        tier = Mathf.Min(tier, maxTier);
        Sprite[] looks = kind == EnemyKind.Fox ? foxTiers : (kind == EnemyKind.Wolf ? wolfTiers : bearTiers);
        e.SetTier(tier, looks != null && tier < looks.Length ? looks[tier] : null);
        return e;
    }

    EnemyKind PickKind(int power, bool goldFence)
    {
        float fox = 1f;
        float wolf = power >= 5 || Wave >= 2 ? 0.7f : 0f;
        float bear = goldFence ? 0.35f : 0f;
        float r = Random.value * (fox + wolf + bear);
        if (r < fox) return EnemyKind.Fox;
        if (r < fox + wolf) return EnemyKind.Wolf;
        return EnemyKind.Bear;
    }

    /// <summary>Tier by difficulty: easy at the start, more tier 2 / 3 later.</summary>
    static int PickTier(int difficulty)
    {
        float[] w;
        if (difficulty < 6) w = new[] { 1f, 0f, 0f };
        else if (difficulty < 12) w = new[] { 0.65f, 0.35f, 0f };
        else if (difficulty < 20) w = new[] { 0.4f, 0.4f, 0.2f };
        else w = new[] { 0.2f, 0.45f, 0.35f };
        float r = Random.value * (w[0] + w[1] + w[2]);
        return r < w[0] ? 0 : (r < w[0] + w[1] ? 1 : 2);
    }
}
