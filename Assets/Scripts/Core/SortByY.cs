using UnityEngine;

/// <summary>Characters lower on the screen are drawn in front.</summary>
public class SortByY : MonoBehaviour
{
    SpriteRenderer sr;
    void Awake() { sr = SpriteUtil.Visual(transform); }
    void LateUpdate() { sr.sortingOrder = SpriteUtil.OrderFromY(transform.position.y); }
}
