using UnityEngine;

/// <summary>A cloud drifting sideways (negative speed = to the left) and wrapping around.</summary>
public class Cloud : MonoBehaviour
{
    public float speed = 0.4f;
    float halfWidth;

    void Start() { halfWidth = GetComponent<SpriteRenderer>().bounds.extents.x; }

    void Update()
    {
        Vector3 p = transform.position;
        p.x += speed * Time.deltaTime;
        float limit = 12.5f + halfWidth;
        if (speed > 0f && p.x > limit) p.x = -limit;
        else if (speed < 0f && p.x < -limit) p.x = limit;
        transform.position = p;
    }
}
