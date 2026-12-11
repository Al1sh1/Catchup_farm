using UnityEngine;

/// <summary>Walkable area (feet position) inside the fence for the chickens.</summary>
public class PenArea : MonoBehaviour
{
    public static PenArea Instance { get; private set; }
    public Vector2 min = new Vector2(-1.4f, -5.2f);
    public Vector2 max = new Vector2(1.4f, -4.4f);

    void Awake() { Instance = this; }

    public Vector2 RandomPoint()
    {
        return new Vector2(Random.Range(min.x, max.x), Random.Range(min.y, max.y));
    }

    public Vector2 Clamp(Vector2 p)
    {
        return new Vector2(Mathf.Clamp(p.x, min.x, max.x), Mathf.Clamp(p.y, min.y, max.y));
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube((min + max) * 0.5f, max - min);
    }
}
