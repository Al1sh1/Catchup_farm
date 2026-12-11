using UnityEngine;

/// <summary>Spawns the chickens, applies HP upgrades to all of them, limits the count (max 5).</summary>
public class ChickenManager : MonoBehaviour
{
    public static ChickenManager Instance { get; private set; }

    public GameObject chickenPrefab;
    public int maxChickens = 5;
    public int startChickens = 2;

    public int CurrentMaxHp { get; private set; }
    public bool CanAdd { get { return Chicken.All.Count < maxChickens; } }

    void Awake() { Instance = this; CurrentMaxHp = 5; }

    void Start()
    {
        if (Upgrades.Instance != null) CurrentMaxHp = Upgrades.Instance.ChickenMaxHp;
        for (int i = 0; i < startChickens; i++) Spawn();
    }

    public Chicken Spawn()
    {
        var pen = PenArea.Instance;
        if (chickenPrefab == null)
        {
            Debug.LogError("Chicken prefab is missing: run the menu 'Chicken Defense > Build Scene'.");
            return null;
        }
        var go = Instantiate(chickenPrefab, pen.RandomPoint(), Quaternion.identity);
        var c = go.GetComponent<Chicken>();
        c.Init(CurrentMaxHp);
        return c;
    }

    public void SetMaxHp(int hp)
    {
        CurrentMaxHp = hp;
        foreach (var c in Chicken.All) c.SetMaxHp(hp);
    }
}
