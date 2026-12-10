using System.Collections.Generic;
using UnityEngine;

public enum PlotState { Empty, Planted, Growing, Ready }

[System.Serializable]
public class CropDef
{
    public string name;
    public ItemType seed;
    public ItemType drop;
    public Sprite[] stages;   // 4 growth stages, the last one is ripe
    public Sprite dropSprite;
    public float stageTime = 5f;   // seconds per growth stage (4 stages)
}

/// <summary>
/// Farm plot. The seed is planted by choosing this plot in the shop (see TrapSpots seed mode, Plant()).
/// Then, automatically when the player stands close: water -> stages 1..4 (5 s each) -> Ready -> harvest.
/// Bugs bite the crop (cropHp bites destroy it). A plot treated with pills (dirtwithpills sprite) hurts every bug that
/// touches it: each hit uses one of its 4-5 hidden uses, then the plot turns back to normal soil.
/// </summary>
public class Plot : MonoBehaviour
{
    public SpriteRenderer dirtRenderer;
    public SpriteRenderer plantRenderer;
    public float interactRange = 2.0f;
    public float stageTime = 5f;
    public float actionCooldown = 0.5f;
    public Sprite pillsDirt;          // soil treated with pills
    public int cropHp = 3;            // bites a crop survives

    /// <summary>Hidden uses left of the pill treatment (0 = not treated).</summary>
    public int PillUses { get; private set; }
    public bool Treated { get { return PillUses > 0; } }
    public bool HasCrop { get { return State != PlotState.Empty; } }

    public static readonly List<Plot> Active = new List<Plot>();

    public PlotState State { get; private set; }

    CropDef crop;
    float growTimer;
    float cooldownUntil;
    int shownStage = -1;
    float pop;
    float appear;         // 0..1 pop-in when the cell is cleared
    Vector3 dirtScale, plantBaseScale;
    Color dirtBase;
    Sprite normalDirt;
    float fullToast;
    int hp;
    float bitten;

    void Awake()
    {
        dirtScale = dirtRenderer.transform.localScale;
        plantBaseScale = plantRenderer.transform.localScale;
        dirtBase = dirtRenderer.color;
        normalDirt = dirtRenderer.sprite;
        plantRenderer.enabled = false;
    }

    void OnEnable() { appear = 0f; Active.Add(this); }
    void OnDisable() { Active.Remove(this); }

    /// <summary>Plant a seed here (the seed is already paid / taken from the inventory by the caller).</summary>
    public bool Plant(ItemType seed)
    {
        if (State != PlotState.Empty) return false;
        var def = CropDatabase.Instance.ForSeed(seed);
        if (def == null) return false;
        crop = def;
        State = PlotState.Planted;
        hp = cropHp;
        SetStage(0);
        Sfx.Play("farm_plant", 0.9f, 0.08f);
        return true;
    }

    /// <summary>Treat the soil with pills (uses = 4 or 5 hits on bugs).</summary>
    public void Treat(int uses)
    {
        PillUses = uses;
        if (pillsDirt != null) dirtRenderer.sprite = pillsDirt;
        pop = 1f;
        Sfx.Play("farm_pills");
    }

    /// <summary>A bug touches the treated soil: one use is spent. Returns false when the plot is not treated.</summary>
    public bool PillHit()
    {
        if (PillUses <= 0) return false;
        PillUses--;
        if (PillUses == 0) dirtRenderer.sprite = normalDirt;   // the pills are used up
        return true;
    }

    /// <summary>A bug bites the crop. After cropHp bites the crop is gone.</summary>
    public void Bite(int dmg)
    {
        if (!HasCrop) return;
        hp -= dmg;
        bitten = 1f;
        Effects.DamageHeart(transform.position + Vector3.up * 0.8f);
        if (hp > 0) return;
        State = PlotState.Empty;
        shownStage = -1;
        plantRenderer.enabled = false;
        dirtRenderer.color = dirtBase;
        Toast.Show("A bug ate your crop!");
    }

    void Update()
    {
        appear = Mathf.MoveTowards(appear, 1f, Time.deltaTime * 3f);
        float ease = 1f + 1.2f * Mathf.Sin(appear * Mathf.PI) * (1f - appear); // little overshoot
        dirtRenderer.transform.localScale = dirtScale * Mathf.Clamp01(appear) * ease;

        pop *= Mathf.Exp(-10f * Time.deltaTime);
        plantRenderer.transform.localScale = plantBaseScale * (1f + 0.3f * pop);
        bitten = Mathf.MoveTowards(bitten, 0f, Time.deltaTime * 4f);
        plantRenderer.color = Color.Lerp(Color.white, new Color(1f, 0.4f, 0.4f), bitten);

        if (!GameManager.Instance.IsPlaying) return;

        if (State == PlotState.Growing)
        {
            growTimer += Time.deltaTime;
            int stage = Mathf.Min(3, (int)(growTimer / (crop.stageTime > 0f ? crop.stageTime : stageTime)));
            SetStage(stage);
            if (stage >= 3) State = PlotState.Ready;
        }

        var player = PlayerController.Instance;
        if (player == null || Time.time < cooldownUntil || appear < 1f) return;
        if (Vector2.Distance(player.transform.position, transform.position) > interactRange) return;

        var inv = Inventory.Instance;
        switch (State)
        {
            case PlotState.Planted:
                if (inv.TryRemove(ItemType.Water, 1))
                {
                    Water();
                    cooldownUntil = Time.time + actionCooldown;
                }
                break;

            case PlotState.Ready:
                if (!inv.HasRoom(crop.drop))
                {
                    if (Time.time > fullToast) { fullToast = Time.time + 3f; Toast.Show("Backpack is full"); }
                    break;
                }
                Harvest();
                cooldownUntil = Time.time + actionCooldown + 0.3f;
                break;
        }
    }

    /// <summary>Water a planted seed (the player with a water drop, or an auto-waterer for free).</summary>
    public bool Water()
    {
        if (State != PlotState.Planted) return false;
        State = PlotState.Growing;
        growTimer = 0f;
        dirtRenderer.color = new Color(0.75f, 0.7f, 0.7f, 1f); // wet soil
        pop = 1f;
        Sfx.Play("farm_water", 0.8f, 0.06f);
        return true;
    }

    /// <summary>Harvest a ripe crop (the drop flies to the player and goes into the inventory).</summary>
    public bool TryHarvest()
    {
        if (State != PlotState.Ready || !Inventory.Instance.HasRoom(crop.drop)) return false;
        Harvest();
        return true;
    }

    void SetStage(int s)
    {
        if (s == shownStage) return;
        shownStage = s;
        plantRenderer.sprite = crop.stages[s];
        plantRenderer.enabled = true;
        pop = 1f;
    }

    void Harvest()
    {
        WheatDrop.Spawn(crop.dropSprite, transform.position + Vector3.up * 0.6f, crop.drop, 1, 1f);
        Sfx.Play("farm_harvest", 0.9f, 0.08f);
        State = PlotState.Empty;
        shownStage = -1;
        plantRenderer.enabled = false;
        dirtRenderer.color = dirtBase;
    }
}
