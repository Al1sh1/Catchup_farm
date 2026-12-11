using UnityEngine;

/// <summary>Holds the crop definitions (wheat, tomato, corn).</summary>
public class CropDatabase : MonoBehaviour
{
    public static CropDatabase Instance { get; private set; }
    public CropDef[] crops;

    void Awake() { Instance = this; }

    public CropDef ForSeed(ItemType seed)
    {
        foreach (var c in crops) if (c.seed == seed) return c;
        return null;
    }
}
