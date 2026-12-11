using UnityEngine;

/// <summary>Rectangle (feet position) where the player may walk = only the "place" part of the map.</summary>
public class WalkArea : MonoBehaviour
{
    public static WalkArea Instance { get; private set; }
    public Vector2 min = new Vector2(-8.5f, -9.5f);
    public Vector2 max = new Vector2(8.5f, 6.0f);

    void Awake() { Instance = this; }

    public Vector2 Clamp(Vector2 p)
    {
        return new Vector2(Mathf.Clamp(p.x, min.x, max.x), Mathf.Clamp(p.y, min.y, max.y));
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube((min + max) * 0.5f, max - min);
    }
}
