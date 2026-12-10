using System.Collections;
using UnityEngine;

public class HitFlash : MonoBehaviour
{
    SpriteRenderer sr;
    Color baseColor;
    Coroutine routine;

    void Awake()
    {
        sr = SpriteUtil.Visual(transform);
        baseColor = sr.color;
    }

    public void Flash()
    {
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(Do());
    }

    IEnumerator Do()
    {
        sr.color = new Color(1f, 0.35f, 0.35f);
        yield return new WaitForSeconds(0.12f);
        sr.color = baseColor;
        routine = null;
    }
}
