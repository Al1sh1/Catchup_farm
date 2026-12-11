using UnityEngine;

/// <summary>Cartoon "hopping" walk: bounce + squash + tilt on the Visual child while moving.</summary>
public class HopAnimator : MonoBehaviour
{
    public Transform visual;
    public float hopHeight = 0.3f;
    public float hopSpeed = 11f;
    public float tiltDegrees = 6f;
    public float squash = 0.12f;
    [HideInInspector] public bool moving;

    float phase;
    Vector3 baseScale;

    void Awake()
    {
        if (visual == null) visual = transform.GetChild(0);
        baseScale = visual.localScale;
    }

    void Update()
    {
        if (moving)
        {
            phase += Time.deltaTime * hopSpeed;
            float s = Mathf.Abs(Mathf.Sin(phase));
            float sq = (1f - s) * squash;
            visual.localPosition = new Vector3(0f, s * hopHeight, 0f);
            visual.localScale = new Vector3(baseScale.x * (1f + sq), baseScale.y * (1f - sq), baseScale.z);
            visual.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(phase) * tiltDegrees);
        }
        else
        {
            phase = 0f;
            float t = 1f - Mathf.Exp(-20f * Time.deltaTime);
            visual.localPosition = Vector3.Lerp(visual.localPosition, Vector3.zero, t);
            visual.localScale = Vector3.Lerp(visual.localScale, baseScale, t);
            visual.localRotation = Quaternion.Slerp(visual.localRotation, Quaternion.identity, t);
        }
    }
}
