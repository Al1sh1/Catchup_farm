using UnityEngine;

/// <summary>
/// Sends bugs from the left / right edge while there are crops on the plots. All three kinds come mixed;
/// the higher the difficulty (time + waves, see EnemySpawner.Difficulty), the more often the bigger kinds come:
///   grey  (bug1): light and fragile - fast, 1 or 2 HP
///   brown (bug2): medium            - 2 or 4 HP
///   black (bug3): fat               - slow, 4 or 6 HP
/// The bite on the crop is the same for every kind.
/// </summary>
public class BugSpawner : MonoBehaviour
{
    public Sprite[] kinds;           // bug1 (grey), bug2 (brown), bug3 (black)
    public float firstDelay = 25f;
    public float minDelay = 18f, maxDelay = 32f;
    public int maxAlive = 3;
    public float edgeX = 9.6f;       // just outside the 18-unit wide map

    static readonly int[][] Hp = { new[] { 1, 2 }, new[] { 2, 4 }, new[] { 4, 6 } };
    static readonly float[] Speed = { 0.95f, 0.7f, 0.45f };

    float timer;

    void Start() { timer = firstDelay; }

    /// <summary>Chances (grey, brown, black) for the current power.</summary>
    static float[] Weights(int power)
    {
        if (power < 4) return new[] { 0.75f, 0.25f, 0f };
        if (power < 8) return new[] { 0.5f, 0.35f, 0.15f };
        if (power < 14) return new[] { 0.35f, 0.4f, 0.25f };
        return new[] { 0.25f, 0.4f, 0.35f };
    }

    void Update()
    {
        if (!GameManager.Instance.IsPlaying) return;
        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer = Random.Range(minDelay, maxDelay);
        if (Bug.All.Count >= maxAlive) return;

        // pick a plot with a crop: the bug comes in on its row
        Plot target = null;
        int n = 0;
        foreach (var p in Plot.Active)
            if (p.HasCrop && Random.Range(0, ++n) == 0) target = p;
        if (target == null) return;

        float[] w = Weights(EnemySpawner.Difficulty);
        float r = Random.value * (w[0] + w[1] + w[2]);
        int kind = r < w[0] ? 0 : (r < w[0] + w[1] ? 1 : 2);

        int hp = Hp[kind][Random.Range(0, 2)];
        bool fromLeft = target.transform.position.x < 0f ? Random.value < 0.75f : Random.value < 0.25f;
        float x = fromLeft ? -edgeX : edgeX;
        float y = target.transform.position.y + Random.Range(-0.2f, 0.2f);
        Bug.Spawn(kinds[Mathf.Min(kind, kinds.Length - 1)], hp, Speed[kind], new Vector2(x, y), -x);
    }
}
