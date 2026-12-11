using UnityEngine;

/// <summary>A turret shot (stone / bolt / bullet): flies to its target animal and hurts it when it arrives.</summary>
public class Projectile : MonoBehaviour
{
    Enemy target;
    int damage;
    float speed;
    Vector3 lastTargetPos;

    public static void Fire(Vector3 from, Enemy target, int damage, float speed, Color color, int wPx, int hPx)
    {
        var go = new GameObject("Shot");
        go.transform.position = from;
        go.transform.localScale = new Vector3(wPx / 16f, hPx / 16f, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = SpriteUtil.White();
        sr.color = color;
        sr.sortingOrder = 2450;
        var p = go.AddComponent<Projectile>();
        p.target = target;
        p.damage = damage;
        p.speed = speed;
        p.lastTargetPos = target.transform.position + Vector3.up * 0.5f;
    }

    void Update()
    {
        if (!GameManager.Instance.IsPlaying) return;
        if (target != null) lastTargetPos = target.transform.position + Vector3.up * 0.5f;
        transform.position = Vector3.MoveTowards(transform.position, lastTargetPos, speed * Time.deltaTime);
        if (Vector3.Distance(transform.position, lastTargetPos) > 0.05f) return;
        if (target != null) target.TakeDamage(damage);
        Destroy(gameObject);
    }
}
