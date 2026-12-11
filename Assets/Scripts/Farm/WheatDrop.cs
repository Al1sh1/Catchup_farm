using UnityEngine;

/// <summary>
/// Item drop (harvest, coin, ...): jumps out (arc + small bounce), lies on the ground for a moment,
/// then flies to the player and adds +amount to the inventory.
/// </summary>
public class WheatDrop : MonoBehaviour
{
    public static void Spawn(Sprite s, Vector3 from, ItemType type, int amount, float scale = 1f)
    {
        var go = new GameObject("Drop_" + type);
        go.transform.position = from;
        go.transform.localScale = Vector3.one * scale;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s;
        sr.sortingOrder = 2500;
        var d = go.AddComponent<WheatDrop>();
        d.Init(from, type, amount);
    }

    ItemType type;
    int amount;
    Vector3 start, land, land2;
    int phase;
    float t, waitT, speed = 6f;

    void Init(Vector3 from, ItemType itemType, int itemAmount)
    {
        type = itemType;
        amount = itemAmount;
        start = from;
        land = from + new Vector3(Random.Range(-1.3f, 1.3f), Random.Range(-1.0f, -0.4f), 0f);
        land2 = land + new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(-0.2f, 0f), 0f);
    }

    void Update()
    {
        if (!GameManager.Instance.IsPlaying) return;
        float dt = Time.deltaTime;

        switch (phase)
        {
            case 0: // big jump
                t += dt / 0.5f;
                float a = Mathf.Min(t, 1f);
                transform.position = Vector3.Lerp(start, land, a) + Vector3.up * (1.6f * 4f * a * (1f - a));
                transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(a * Mathf.PI) * 25f);
                if (t >= 1f) { phase = 1; t = 0f; }
                break;

            case 1: // small bounce
                t += dt / 0.25f;
                float b = Mathf.Min(t, 1f);
                transform.position = Vector3.Lerp(land, land2, b) + Vector3.up * (0.45f * 4f * b * (1f - b));
                transform.rotation = Quaternion.identity;
                if (t >= 1f) { phase = 2; t = 0f; }
                break;

            case 2: // wait for the player
                waitT += dt;
                var p = PlayerController.Instance;
                if (p != null && waitT > 0.15f &&
                    Vector2.Distance(p.transform.position, transform.position) < 3.2f)
                    phase = 3;
                break;

            case 3: // fly to the player (accelerating) and collect
                var pl = PlayerController.Instance;
                if (pl == null) return;
                Vector3 target = pl.transform.position + Vector3.up * 0.8f;
                speed += 36f * dt;
                transform.position = Vector3.MoveTowards(transform.position, target, speed * dt);
                if (Vector3.Distance(transform.position, target) < 0.35f)
                {
                    Inventory.Instance.Add(type, amount);
                    if (type == ItemType.Coin) Sfx.Play("farm_coin", 0.6f, 0.08f, 0f, 0.08f);
                    else Sfx.Play("farm_pickup", 0.9f, 0.1f);
                    Destroy(gameObject);
                }
                break;
        }
    }
}
