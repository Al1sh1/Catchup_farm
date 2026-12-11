using UnityEngine;

/// <summary>Keeps one airdrop flying across the sky; a new one comes 25-50 s after the previous one is gone.</summary>
public class AirdropSpawner : MonoBehaviour
{
    public Sprite airdrop;
    public Sprite coin;
    public int coinValue = 8;
    public float scale = 1f;
    public float flySpeed = 1.5f;
    public float minDelay = 25f;
    public float maxDelay = 50f;
    public float bushTop = 11f;     // world y of the top of the bushes

    float timer = 2f;

    void Update()
    {
        if (!GameManager.Instance.IsPlaying || Airdrop.Current != null) return;

        timer -= Time.deltaTime;
        if (timer > 0f) return;

        bool fromLeft = Random.value < 0.5f;
        // the middle of the visible sky band (between the bushes and the top of the screen)
        var cam = Camera.main;
        float top = cam != null ? cam.transform.position.y + cam.orthographicSize : 16f;
        // y = the balloon centre: the balloon stays 3 px under the top of the screen, the crate hangs in the sky band
        // (drawn in front of the bushes, so a crate that dips a bit lower is still fully visible)
        float skyY = Mathf.Max(bushTop + 1.6f, (bushTop + top) * 0.5f);
        skyY = Mathf.Min(skyY, top - 7.5f / 16f);
        Airdrop.Spawn(airdrop, coin, coinValue, fromLeft, skyY, scale, flySpeed);
        timer = Random.Range(minDelay, maxDelay);
    }
}
