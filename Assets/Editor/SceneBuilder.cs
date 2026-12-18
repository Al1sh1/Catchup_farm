using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds the whole scene from the sprites in Assets/Sprites.
/// Runs automatically when Assets/Scenes/Main.unity is missing or was built by an older version
/// (the old scene is saved as Main_backup.unity), or from the menu: Chicken Defense > Build Scene.
///
/// Pixel grid: the map is 288 x 512 art pixels = 18 x 32 tiles of 16 px (16 px = 1 world unit, x -9..9, y -16..16).
/// P(X, Y) converts an art pixel position (X to the right, Y down from the top of the map) to a world position.
/// Everything is drawn at scale 1 in the world, the interface is built in the same units (canvas unit = art pixel)
/// and uses whole-number sizes (x2 for HUD / shop, x3 for the stick, x4 for the menu).
/// </summary>
[InitializeOnLoad]
public static class SceneBuilder
{
    const int Version = 24;
    const string ScenePath = "Assets/Scenes/Main.unity";
    const string BackupPath = "Assets/Scenes/Main_backup.unity";

    static readonly Vector2 C = new Vector2(0.5f, 0.5f);
    static readonly Vector2 TL = new Vector2(0f, 1f);
    static readonly Vector2 TR = new Vector2(1f, 1f);
    static readonly Vector2 BC = new Vector2(0.5f, 0f);

    static string PrefKey { get { return "ChickenDefense.SceneVersion." + Application.dataPath; } }

    static SceneBuilder()
    {
        EditorApplication.delayCall += AutoBuild;
    }

    static void AutoBuild()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!File.Exists(ScenePath) || EditorPrefs.GetInt(PrefKey, 0) < Version || PrefabsMissing()) Build();
    }

    // the scene uses these prefabs; if any was deleted (e.g. the Assets folder was replaced but an old scene was kept),
    // the scene points to nothing -> rebuild everything
    static readonly string[] PrefabFiles =
        { "Assets/Prefabs/Egg.prefab", "Assets/Prefabs/Chicken.prefab", "Assets/Prefabs/Fox.prefab",
          "Assets/Prefabs/Wolf.prefab", "Assets/Prefabs/Bear.prefab" };

    static bool PrefabsMissing()
    {
        foreach (var p in PrefabFiles) if (!File.Exists(p)) return true;
        return false;
    }

    // ---------- helpers ----------
    static Dictionary<string, Sprite> cache;

    static Sprite Load(string name)
    {
        if (cache == null) cache = new Dictionary<string, Sprite>();
        Sprite s;
        if (cache.TryGetValue(name, out s) && s != null) return s;
        string[] guids = AssetDatabase.FindAssets(name + " t:Sprite", new[] { "Assets/Sprites" });
        foreach (var g in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(g);
            if (Path.GetFileNameWithoutExtension(path) == name)
            {
                s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (s != null) { cache[name] = s; return s; }
            }
        }
        return null;
    }

    static Vector3 P(float X, float Y) { return new Vector3((X - 144f) / 16f, (256f - Y) / 16f, 0f); }

    static SpriteRenderer AddSprite(string name, Sprite s, Vector3 pos, float scale, int order, Transform parent = null)
    {
        var go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = Vector3.one * scale;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s;
        sr.sortingOrder = order;
        return sr;
    }

    // a collision line drawn as red marker line on place.png (map pixels -> world); the object sits at the origin
    static EdgeCollider2D AddLine(GameObject go, float[] mapPoints)
    {
        var e = go.AddComponent<EdgeCollider2D>();
        var v = new Vector2[mapPoints.Length / 2];
        for (int i = 0; i < v.Length; i++)
        {
            Vector3 w = P(mapPoints[i * 2], mapPoints[i * 2 + 1]);
            v[i] = new Vector2(w.x, w.y);
        }
        e.points = v;
        return e;
    }

    // all collision lines of one object (shop / pen / well) on one holder object; returns the colliders
    static EdgeCollider2D[] AddLines(string name, float[][] lines, List<float[]> extra = null)
    {
        var holder = new GameObject(name);
        var list = new List<EdgeCollider2D>();
        foreach (var l in lines) list.Add(AddLine(holder, l));
        if (extra != null) foreach (var l in extra) list.Add(AddLine(holder, l));
        return list.ToArray();
    }

    // a solid box given in map pixels (x0..x1, y0..y1) on a holder object at the world origin
    static BoxCollider2D AddMapBox(GameObject holder, float x0, float y0, float x1, float y1)
    {
        Vector3 a = P(x0, y0), b = P(x1, y1);
        var box = holder.AddComponent<BoxCollider2D>();
        box.offset = new Vector2((a.x + b.x) * 0.5f, (a.y + b.y) * 0.5f);
        box.size = new Vector2(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y));
        return box;
    }

    // outer box of all marker lines of an object (map pixels)
    static Rect LinesBounds(float[][] lines)
    {
        float x0 = 1e9f, y0 = 1e9f, x1 = -1e9f, y1 = -1e9f;
        foreach (var l in lines)
            for (int i = 0; i < l.Length; i += 2)
            {
                x0 = Mathf.Min(x0, l[i]); x1 = Mathf.Max(x1, l[i]);
                y0 = Mathf.Min(y0, l[i + 1]); y1 = Mathf.Max(y1, l[i + 1]);
            }
        return Rect.MinMaxRect(x0, y0, x1, y1);
    }

    static BoxCollider2D AddBox(GameObject go, Vector2 offset, Vector2 size)
    {
        var b = go.AddComponent<BoxCollider2D>();
        b.offset = offset;
        b.size = size;
        return b;
    }

    // root (feet pivot) + "Visual" child (sprite, hop animation), no physics
    static GameObject MakeVisualRoot(string name, Sprite s, float visualScale)
    {
        var root = new GameObject(name);
        var visual = new GameObject("Visual");
        visual.transform.SetParent(root.transform, false);
        visual.transform.localScale = Vector3.one * visualScale;
        var sr = visual.AddComponent<SpriteRenderer>();
        sr.sprite = s;

        var hop = root.AddComponent<HopAnimator>();
        hop.visual = visual.transform;
        root.AddComponent<HitFlash>();
        root.AddComponent<SortByY>();
        return root;
    }

    // character with physics (player, animals)
    static GameObject MakeCharacter(string name, Sprite s, float visualScale, Vector2 colliderSize)
    {
        var root = MakeVisualRoot(name, s, visualScale);
        var rb = root.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 0f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        AddBox(root, new Vector2(0f, colliderSize.y * 0.5f), colliderSize);
        return root;
    }

    static GameObject MakeAnimal(string name, Sprite s, EnemyKind kind, int hp, float speed, int dmg, float interval)
    {
        var go = MakeCharacter(name, s, 1f, new Vector2(0.6f, 0.35f));
        var e = go.AddComponent<Enemy>();
        e.kind = kind;
        e.hp = hp;
        e.speed = speed;
        e.damage = dmg;
        e.attackInterval = interval;
        return go;
    }

    // Monocraft (Minecraft-style pixel font, SIL OFL): its pixel grid is 9 px per font size step,
    // so it is sharp at sizes 9 (1 art pixel per font pixel) and 18 (2 art pixels, like the x2 interface art)
    static Font GetFont()
    {
        var pixel = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Monocraft.ttf");
        if (pixel != null) return pixel;
#if UNITY_2022_2_OR_NEWER
        return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#else
        return Resources.GetBuiltinResource<Font>("Arial.ttf");
#endif
    }

    static RectTransform MakeRect(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    static Image MakeImage(string name, Transform parent, Sprite s, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        var rt = MakeRect(name, parent, anchor, pivot, pos, size);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = s;
        img.preserveAspect = true;
        img.raycastTarget = false;
        return img;
    }

    static Text MakeText(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos,
                         Vector2 size, int fontSize, TextAnchor align, Font font)
    {
        var rt = MakeRect(name, parent, anchor, pivot, pos, size);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = font;
        // pixel font: only whole multiples of its 9 px grid. 18 = 2 art pixels per font pixel, the same pixel size as
        // the x2 interface art; 9 only for the debug counters (next to x1 icons); 27 for big titles
        t.fontSize = fontSize <= 13 ? 9 : (fontSize < 26 ? 18 : 27);
        t.alignment = align;
        t.color = Color.white;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        var o = rt.gameObject.AddComponent<Outline>();
        o.effectColor = Color.black;
        o.effectDistance = new Vector2(1f, -1f);
        return t;
    }

    static Image MakeSized(string name, Transform parent, Sprite s, Vector2 anchor, Vector2 pos, float pixelScale)
    {
        return MakeImage(name, parent, s, anchor, C, pos, new Vector2(s.rect.width * pixelScale, s.rect.height * pixelScale));
    }

    // the interface is drawn by the main camera into the virtual pixel screen (canvas unit = art pixel),
    // above every sprite (sprites use orders up to ~5000)
    static Camera uiCamera;
    static CanvasGroup MakeCanvas(string name, int sortOrder, out Canvas canvas)
    {
        var go = new GameObject(name, typeof(RectTransform));
        canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = uiCamera;
        canvas.planeDistance = 1f;
        canvas.pixelPerfect = true;     // texts and images snap to whole pixels
        canvas.sortingOrder = 30000 + sortOrder;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;   // UIScale sets the same whole-number scale as the camera
        go.AddComponent<UIScale>();
        return go.AddComponent<CanvasGroup>();
    }

    static RectTransform MakePageRoot(string name, Transform canvas)
    {
        return MakeRect(name, canvas, BC, C, Vector2.zero, Vector2.zero);
    }

    // a shop / order slot (canvas units = art pixels): blue 32 px square shown at x2 = 64, icon at x2,
    // a price row underneath and a small owned-count in the corner
    static ShopSlot MakeShopSlot(Transform root, string id, Sprite slotSprite, Sprite icon,
                                 Sprite priceIcon, float x, float hiddenY, Font font)
    {
        var bg = MakeImage("Slot_" + id, root, slotSprite, C, C, new Vector2(x, hiddenY), new Vector2(64f, 64f));
        var ic = MakeSized("Icon", bg.transform, icon, C, new Vector2(0f, 2f), 2f);
        var pi = MakeSized("PriceIcon", bg.transform, priceIcon, C, new Vector2(-20f, -46f), 2f);
        var pt = MakeText("Price", bg.transform, C, new Vector2(0f, 0.5f), new Vector2(-4f, -46f),
            new Vector2(50f, 24f), 20, TextAnchor.MiddleLeft, font);
        var ct = MakeText("Count", bg.transform, TL, TL, new Vector2(4f, -2f), new Vector2(40f, 16f), 14, TextAnchor.UpperLeft, font);
        var mt = MakeText("MaxText", bg.transform, C, C, new Vector2(0f, 2f), new Vector2(60f, 28f), 24, TextAnchor.MiddleCenter, font);
        mt.text = "MAX";
        mt.gameObject.SetActive(false);
        return new ShopSlot
        {
            id = id, x = x, rect = (RectTransform)bg.transform, bg = bg, icon = ic, priceIcon = pi, priceText = pt, countText = ct, maxText = mt
        };
    }

    static Sprite[] LoadRange(string prefix, int from, int to)
    {
        var list = new List<Sprite>();
        for (int i = from; i <= to; i++) list.Add(Load(prefix + i));
        return list.ToArray();
    }

    // ---------- build ----------
    [MenuItem("Chicken Defense/Build Scene")]
    public static void Build()
    {
        cache = null;
        string missing = FindMissing();
        if (missing != null)
        {
            AssetDatabase.Refresh();
            cache = null;
            missing = FindMissing();
        }
        if (missing != null)
        {
            Debug.LogError("Chicken Defense: sprite '" + missing + "' is not imported yet (Assets/Sprites). Wait for the import, then use the menu Chicken Defense > Build Scene.");
            return;
        }

        Sprite sky = Load("world_sky"), ground = Load("world_ground");
        Sprite cloud1 = Load("cloud1"), cloud2 = Load("cloud2"), cloud3 = Load("cloud3");
        Sprite airdrop = Load("airdrop"), coin = Load("coin"), egg = Load("egg");
        Sprite dirtPills = Load("dirtwithpills"), pillsIcon = Load("pillsfrombugs");
        Sprite dirt = Load("dirt"), rock = Load("rock"), leaves = Load("leaves"), oak = Load("oak"), birch = Load("breach");
        Sprite mine = Load("mine"), doll = Load("doll"), shop = Load("shop"), well = Load("kolode");
        Sprite truck = Load("truck"), truckBack = Load("truckback"), woodBox = Load("woodbox"), ironBox = Load("ironbox");
        Sprite chick = Load("chick"), playerMan = Load("playerman"), playerWoman = Load("playerwoman");
        Sprite fox = Load("fox1"), wolf = Load("wolf1"), bear = Load("bear1");

        Sprite wheatSeed = Load("wheat_seed"), pepperSeed = Load("pepper_seed"), cornSeed = Load("corn_seed");
        Sprite water = Load("water"), wheat = Load("wheat"), tomato = Load("tomato"), corn = Load("corn");
        Sprite heart = Load("damage_heart"), heartUp = Load("heartup"), countUp = Load("countup");
        Sprite pause = Load("pause"), pageOn = Load("opened_page"), pageOff = Load("unopened_page");
        Sprite selectedPlayer = Load("selected_player"), manIcon = Load("manPlayer"), womanIcon = Load("womanPlayer");
        Sprite soundIcon = Load("sound"), musicIcon = Load("music");

        Sprite buttonUI = Load("buttonUI"), importantUI = Load("importantUI"), price5 = Load("buttonprice5");
        Sprite markerSprite = Load("selectionPlace"), trap1 = Load("trap1"), trap2 = Load("trap2");
        Sprite play1 = Load("play1"), play2 = Load("play2"), setting = Load("setting"), setting1 = Load("setting1"), setting2 = Load("setting2");
        Sprite exit1 = Load("exit1"), exit2 = Load("exit2");
        Sprite sendOrder = Load("sendorder"), sendOrder2 = Load("sendorder2"), sendFail = Load("failedsendorder");
        Sprite leave = Load("leave"), add = Load("add"), decrease = Load("decrease");

        Sprite[] fences = { Load("woodfence"), Load("stonefence"), Load("copperfence"), Load("ironfence"), Load("goldfence") };
        Sprite[] fenceIcons = { Load("woodup"), Load("stoneup"), Load("copperup"), Load("ironup"), Load("goldfence") };
        var weaponIcons = new Sprite[7];
        for (int i = 0; i < 7; i++)
        {
            weaponIcons[i] = Load("weapon" + (i + 1));
            if (weaponIcons[i] == null && i > 0) weaponIcons[i] = weaponIcons[i - 1]; // weapon7 is not drawn yet
        }

        Directory.CreateDirectory("Assets/Scenes");
        Directory.CreateDirectory("Assets/Prefabs");
        if (File.Exists(ScenePath)) File.Copy(ScenePath, BackupPath, true);

        // ---------- prefabs ----------
        var eggGo = new GameObject("Egg");
        eggGo.transform.localScale = Vector3.one;
        eggGo.AddComponent<SpriteRenderer>().sprite = egg;
        eggGo.AddComponent<SortByY>();
        eggGo.AddComponent<Egg>();
        var eggPrefab = PrefabUtility.SaveAsPrefabAsset(eggGo, "Assets/Prefabs/Egg.prefab");
        Object.DestroyImmediate(eggGo);

        var chickGo = MakeVisualRoot("Chicken", chick, 1f);
        var chickHop = chickGo.GetComponent<HopAnimator>();
        chickHop.hopHeight = 0.18f;
        chickHop.hopSpeed = 12f;
        chickGo.AddComponent<Chicken>().eggPrefab = eggPrefab;
        var chickenPrefab = PrefabUtility.SaveAsPrefabAsset(chickGo, "Assets/Prefabs/Chicken.prefab");
        Object.DestroyImmediate(chickGo);

        var foxGo = MakeAnimal("Fox", fox, EnemyKind.Fox, 3, 2.6f, 1, 5f);
        var foxPrefab = PrefabUtility.SaveAsPrefabAsset(foxGo, "Assets/Prefabs/Fox.prefab");
        Object.DestroyImmediate(foxGo);
        var wolfGo = MakeAnimal("Wolf", wolf, EnemyKind.Wolf, 6, 3.0f, 1, 4f);
        var wolfPrefab = PrefabUtility.SaveAsPrefabAsset(wolfGo, "Assets/Prefabs/Wolf.prefab");
        Object.DestroyImmediate(wolfGo);
        var bearGo = MakeAnimal("Bear", bear, EnemyKind.Bear, 12, 2.0f, 2, 4.5f);
        var bearPrefab = PrefabUtility.SaveAsPrefabAsset(bearGo, "Assets/Prefabs/Bear.prefab");
        Object.DestroyImmediate(bearGo);

        // ---------- scene ----------
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
        camGo.transform.position = new Vector3(0f, 0f, -10f);
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 16f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        camGo.AddComponent<AudioListener>();
        var camFit = camGo.AddComponent<CameraFit>();   // draws into the virtual pixel screen (one texel per art pixel)
        uiCamera = cam;

        // the real screen: a camera that only clears it, and a full-screen image that shows the pixel picture
        var clearGo = new GameObject("ScreenClearCamera");
        var clearCam = clearGo.AddComponent<Camera>();
        clearCam.cullingMask = 0;
        clearCam.clearFlags = CameraClearFlags.SolidColor;
        clearCam.backgroundColor = Color.black;
        clearCam.depth = -100;
        clearCam.orthographic = true;
        var screenGo = new GameObject("ScreenCanvas", typeof(RectTransform));
        var screenCanvas = screenGo.AddComponent<Canvas>();
        screenCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        screenCanvas.sortingOrder = -1000;
        var rawGo = new GameObject("PixelScreen", typeof(RectTransform));
        rawGo.transform.SetParent(screenGo.transform, false);
        var rawRt = (RectTransform)rawGo.transform;
        rawRt.anchorMin = Vector2.zero; rawRt.anchorMax = Vector2.one; rawRt.offsetMin = rawRt.offsetMax = Vector2.zero;
        var raw = rawGo.AddComponent<RawImage>();
        raw.raycastTarget = false;
        camFit.screenImage = raw;

        // background: sky layer (extra sky on top for tall screens), clouds, then bushes + map + bottom panel.
        // Both pictures have 64 px of mirrored padding at the sides, so no black edges on wider screens.
        AddSprite("Sky", sky, P(144f, -24f), 1f, -20);   // sky goes down behind the bushes (their tops are transparent)
        AddSprite("Ground", ground, P(144f, 456f), 1f, 0);   // bushes + map + meadow below the road (shown on tall phones)
        // the bottom panel (under the shop / order slots) always sits at the bottom of the screen
        AddSprite("BottomPanel", Load("world_panel"), P(144f, 464f), 1f, 1).gameObject.AddComponent<BottomPanel>();

        // clouds (3 sprites, whole-number scales only; negative speed = to the left)
        Sprite[] cl = { cloud1, cloud3, cloud2, cloud3 };
        float[] clx = { -3.0f, 4.5f, -6.0f, 7.0f };
        float[] cly = { 11.8f, 12.5f, 12.1f, 12.6f };   // inside the 2 tiles of sky that are always visible
        float[] cls = { 1f, 2f, 2f, 1f };
        float[] clv = { 0.35f, -0.25f, 0.6f, -0.15f };
        for (int i = 0; i < cl.Length; i++)
        {
            var csr = AddSprite("Cloud" + (i + 1), cl[i], new Vector3(clx[i], cly[i], 0f), cls[i], -10 + i);
            csr.gameObject.AddComponent<Cloud>().speed = clv[i];
        }

        // walk area = only the map ("place"), not sky / bushes / bottom panel
        var walkGo = new GameObject("WalkArea");
        var walk = walkGo.AddComponent<WalkArea>();
        walk.min = new Vector2(-8.5f, -9.5f);
        walk.max = new Vector2(8.5f, 6.0f);

        // ---------- pen (bottom middle cell), shop (bottom left), well (bottom right) ----------
        // Everything stands exactly where the markers on place.png say: the sprite keeps its original size,
        // its bottom edge is the lowest marker pixel, and the red lines become the collision (EdgeCollider2D).
        Vector2 fb = MapLayout.FenceBottom;
        float fenceH = fences[0].rect.height;
        Vector3 fencePos = P(fb.x, fb.y - fenceH * 0.5f);
        var fenceSr = AddSprite("Fence", fences[0], fencePos, 1f, 1050);
        var fenceGo = fenceSr.gameObject;
        // the markers draw the two posts; the top and the bottom of the pen are closed between them.
        // The top line lies on the ground line of the back rail (map y 303): the player behind the pen stops there and
        // is drawn behind the back rail (never on top of the fence). The bottom line is the bottom edge of the fence.
        float penLeft = MapLayout.FenceLines[0][0], penRight = MapLayout.FenceLines[1][0];
        // y 298: above the ground line of the back rail of EVERY tier (wood 311, the others 302), so the player
        // behind the pen is always drawn behind the back rail and never seems to stand on the fence
        float penTop = 298f, penBottom = fb.y - 0.5f;
        float leftStart = MapLayout.FenceLines[0][1], rightStart = MapLayout.FenceLines[1][1];
        var closing = new List<float[]>
        {
            new[] { penLeft, Mathf.Min(penTop, leftStart), penLeft, penTop, penRight, penTop, penRight, Mathf.Max(penTop, rightStart) },
            new[] { penLeft + 5f, penBottom, penRight - 5f, penBottom },
        };
        var fenceCols = AddLines("FenceColliders", MapLayout.FenceLines, closing);
        // the posts are solid 6 px wide boxes, so the player never overlaps a post (looked like walking through it)
        var posts = new GameObject("FencePosts");
        var postL = AddMapBox(posts, penLeft - 3f, penTop, penLeft + 3f, penBottom);
        var postR = AddMapBox(posts, penRight - 3f, penTop, penRight + 3f, penBottom);
        var fence = fenceGo.AddComponent<Fence>();
        fence.tiers = fences;
        fence.repairIcon = Load("repear");
        // the fence's outer box (for the animals' bite distance and where they stand) includes the solid posts
        fence.reach = new Collider2D[fenceCols.Length + 2];
        for (int i = 0; i < fenceCols.Length; i++) fence.reach[i] = fenceCols[i];
        fence.reach[fenceCols.Length] = postL;
        fence.reach[fenceCols.Length + 1] = postR;

        var penGo = new GameObject("PenArea");
        var pen = penGo.AddComponent<PenArea>();
        // where the chickens' feet may be: below the back rail (y 316) and above the bottom of the front rail (y 340),
        // so their legs hide behind the front rail; x between the posts minus half a chicken
        Vector3 penA = P(penLeft + 12f, 340f), penB = P(penRight - 12f, 316f);
        pen.min = new Vector2(penA.x, penA.y);
        pen.max = new Vector2(penB.x, penB.y);

        Vector2 sb = MapLayout.ShopBottom;
        Vector3 shopPos = P(sb.x, sb.y - shop.rect.height * 0.5f);
        float shopBase = P(sb.x, sb.y).y;
        var shopSr = AddSprite("Shop", shop, shopPos, 1f, SpriteUtil.OrderFromY(shopBase));
        // the shop is one solid box around its marker lines (2 px wider at the sides, closed at the top and bottom),
        // so the player cannot step into the counter notch or under the roof
        Rect shopBox = LinesBounds(MapLayout.ShopLines);
        AddMapBox(new GameObject("ShopCollider"), shopBox.xMin - 2f, shopBox.yMin + 2f, shopBox.xMax + 2f, shopBox.yMax);

        Vector2 wb = MapLayout.WellBottom;
        Vector3 wellPos = P(wb.x, wb.y - well.rect.height * 0.5f);
        float wellBase = P(wb.x, wb.y).y;
        var wellSr = AddSprite("Well", well, wellPos, 1f, SpriteUtil.OrderFromY(wellBase));
        AddLines("WellColliders", MapLayout.WellLines);
        // trigger box over the well's marker lines: only used to tell when the player touches the well
        float wx0 = 1e9f, wx1 = -1e9f, wy0 = 1e9f, wy1 = -1e9f;
        foreach (var l in MapLayout.WellLines)
            for (int i = 0; i < l.Length; i += 2)
            {
                Vector3 w = P(l[i], l[i + 1]);
                wx0 = Mathf.Min(wx0, w.x); wx1 = Mathf.Max(wx1, w.x); wy0 = Mathf.Min(wy0, w.y); wy1 = Mathf.Max(wy1, w.y);
            }
        var wellTouch = wellSr.gameObject.AddComponent<BoxCollider2D>();
        wellTouch.isTrigger = true;
        wellTouch.offset = new Vector2((wx0 + wx1) * 0.5f - wellPos.x, (wy0 + wy1) * 0.5f - wellPos.y);
        wellTouch.size = new Vector2(wx1 - wx0, wy1 - wy0);
        var timerGo = new GameObject("WaterTimer");
        timerGo.transform.position = new Vector3(wellPos.x, wellPos.y + well.bounds.size.y * 0.5f + 1.0f, 0f);
        var radial = timerGo.AddComponent<RadialTimer>();
        radial.icon = water;
        var wellComp = wellSr.gameObject.AddComponent<Well>();
        wellComp.timer = radial;

        // ---------- plots: one for every 16 x 16 square drawn on place.png ----------
        var cropDb = new GameObject("Crops").AddComponent<CropDatabase>();
        cropDb.crops = new[]
        {
            new CropDef { name = "Wheat", seed = ItemType.WheatSeed, drop = ItemType.Wheat, stages = LoadRange("wheat", 1, 4), dropSprite = wheat, stageTime = 4f },
            new CropDef { name = "Tomato", seed = ItemType.TomatoSeed, drop = ItemType.Tomato, stages = LoadRange("tomato", 1, 4), dropSprite = tomato, stageTime = 6f },
            new CropDef { name = "Corn", seed = ItemType.CornSeed, drop = ItemType.Corn, stages = LoadRange("corn", 1, 4), dropSprite = corn, stageTime = 8f },
        };

        // every plot has its own random junk (chosen at runtime by PlotSlot) and its own 5-coin icon
        Sprite[] junkSprites = { rock, leaves, oak, birch };
        var allPlots = new Plot[MapLayout.Plots.Length];
        for (int i = 0; i < MapLayout.Plots.Length; i++)
        {
            Vector3 pp = P(MapLayout.Plots[i].x, MapLayout.Plots[i].y);

            var slotGo = new GameObject("PlotSlot" + (i + 1));
            slotGo.transform.position = pp;

            var plotGo = new GameObject("Plot");
            plotGo.transform.SetParent(slotGo.transform, false);
            plotGo.transform.position = pp;
            var dirtSr = AddSprite("Dirt", dirt, pp, 1f, 5, plotGo.transform);
            var plantSr = AddSprite("Plant", dirt, pp + new Vector3(0f, -0.15f, 0f), 1f,
                SpriteUtil.OrderFromY(pp.y - 0.4f), plotGo.transform);
            plantSr.sprite = null;
            var plot = plotGo.AddComponent<Plot>();
            plot.dirtRenderer = dirtSr;
            plot.plantRenderer = plantSr;
            plot.pillsDirt = dirtPills;
            plotGo.SetActive(false);

            var slot = slotGo.AddComponent<PlotSlot>();
            slot.plot = plot;
            slot.junkSprites = junkSprites;
            slot.priceSprite = price5;
            allPlots[i] = plot;
        }

        // ---------- trap spots on the roads ----------
        var spotsGo = new GameObject("TrapSpots");
        var spots = spotsGo.AddComponent<TrapSpots>();
        // on the road crossings (as drawn on the reference): top road, middle road and the two crossings above the pen.
        // None of them is next to the fence any more (animals got stuck there hitting a trap through the fence).
        float[,] sp = { { 14f, 168f }, { 104f, 168f }, { 184f, 168f }, { 274f, 168f },
                        { 14f, 232f }, { 104f, 232f }, { 184f, 232f }, { 274f, 232f },
                        { 104f, 296f }, { 184f, 296f } };
        int spN = sp.GetLength(0);
        spots.spots = new Vector2[spN];
        for (int i = 0; i < spN; i++) { Vector3 w = P(sp[i, 0], sp[i, 1]); spots.spots[i] = new Vector2(w.x, w.y); }
        spots.markerSprite = markerSprite;
        spots.trap1Sprite = trap1;
        spots.trap2Sprite = trap2;
        spots.mineSprite = mine;
        spots.dollSprite = doll;

        // places for automation devices: the middle between the two plots of one farm cell (same row, 32 px apart)
        var dSpots = new List<Vector2>();
        var dA = new List<Plot>();
        var dB = new List<Plot>();
        for (int i = 0; i < MapLayout.Plots.Length; i++)
            for (int j = 0; j < MapLayout.Plots.Length; j++)
            {
                Vector2 a = MapLayout.Plots[i], b = MapLayout.Plots[j];
                if (Mathf.Abs(a.y - b.y) > 2f || Mathf.Abs(b.x - a.x - 32f) > 1f) continue;
                Vector3 m = P(Mathf.Round((a.x + b.x) * 0.5f), Mathf.Round((a.y + b.y) * 0.5f));
                dSpots.Add(new Vector2(m.x, m.y));
                dA.Add(allPlots[i]);
                dB.Add(allPlots[j]);
            }
        spots.deviceSpots = dSpots.ToArray();

        // turret places: the two plot spots of a left-column cell copied into the middle grass cell of the same row
        // (+88 px), 2 turrets per middle cell
        var tSpots = new List<Vector2>();
        foreach (var pl in MapLayout.Plots)
        {
            if (pl.x >= 100f) continue;
            Vector3 w = P(pl.x + 88f, pl.y);
            tSpots.Add(new Vector2(w.x, w.y));
        }
        spots.turretSpots = tSpots.ToArray();
        spots.turretBases = new[] { Load("turrel1"), Load("turrel2"), Load("turrel3") };
        spots.turretWeapons = new[] { Load("turrel1weapon"), Load("turrel2weapon"), Load("turrel3weapon") };
        spots.devicePictures = new[] { Load("seedingauto"), Load("wateringauto"), Load("allinone") };
        spots.devicePlotsA = dA.ToArray();
        spots.devicePlotsB = dB.ToArray();

        // ---------- trucks (ghosts: no collider, the player can stand in them) ----------
        // up to three trucks in a row on the road: the first parks in the middle, the 2nd on the right, the 3rd on the left
        var fleetGo = new GameObject("Trucks");
        var fleet = fleetGo.AddComponent<TruckFleet>();
        float[] parkXs = { 0f, 5.5f, -5.5f };
        fleet.trucks = new TruckManager[parkXs.Length];
        for (int ti = 0; ti < parkXs.Length; ti++)
        {
            var truckGo = new GameObject("Truck" + (ti + 1));
            truckGo.transform.SetParent(fleetGo.transform, false);
            truckGo.transform.position = new Vector3(14.5f, -8.625f, 0f);
            var truckRb = truckGo.AddComponent<Rigidbody2D>();
            truckRb.bodyType = RigidbodyType2D.Kinematic;
            var cabSr = AddSprite("Cab", truck, truckGo.transform.position, 1f, 1100, truckGo.transform);
            // the grey railing of the truck bed is drawn in front of the boxes: it covers the bed x 28..64 of the truck
            // picture and its bottom bar lies on the top edge of the bed (truck rows 9..20) -> +14 px right, +1 px up
            var backSr = AddSprite("Back", truckBack, truckGo.transform.position + new Vector3(14f / 16f, 1f / 16f, 0f), 1f, 1102, truckGo.transform);
            var boxesGo = new GameObject("Boxes");
            boxesGo.transform.SetParent(truckGo.transform, false);
            var tm = truckGo.AddComponent<TruckManager>();
            tm.index = ti;
            tm.parkX = parkXs[ti];
            tm.cab = cabSr.transform;
            tm.back = backSr.transform;
            tm.boxes = boxesGo.transform;
            tm.woodBox = woodBox;
            tm.ironBox = ironBox;
            fleet.trucks[ti] = tm;
        }

        // ---------- player ----------
        var playerGo = MakeCharacter("Player", playerMan, 1f, new Vector2(0.5f, 0.3f));
        playerGo.transform.position = P(104f, 364f);
        var pc = playerGo.AddComponent<PlayerController>();
        pc.skins = new[] { playerMan, playerWoman };

        // ---------- systems ----------
        var gmGo = new GameObject("GameManager");
        gmGo.AddComponent<GameManager>();
        gmGo.AddComponent<Inventory>();
        gmGo.AddComponent<Upgrades>();
        var fx = gmGo.AddComponent<Effects>();
        fx.damageHeart = heart;
        fx.coin = coin;
        fx.egg = egg;
        gmGo.AddComponent<ChickenManager>().chickenPrefab = chickenPrefab;

        var spawner = new GameObject("EnemySpawner").AddComponent<EnemySpawner>();
        spawner.foxPrefab = foxPrefab;
        spawner.wolfPrefab = wolfPrefab;
        spawner.bearPrefab = bearPrefab;
        spawner.foxTiers = new[] { Load("fox1"), Load("fox2"), Load("fox3") };
        spawner.wolfTiers = new[] { Load("wolf1"), Load("wolf2"), Load("wolf3") };
        spawner.bearTiers = new[] { Load("bear1"), Load("bear2"), Load("bear3") };

        var bugSpawner = new GameObject("BugSpawner").AddComponent<BugSpawner>();
        bugSpawner.kinds = new[] { Load("bug1"), Load("bug2"), Load("bug3") };

        var adSpawner = new GameObject("AirdropSpawner").AddComponent<AirdropSpawner>();
        adSpawner.airdrop = airdrop;
        adSpawner.coin = coin;

        // =====================================================================
        // GAME UI (HUD, shop, order panel). Canvas unit = art pixel (288 x 512 design).
        // HUD and shop art is shown at x2, the stick at x3.
        // =====================================================================
        Canvas gameCanvas;
        var gameGroup = MakeCanvas("GameCanvas", 10, out gameCanvas);
        var gcGo = gameCanvas.gameObject;
        var hud = gcGo.AddComponent<HUD>();
        var shopUi = gcGo.AddComponent<ShopUI>();
        var orderUi = gcGo.AddComponent<OrderUI>();
        var toast = gcGo.AddComponent<Toast>();
        Font font = GetFont();
        Transform cv = gcGo.transform;

        // on-screen stick (first child = drawn behind the HUD): base controller1 (32 px x3), ring controller2 (16 px x3)
        var joy = gcGo.AddComponent<Joystick>();
        joy.canvas = gameCanvas;
        var joyBase = MakeSized("StickBase", cv, Load("controller1"), Vector2.zero, Vector2.zero, 3f);
        var joyKnob = MakeSized("StickKnob", cv, Load("controller2"), Vector2.zero, Vector2.zero, 3f);
        joy.baseRect = joyBase.rectTransform; joy.baseImage = joyBase;
        joy.knobRect = joyKnob.rectTransform; joy.knobImage = joyKnob;

        // coins (top right)
        MakeSized("CoinIcon", cv, coin, TR, new Vector2(-92f, -18f), 2f);
        hud.coinText = MakeText("CoinText", cv, TR, TR, new Vector2(-8f, -6f), new Vector2(70f, 24f), 22, TextAnchor.MiddleRight, font);

        // pause (top left): opens the main menu
        var pauseImg = MakeSized("Pause", cv, pause, TL, new Vector2(23f, -23f), 2f);
        hud.pauseRect = pauseImg.rectTransform;

        // debug counters 3 x 3 (these will be removed later); art at x1
        ItemType[] kinds = { ItemType.WheatSeed, ItemType.TomatoSeed, ItemType.CornSeed,
                             ItemType.Egg, ItemType.Water, (ItemType)(-1),
                             ItemType.Wheat, ItemType.Tomato, ItemType.Corn };
        Sprite[] kindIcons = { wheatSeed, pepperSeed, cornSeed, egg, water, chick, wheat, tomato, corn };
        var cTexts = new Text[9];
        var cRects = new RectTransform[9];
        var cKinds = new int[9];
        for (int i = 0; i < 9; i++)
        {
            int col = i % 3, row = i / 3;
            float x = 46f + col * 76f;   // right of the pause / backpack buttons
            float y = -52f - row * 19f;
            var ic = MakeSized("DbgIcon" + i, cv, kindIcons[i], TL, new Vector2(x + 8f, y - 8f), 1f);
            cTexts[i] = MakeText("DbgText" + i, cv, TL, TL, new Vector2(x + 20f, y), new Vector2(56f, 16f), 13, TextAnchor.MiddleLeft, font);
            cRects[i] = ic.rectTransform;
            cKinds[i] = (int)kinds[i];
        }
        cKinds[5] = -1;
        hud.counterTexts = cTexts;
        hud.counterRects = cRects;
        hud.counterKinds = cKinds;

        // ----- backpack: button under the pause button, panel (art x2) in the middle of the screen -----
        var bp = gcGo.AddComponent<BackpackUI>();
        bp.buttonRect = MakeSized("BackpackButton", cv, Load("backpack"), TL, new Vector2(23f, -61f), 2f).rectTransform;
        Sprite bpArt = Load("backpackui");
        var bpPanel = MakeSized("BackpackPanel", cv, bpArt, C, new Vector2(0f, 24f), 2f);
        bp.panel = bpPanel.gameObject;
        bp.panelRect = bpPanel.rectTransform;
        bp.weaponIcons = weaponIcons;
        // slot interiors (32 x 32 art px) start at these art positions; icon in the upper part, number under it
        int[,] slotXY = { { 10, 10 }, { 58, 10 }, { 10, 58 }, { 58, 58 }, { 10, 106 }, { 58, 106 } };
        float aw = bpArt.rect.width, ah = bpArt.rect.height;
        System.Func<float, float, Vector2> At = (ax, ay) => new Vector2((ax - aw * 0.5f) * 2f, (ah * 0.5f - ay) * 2f);
        Sprite[] slotIcons = { water, null, egg, wheat, corn, tomato };
        var bpCounts = new List<Text>();
        for (int i = 0; i < 6; i++)
        {
            float sx = slotXY[i, 0], sy = slotXY[i, 1];
            if (i == 1)
            {
                // weapon slot: the current weapon, a heart and its damage
                bp.weaponIcon = MakeSized("WeaponIcon", bpPanel.transform, weaponIcons[0], C, At(sx + 16f, sy + 9f), 2f);
                MakeSized("Heart", bpPanel.transform, heart, C, At(sx + 10f, sy + 24f), 2f);
                bp.weaponDamage = MakeText("Damage", bpPanel.transform, C, new Vector2(0f, 0.5f), At(sx + 15f, sy + 24f),
                    new Vector2(40f, 24f), 18, TextAnchor.MiddleLeft, font);
                continue;
            }
            MakeSized("Icon" + i, bpPanel.transform, slotIcons[i], C, At(sx + 16f, sy + 9f), 2f);
            bpCounts.Add(MakeText("Count" + i, bpPanel.transform, C, C, At(sx + 16f, sy + 24f), new Vector2(64f, 24f), 18, TextAnchor.MiddleCenter, font));
        }
        bp.counts = bpCounts.ToArray();

        // toast (message line above the bottom panel)
        // the bottom interface moves up with the map on tall phones (see LiftWithMap)
        var bottomUi = MakeRect("BottomUI", cv, BC, C, Vector2.zero, Vector2.zero);
        bottomUi.gameObject.AddComponent<LiftWithMap>();

        toast.text = MakeText("Toast", bottomUi, BC, C, new Vector2(0f, 136f), new Vector2(250f, 48f), 16, TextAnchor.MiddleCenter, font);
        toast.text.horizontalOverflow = HorizontalWrapMode.Wrap;   // long messages take two lines

        // wave message: big blinking text in the middle of the screen
        // wave number + time survived (top middle)
        hud.waveText = MakeText("WaveTime", cv, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(150f, 16f), 9, TextAnchor.UpperCenter, font);

        var waveTxt = MakeText("WaveBanner", cv, C, C, new Vector2(0f, 40f), new Vector2(260f, 40f), 18, TextAnchor.MiddleCenter, font);
        waveTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
        waveTxt.gameObject.AddComponent<WaveBanner>().text = waveTxt;

        // ----- shop pages (slots 64 x 64 = the 32 px button at x2) -----
        float hiddenY = shopUi.hiddenY;
        var page1 = MakePageRoot("ShopPage1_Seeds", bottomUi);
        float[] x3 = { -72f, 0f, 72f };
        string[] ids1 = { "wheat_seed", "tomato_seed", "corn_seed" };
        Sprite[] icons1 = { wheatSeed, pepperSeed, cornSeed };
        var slots1 = new ShopSlot[3];
        for (int i = 0; i < 3; i++)
            slots1[i] = MakeShopSlot(page1, ids1[i], buttonUI, icons1[i], coin, x3[i], hiddenY, font);

        float[] x4 = { -99f, -33f, 33f, 99f };   // fits a 270 px wide screen (1080 px phones at x4)
        var page2 = MakePageRoot("ShopPage2_Upgrades", bottomUi);
        string[] ids2 = { "weapon", "fence", "chicken_hp", "chicken_count" };
        Sprite[] icons2 = { weaponIcons[0], fenceIcons[0], heartUp, countUp };
        var slots2 = new ShopSlot[4];
        for (int i = 0; i < 4; i++)
            slots2[i] = MakeShopSlot(page2, ids2[i], buttonUI, icons2[i], coin, x4[i], hiddenY, font);

        var page3 = MakePageRoot("ShopPage3_Traps", bottomUi);
        string[] ids3 = { "trap1", "trap2", "mine", "doll" };
        Sprite[] icons3 = { trap1, trap2, mine, doll };
        var slots3 = new ShopSlot[4];
        for (int i = 0; i < 4; i++)
            slots3[i] = MakeShopSlot(page3, ids3[i], buttonUI, icons3[i], coin, x4[i], hiddenY, font);

        // page 4: protection from bugs (one slot for now)
        var page4 = MakePageRoot("ShopPage4_Bugs", bottomUi);
        // page 4: protection from bugs + automation (1 seeding, 2 watering, 3 all in one).
        // Device icons are the top 16 x 16 of their pictures, shown at x2 like every shop icon.
        string[] ids4 = { "pills", "auto1", "auto2", "auto3" };
        Sprite[] icons4 = { pillsIcon, Load("seedingauto_icon"), Load("wateringauto_icon"), Load("allinone_icon") };
        var slots4 = new ShopSlot[4];
        for (int i = 0; i < 4; i++)
            slots4[i] = MakeShopSlot(page4, ids4[i], buttonUI, icons4[i], coin, x4[i], hiddenY, font);

        // page 5: turrets (wooden slingshot, wooden crossbow, iron machine gun)
        var page5 = MakePageRoot("ShopPage5_Turrets", bottomUi);
        string[] ids5 = { "tur4", "tur5", "tur6" };
        Sprite[] icons5 = { Load("turrel1icon"), Load("turrel2weapon"), Load("turrel3weapon") };
        var slots5 = new ShopSlot[3];
        for (int i = 0; i < 3; i++)
            slots5[i] = MakeShopSlot(page5, ids5[i], buttonUI, icons5[i], coin, x3[i], hiddenY, font);

        shopUi.pages = new[]
        {
            new ShopPage { root = page1, slots = slots1 },
            new ShopPage { root = page2, slots = slots2 },
            new ShopPage { root = page3, slots = slots3 },
            new ShopPage { root = page4, slots = slots4 },
            new ShopPage { root = page5, slots = slots5 },
        };

        var dotsRt = MakeRect("PageDots", bottomUi, BC, C, new Vector2(0f, shopUi.dotsHiddenY), new Vector2(92f, 12f));
        var dotList = new List<Image>();
        for (int i = 0; i < 5; i++)
            dotList.Add(MakeImage("Dot" + (i + 1), dotsRt, i == 0 ? pageOn : pageOff, C, C, new Vector2(-32f + 16f * i, 0f),
                                  i == 0 ? new Vector2(12f, 12f) : new Vector2(8f, 8f)));
        shopUi.dots = dotsRt;
        shopUi.dotImages = dotList.ToArray();
        shopUi.dotOn = pageOn;
        shopUi.dotOff = pageOff;
        shopUi.eggIcon = egg;
        shopUi.coinIcon = coin;
        shopUi.weaponIcons = weaponIcons;
        shopUi.fenceIcons = fenceIcons;
        shopUi.shopPoint = new Vector2(shopPos.x, shopBase);

        // ----- order panel (shown next to the parked truck) -----
        var orderRoot = MakePageRoot("OrderPanel", bottomUi);
        var oSlots = new OrderSlotUI[4];
        for (int i = 0; i < 4; i++)
        {
            var bg = MakeImage("OrderSlot" + (i + 1), orderRoot, buttonUI, C, C, new Vector2(x4[i], orderUi.hiddenY), new Vector2(64f, 64f));
            var ic = MakeSized("Icon", bg.transform, wheat, C, new Vector2(0f, 2f), 2f);
            var ct = MakeText("Count", bg.transform, C, C, new Vector2(0f, -44f), new Vector2(64f, 24f), 20, TextAnchor.MiddleCenter, font);
            oSlots[i] = new OrderSlotUI { rect = (RectTransform)bg.transform, bg = bg, icon = ic, count = ct };
        }
        var sendImg = MakeImage("SendButton", orderRoot, sendOrder, C, C, new Vector2(0f, orderUi.sendHiddenY), new Vector2(96f, 32f));
        var totalTxt = MakeText("SendTotal", sendImg.transform, C, new Vector2(0f, 0.5f), new Vector2(54f, 0f), new Vector2(60f, 24f), 20, TextAnchor.MiddleLeft, font);
        orderUi.slots = oSlots;
        orderUi.sendRect = sendImg.rectTransform;
        orderUi.sendImage = sendImg;
        orderUi.totalText = totalTxt;
        orderUi.blueSlot = buttonUI;
        orderUi.redSlot = importantUI;
        orderUi.sendNormal = sendOrder;
        orderUi.sendHover = sendOrder2;
        orderUi.sendFail = sendFail;
        orderUi.tomatoIcon = tomato;
        orderUi.wheatIcon = wheat;
        orderUi.eggIcon = egg;
        orderUi.cornIcon = corn;

        // ----- game over (pause = the main menu, see MenuUI.ShowPause) -----
        var overGo = MakeRect("GameOverPanel", cv, C, C, Vector2.zero, Vector2.zero);
        overGo.anchorMin = Vector2.zero; overGo.anchorMax = Vector2.one; overGo.offsetMin = overGo.offsetMax = Vector2.zero;
        var overImg = overGo.gameObject.AddComponent<Image>();
        overImg.color = new Color(0f, 0f, 0f, 0.6f);
        overImg.raycastTarget = false;
        hud.gameOverText = MakeText("GameOverText", overGo, C, C, Vector2.zero, new Vector2(260f, 300f), 18, TextAnchor.MiddleCenter, font);
        hud.gameOverText.text = "GAME OVER\nTap to restart";
        hud.gameOverPanel = overGo.gameObject;

        // =====================================================================
        // MAIN MENU + SETTINGS (art at x4)
        // =====================================================================
        Canvas menuCanvas;
        var menuGroup = MakeCanvas("MenuCanvas", 50, out menuCanvas);
        var menu = new GameObject("MenuController").AddComponent<MenuUI>();   // always active; the canvas is switched on / off
        Transform mv = menuCanvas.transform;

        // main buttons: 52 x 16 px art at x4 = 208 x 64
        var mainRt = MakeRect("MainButtons", mv, C, C, Vector2.zero, Vector2.zero);
        mainRt.anchorMin = Vector2.zero; mainRt.anchorMax = Vector2.one; mainRt.offsetMin = mainRt.offsetMax = Vector2.zero;
        var mainGroupCg = mainRt.gameObject.AddComponent<CanvasGroup>();
        Vector2 btnSize = new Vector2(208f, 68f);
        var playImg = MakeImage("PlayButton", mainRt, play1, new Vector2(0.5f, 0.57f), C, Vector2.zero, btnSize);
        var setImg = MakeImage("SettingsButton", mainRt, setting1, new Vector2(0.5f, 0.42f), C, Vector2.zero, btnSize);
        var exitImg = MakeImage("ExitButton", mainRt, exit1, new Vector2(0.5f, 0.27f), C, Vector2.zero, btnSize);

        // titles (art at x2): the logo above the main buttons, "PAUSE" in its place in the pause menu,
        // "SETTING" above the settings page (a child of it, so it fades in and out with the page)
        // debug switch at the top of the main menu (999 coins + debug counters, or a normal game with 0 coins)
        var dbgBack = MakeImage("DebugButton", mainRt, null, new Vector2(0.5f, 1f), C, new Vector2(0f, -18f), new Vector2(132f, 26f));
        var dbgText = MakeText("Label", dbgBack.transform, C, C, Vector2.zero, new Vector2(132f, 26f), 18, TextAnchor.MiddleCenter, font);
        menu.debugRect = dbgBack.rectTransform;
        menu.debugText = dbgText;
        menu.debugBack = dbgBack;

        var logoImg = MakeSized("Logo", mainRt, Load("logo"), new Vector2(0.5f, 0.8f), Vector2.zero, 2f);
        var pauseTitleImg = MakeSized("PauseTitle", mainRt, Load("pausetitle"), new Vector2(0.5f, 0.78f), Vector2.zero, 2f);
        pauseTitleImg.gameObject.SetActive(false);
        logoImg.gameObject.AddComponent<HiResTitle>();          // drawn x2.5 on the real screen (sharp)
        pauseTitleImg.gameObject.AddComponent<HiResTitle>().artScale = 3f;

        // settings page: 52 x 81 px art at x4 = 208 x 324
        var panelImg = MakeImage("SettingsPanel", mv, setting, new Vector2(0.5f, 0.482f), C, Vector2.zero, new Vector2(208f, 324f));
        panelImg.preserveAspect = false;
        var panel = panelImg.rectTransform;
        const float S = 4f;

        // the "back" icon sits inside the top-left corner of the frame (art x 4..12, y 3..9), no longer over its edge
        var backBtn = MakeRect("Back", panel, C, C, new Vector2(-70f, 136f), new Vector2(52f, 44f));
        MakeSized("Icon", backBtn, leave, C, Vector2.zero, S);

        MakeSized("MusicIcon", panel, musicIcon, C, new Vector2(-58f, 66f), S);
        var musicMinus = MakeRect("MusicMinus", panel, C, C, new Vector2(-13f, 57f), new Vector2(48f, 48f));
        MakeSized("Icon", musicMinus, decrease, C, Vector2.zero, S);
        var musicPlus = MakeRect("MusicPlus", panel, C, C, new Vector2(71f, 57f), new Vector2(48f, 48f));
        MakeSized("Icon", musicPlus, add, C, Vector2.zero, S);
        var musicText = MakeText("MusicLevel", panel, C, C, new Vector2(29f, 57f), new Vector2(40f, 24f), 18, TextAnchor.MiddleCenter, font);

        MakeSized("SoundIcon", panel, soundIcon, C, new Vector2(-58f, -3f), S);
        var soundMinus = MakeRect("SoundMinus", panel, C, C, new Vector2(-13f, -12f), new Vector2(48f, 48f));
        MakeSized("Icon", soundMinus, decrease, C, Vector2.zero, S);
        var soundPlus = MakeRect("SoundPlus", panel, C, C, new Vector2(71f, -12f), new Vector2(48f, 48f));
        MakeSized("Icon", soundPlus, add, C, Vector2.zero, S);
        var soundText = MakeText("SoundLevel", panel, C, C, new Vector2(29f, -12f), new Vector2(40f, 24f), 18, TextAnchor.MiddleCenter, font);

        var manBtn = MakeRect("ManButton", panel, C, C, new Vector2(-39f, -93f), new Vector2(58f, 54f));
        MakeSized("Icon", manBtn, manIcon, C, Vector2.zero, S);
        var womanBtn = MakeRect("WomanButton", panel, C, C, new Vector2(48f, -93f), new Vector2(58f, 54f));
        MakeSized("Icon", womanBtn, womanIcon, C, Vector2.zero, S);
        var selFrame = MakeSized("SelectedFrame", panel, selectedPlayer, C, new Vector2(-39f, -93f), S);

        menu.menuGroup = menuGroup;
        menu.mainGroup = mainGroupCg;
        menu.settingsPanel = panel.gameObject;
        menu.gameGroup = gameGroup;
        menu.playRect = playImg.rectTransform; menu.playImg = playImg; menu.play1 = play1; menu.play2 = play2;
        menu.settingsRect = setImg.rectTransform; menu.settingsImg = setImg; menu.setting1 = setting1; menu.setting2 = setting2;
        menu.exitRect = exitImg.rectTransform; menu.exitImg = exitImg; menu.exit1 = exit1; menu.exit2 = exit2;
        menu.backRect = backBtn;
        menu.musicMinus = musicMinus; menu.musicPlus = musicPlus; menu.musicText = musicText;
        menu.soundMinus = soundMinus; menu.soundPlus = soundPlus; menu.soundText = soundText;
        menu.manRect = manBtn; menu.womanRect = womanBtn;
        menu.selectedFrame = selFrame.rectTransform;
        menu.logo = logoImg.gameObject;
        menu.pauseTitle = pauseTitleImg.gameObject;
        MakeSized("SettingTitle", panel, Load("settinglogo"), new Vector2(0.5f, 1f), new Vector2(0f, 30f), 2f).gameObject.AddComponent<HiResTitle>();

        // ---------- project settings ----------
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.defaultScreenWidth = 540;
        PlayerSettings.defaultScreenHeight = 960;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        // Android: a valid package name (the default "com.DefaultCompany..." stops the build) and no frame-pacing cap
        PlayerSettings.companyName = "Ali";
        PlayerSettings.productName = "Catchup Farm";
#if UNITY_2021_2_OR_NEWER
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.ali.catchupfarm");
#else
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.ali.catchupfarm");
#endif
        PlayerSettings.Android.optimizedFramePacing = false;

        // ---------- save ----------
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        EditorPrefs.SetInt(PrefKey, Version);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Chicken Defense: scene built (v" + Version + ") -> " + ScenePath + ". Design size 9:16 (288 x 512 px map).");
    }

    static string FindMissing()
    {
        string[] names =
        {
            "world_sky", "world_ground", "world_panel", "controller1", "controller2", "cloud1", "cloud2", "cloud3", "airdrop", "coin", "egg", "dirt", "dirtwithpills", "pillsfrombugs", "bug1", "bug2", "bug3", "repear", "backpack", "backpackui", "logo", "pausetitle", "settinglogo", "turrel1", "turrel2", "turrel3", "turrel1weapon", "turrel2weapon", "turrel3weapon", "turrel1icon", "seedingauto", "wateringauto", "allinone", "seedingauto_icon", "wateringauto_icon", "allinone_icon", "fox2", "fox3", "wolf2", "wolf3", "bear2", "bear3", "rock", "leaves", "oak", "breach",
            "mine", "doll", "shop", "kolode", "truck", "truckback", "woodbox", "ironbox", "chick", "playerman", "playerwoman",
            "fox1", "wolf1", "bear1", "wheat_seed", "pepper_seed", "corn_seed", "water", "wheat", "tomato", "corn", "damage_heart",
            "heartup", "countup", "pause", "opened_page", "unopened_page", "selected_player", "manPlayer", "womanPlayer", "sound", "music",
            "buttonUI", "importantUI", "buttonprice5", "selectionPlace", "trap1", "trap2", "play1", "play2", "setting", "setting1", "setting2",
            "exit1", "exit2", "sendorder", "sendorder2", "failedsendorder", "leave", "add", "decrease",
            "woodfence", "stonefence", "copperfence", "ironfence", "goldfence", "woodup", "stoneup", "copperup", "ironup",
            "weapon1", "wheat1", "wheat2", "wheat3", "wheat4", "tomato1", "tomato2", "tomato3", "tomato4", "corn1", "corn2", "corn3", "corn4"
        };
        foreach (var n in names) if (Load(n) == null) return n;
        return null;
    }
}
