using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Сборщик проекта: меню Task7 -> "Собрать префабы и уровни".
// 1) настраивает импорт картинок, 2) создаёт префабы механизмов в Assets/Prefabs,
// 3) создаёт сцены MainMenu, Level1..Level3 из этих префабов, 4) прописывает сцены в Build Settings.
// После сборки уровни — обычные сцены: их можно править мышкой, двигать объекты, добавлять новые префабы.
// Повторный запуск ПЕРЕЗАПИШЕТ префабы и сцены (ручные правки в них пропадут).
public static class Task7Builder
{
    const string SpritesDir = "Assets/Art/Sprites/";
    const string UiDir = "Assets/Resources/UI/";
    const string PrefabsDir = "Assets/Prefabs/";
    const string ScenesDir = "Assets/Scenes/";
    const string DataDir = "Assets/Data/";

    static Material spriteMaterial;
    static GameObject pBall, pBlock, pRamp, pWeight, pPlate, pGate, pGoal, pStar, pLever;

    static readonly Color BgColor = new Color(0.09f, 0.16f, 0.29f);

    [MenuItem("Task7/Собрать префабы и уровни")]
    public static void BuildAll()
    {
        if (!EditorUtility.DisplayDialog("Task7",
                "Будут созданы (или перезаписаны) префабы в Assets/Prefabs и сцены MainMenu, Level1, Level2, Level3.\n\n" +
                "Если вы уже правили эти сцены вручную, правки пропадут. Продолжить?", "Собрать", "Отмена"))
            return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        foreach (var dir in new[] { PrefabsDir, ScenesDir, DataDir }) Directory.CreateDirectory(dir);
        AssetDatabase.Refresh();

        ConfigureTextures();
        spriteMaterial = FindSpriteMaterial();
        BuildPrefabs();

        var list = BuildLevelList();
        BuildMenuScene(list);
        BuildLevel1(list);
        BuildLevel2(list);
        BuildLevel3(list);

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(ScenesDir + "MainMenu.unity", true),
            new EditorBuildSettingsScene(ScenesDir + "Level1.unity", true),
            new EditorBuildSettingsScene(ScenesDir + "Level2.unity", true),
            new EditorBuildSettingsScene(ScenesDir + "Level3.unity", true),
        };

        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(ScenesDir + "MainMenu.unity");
        EditorUtility.DisplayDialog("Task7", "Готово! Открыта сцена MainMenu — нажмите Play.", "OK");
    }

    // ---------------- импорт картинок ----------------

    static void ConfigureTextures()
    {
        // имя, пикселей на единицу, рамка 9-slice (лево, низ, право, верх)
        ConfigSprite("background", 100, Vector4.zero);
        ConfigSprite("stone", 64, new Vector4(4, 4, 4, 4));
        ConfigSprite("plank", 100, new Vector4(10, 8, 10, 8));
        ConfigSprite("metal", 100, new Vector4(6, 10, 6, 10));
        ConfigSprite("crate", 128, Vector4.zero);
        ConfigSprite("ball", 128, Vector4.zero);
        ConfigSprite("plate", 100, new Vector4(5, 4, 5, 4));
        ConfigSprite("goal", 64, new Vector4(12, 12, 12, 12));
        ConfigSprite("star", 128, Vector4.zero);
        ConfigSprite("pixel", 8, Vector4.zero);

        foreach (var name in new[] { "panel", "bar", "button", "button_hover", "button_active", "star_full", "star_empty" })
        {
            var ti = AssetImporter.GetAtPath(UiDir + name + ".png") as TextureImporter;
            if (ti == null) { Debug.LogError("Нет текстуры " + UiDir + name + ".png"); continue; }
            ti.textureType = TextureImporterType.Default;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.filterMode = FilterMode.Bilinear;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.SaveAndReimport();
        }
    }

    static void ConfigSprite(string name, float ppu, Vector4 border)
    {
        string path = SpritesDir + name + ".png";
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) { Debug.LogError("Нет картинки " + path); return; }
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.filterMode = FilterMode.Bilinear;
        ti.textureCompression = TextureImporterCompression.Uncompressed;

        var s = new TextureImporterSettings();
        ti.ReadTextureSettings(s);
        s.spritePixelsPerUnit = ppu;
        s.spriteBorder = border;
        s.spriteMeshType = SpriteMeshType.FullRect;   // нужно для режимов Sliced/Tiled
        s.spriteAlignment = (int)SpriteAlignment.Center;
        ti.SetTextureSettings(s);
        ti.SaveAndReimport();
    }

    static Sprite S(string name)
    {
        var sp = AssetDatabase.LoadAssetAtPath<Sprite>(SpritesDir + name + ".png");
        if (sp == null) Debug.LogError("Не найден спрайт " + name);
        return sp;
    }

    static Material FindSpriteMaterial()
    {
        // Неосвещаемый материал: спрайты видны без источников 2D-света (URP), иначе — стандартный.
        var m = AssetDatabase.LoadAssetAtPath<Material>(
            "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
        if (m == null) m = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
        return m;
    }

    // ---------------- префабы ----------------

    static GameObject NewSprite(string name, string sprite, SpriteDrawMode mode, int order, Transform parent = null)
    {
        var go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = S(sprite);
        sr.drawMode = mode;
        sr.sortingOrder = order;
        if (mode == SpriteDrawMode.Tiled) sr.tileMode = SpriteTileMode.Continuous;
        if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
        return go;
    }

    static ResizableBlock Resizable(GameObject go, Vector2 size, bool collider)
    {
        if (collider) go.AddComponent<BoxCollider2D>();
        var rb = go.AddComponent<ResizableBlock>();
        rb.size = size;
        rb.Apply();
        return rb;
    }

    static void Label(GameObject go, string text, Vector2 offset)
    {
        var l = go.AddComponent<WorldLabel>();
        l.text = text;
        l.offset = offset;
    }

    static GameObject SavePrefab(GameObject go, string name)
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabsDir + name + ".prefab");
        Object.DestroyImmediate(go);
        return prefab;
    }

    static void BuildPrefabs()
    {
        // Шар
        var ballMat = new PhysicsMaterial2D("BallMaterial") { friction = 0.2f, bounciness = 0.2f };
        AssetDatabase.DeleteAsset(DataDir + "BallMaterial.physicsMaterial2D");
        AssetDatabase.CreateAsset(ballMat, DataDir + "BallMaterial.physicsMaterial2D");

        var go = NewSprite("Ball", "ball", SpriteDrawMode.Simple, 10);
        go.transform.localScale = new Vector3(0.7f, 0.7f, 1);
        var cc = go.AddComponent<CircleCollider2D>();
        cc.radius = 0.5f;
        cc.sharedMaterial = ballMat;
        var rb = go.AddComponent<Rigidbody2D>();
        rb.mass = 1f;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        go.AddComponent<Ball>();
        Label(go, "Шар", new Vector2(0, 0.7f));
        pBall = SavePrefab(go, "Ball");

        // Статичный блок (пол, стены, полки) — бетон, повторяющийся узор
        go = NewSprite("Block", "stone", SpriteDrawMode.Tiled, 0);
        Resizable(go, new Vector2(2, 1), true);
        pBlock = SavePrefab(go, "Block");

        // Поворотная балка
        go = NewSprite("Ramp", "plank", SpriteDrawMode.Sliced, 2);
        Resizable(go, new Vector2(4.2f, 0.3f), true);
        go.AddComponent<RotatablePlatform>();
        Label(go, "Балка", new Vector2(0, 0.6f));
        pRamp = SavePrefab(go, "Ramp");

        // Груз
        go = NewSprite("Weight", "crate", SpriteDrawMode.Simple, 4);
        go.AddComponent<BoxCollider2D>().size = Vector2.one;
        rb = go.AddComponent<Rigidbody2D>();
        rb.mass = 5f;
        go.AddComponent<DraggableWeight>();
        Label(go, "Груз", new Vector2(0, 0.85f));
        pWeight = SavePrefab(go, "Weight");

        // Нажимная плита (без коллайдера: груз лежит на полу, плита только "чувствует" его)
        go = NewSprite("PressurePlate", "plate", SpriteDrawMode.Sliced, 3);
        Resizable(go, new Vector2(1.6f, 0.16f), false);
        go.AddComponent<PressurePlate>();
        Label(go, "Плита", new Vector2(0, -0.45f));
        pPlate = SavePrefab(go, "PressurePlate");

        // Ворота
        go = NewSprite("Gate", "metal", SpriteDrawMode.Sliced, 3);
        Resizable(go, new Vector2(0.4f, 5f), true);
        rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        go.AddComponent<Gate>();
        Label(go, "Ворота", new Vector2(0, 2.8f));
        pGate = SavePrefab(go, "Gate");

        // Корзина-цель
        go = NewSprite("Goal", "goal", SpriteDrawMode.Sliced, -1);
        go.GetComponent<SpriteRenderer>().color = new Color(0.45f, 1f, 0.55f, 1f);
        Resizable(go, new Vector2(3.3f, 3f), true);
        go.GetComponent<BoxCollider2D>().isTrigger = true;
        go.AddComponent<GoalZone>();
        Label(go, "Корзина", new Vector2(0, 1.75f));
        pGoal = SavePrefab(go, "Goal");

        // Звезда
        go = NewSprite("Star", "star", SpriteDrawMode.Simple, 6);
        go.transform.localScale = new Vector3(0.8f, 0.8f, 1);
        var sc = go.AddComponent<CircleCollider2D>();
        sc.radius = 0.45f;
        sc.isTrigger = true;
        go.AddComponent<StarPickup>();
        pStar = SavePrefab(go, "Star");

        // Рычаг-мост: стойка (не вращается) + балка на шарнире.
        // Точка шарнира = позиция корня. Короткое плечо слева (2), длинное справа (4.9).
        var root = new GameObject("Lever");
        var post = NewSprite("Post", "metal", SpriteDrawMode.Sliced, 1, root.transform);
        post.GetComponent<SpriteRenderer>().color = new Color(0.6f, 0.65f, 0.75f);
        post.transform.localPosition = new Vector3(0, -1.85f, 0);
        Resizable(post, new Vector2(0.35f, 3.4f), false);

        var beam = new GameObject("Beam");
        beam.transform.SetParent(root.transform, false);
        beam.transform.localRotation = Quaternion.Euler(0, 0, -40f);   // без груза длинное плечо опущено
        rb = beam.AddComponent<Rigidbody2D>();
        rb.mass = 1f;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        var hinge = beam.AddComponent<HingeJoint2D>();
        hinge.anchor = Vector2.zero;
        hinge.autoConfigureConnectedAnchor = true;
        hinge.useLimits = false;
        beam.AddComponent<LeverBeam>();

        var arm = NewSprite("Arm", "plank", SpriteDrawMode.Sliced, 2, beam.transform);
        arm.transform.localPosition = new Vector3(1.45f, 0, 0);
        Resizable(arm, new Vector2(6.9f, 0.3f), true);

        var lip = NewSprite("Lip", "pixel", SpriteDrawMode.Simple, 2, beam.transform);
        lip.GetComponent<SpriteRenderer>().color = new Color(0.35f, 0.22f, 0.1f);
        lip.transform.localPosition = new Vector3(-1.94f, 0.27f, 0);
        lip.transform.localScale = new Vector3(0.12f, 0.3f, 1);
        lip.AddComponent<BoxCollider2D>().size = Vector2.one;

        var bump = NewSprite("Bump", "pixel", SpriteDrawMode.Simple, 2, beam.transform);
        bump.GetComponent<SpriteRenderer>().color = new Color(0.35f, 0.22f, 0.1f);
        bump.transform.localPosition = new Vector3(0.4f, 0.25f, 0);
        bump.transform.localScale = new Vector3(0.2f, 0.22f, 1);
        bump.AddComponent<BoxCollider2D>().size = Vector2.one;

        Label(root, "Рычаг", new Vector2(0, 0.9f));
        pLever = SavePrefab(root, "Lever");
    }

    // ---------------- сцены ----------------

    static LevelList BuildLevelList()
    {
        string path = DataDir + "LevelList.asset";
        AssetDatabase.DeleteAsset(path);
        var list = ScriptableObject.CreateInstance<LevelList>();
        list.menuScene = "MainMenu";
        list.levels.Add(new LevelInfo { sceneName = "Level1", title = "Балка" });
        list.levels.Add(new LevelInfo { sceneName = "Level2", title = "Ворота и груз" });
        list.levels.Add(new LevelInfo { sceneName = "Level3", title = "Рычаг-мост" });
        AssetDatabase.CreateAsset(list, path);
        return list;
    }

    static void NewScene()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 7f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = BgColor;
        camGo.transform.position = new Vector3(0, 0.8f, -10);   // сверху остаётся полоса под панель
        camGo.AddComponent<AudioListener>();

        var bg = NewSprite("Background", "background", SpriteDrawMode.Simple, -100);
        bg.transform.position = new Vector3(0, 0.8f, 0);
        bg.transform.localScale = new Vector3(2.05f, 2.05f, 1);
    }

    static void SaveScene(string name)
    {
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ScenesDir + name + ".unity");
    }

    // Поставить префаб на сцену. size — для объектов с ResizableBlock.
    static GameObject Place(GameObject prefab, Transform parent, string name, Vector2 pos, float angle = 0, Vector2? size = null)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.name = name;
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, 0, angle));
        if (size.HasValue)
        {
            var rb = go.GetComponent<ResizableBlock>();
            if (rb != null) { rb.size = size.Value; rb.Apply(); }
        }
        Record(go);
        return go;
    }

    // Сохранить изменения экземпляра префаба в сцене.
    static void Record(GameObject go)
    {
        foreach (var c in go.GetComponents<Component>())
            PrefabUtility.RecordPrefabInstancePropertyModifications(c);
    }

    static void SetLabel(GameObject go, string text)
    {
        var l = go.GetComponent<WorldLabel>();
        if (l == null) return;
        l.text = text;
        Record(go);
    }

    // Общая часть уровней: менеджер, пол, стены, стартовая полка, шар.
    static GameManager LevelBase(LevelList list, float setupLimit, string hint, out Transform level)
    {
        NewScene();

        var gmGo = new GameObject("GameManager");
        var gm = gmGo.AddComponent<GameManager>();
        gm.tools = gmGo.AddComponent<PlayerTools>();
        gm.levelList = list;
        gm.setupTimeLimit = setupLimit;
        gm.hint = hint;

        level = new GameObject("Level").transform;
        Place(pBlock, level, "Ground", new Vector2(0, -5.75f), 0, new Vector2(22, 0.5f));
        Place(pBlock, level, "WallLeft", new Vector2(-10.75f, 0), 0, new Vector2(0.5f, 12));
        Place(pBlock, level, "WallRight", new Vector2(10.75f, 0), 0, new Vector2(0.5f, 12));
        Place(pBlock, level, "StartShelf", new Vector2(-8f, 4f), -12, new Vector2(3.2f, 0.3f));
        Place(pBlock, level, "StartStopper", new Vector2(-9.5f, 4.6f), 0, new Vector2(0.2f, 1f));

        gm.ball = Place(pBall, level, "Ball", new Vector2(-8.8f, 4.8f)).GetComponent<Ball>();
        return gm;
    }

    static void BuildMenuScene(LevelList list)
    {
        NewScene();
        var menu = new GameObject("MainMenu").AddComponent<MainMenu>();
        menu.levelList = list;
        SaveScene("MainMenu");
    }

    // Уровень 1: одна балка.
    static void BuildLevel1(LevelList list)
    {
        LevelBase(list, 5f,
            "Кликните по балке и поверните её (Q/E или колесо), чтобы шар скатился вправо. Затем Space.",
            out var level);

        var ramp = Place(pRamp, level, "Ramp1", new Vector2(-4f, 2.2f), 15, new Vector2(4.2f, 0.3f));
        SetLabel(ramp, "Балка");

        Place(pGoal, level, "Goal", new Vector2(6.25f, -4f), 0, new Vector2(8.5f, 3f));
        Place(pBlock, level, "GoalRim", new Vector2(2f, -5.2f), 0, new Vector2(0.15f, 0.6f));
        Place(pStar, level, "Star", new Vector2(1.4f, -0.3f));
        SaveScene("Level1");
    }

    // Уровень 2: две балки, груз, плита, ворота.
    static void BuildLevel2(LevelList list)
    {
        LevelBase(list, 10f,
            "Поверните обе балки и перетащите груз на красную плиту — она откроет ворота.",
            out var level);

        SetLabel(Place(pRamp, level, "Ramp1", new Vector2(-4f, 2.2f), 15, new Vector2(4.2f, 0.3f)), "Балка 1");
        SetLabel(Place(pRamp, level, "Ramp2", new Vector2(1.6f, -0.8f), 10, new Vector2(4.6f, 0.3f)), "Балка 2");

        var gate = Place(pGate, level, "Gate", new Vector2(6.6f, -3f), 0, new Vector2(0.4f, 5f)).GetComponent<Gate>();
        var plate = Place(pPlate, level, "PressurePlate", new Vector2(-7f, -5.42f), 0, new Vector2(1.6f, 0.16f))
            .GetComponent<PressurePlate>();
        plate.gate = gate;
        PrefabUtility.RecordPrefabInstancePropertyModifications(plate);

        Place(pWeight, level, "Weight", new Vector2(-2.5f, -5f));
        Place(pGoal, level, "Goal", new Vector2(8.85f, -4f), 0, new Vector2(3.3f, 3f));
        Place(pBlock, level, "GoalRim", new Vector2(7.2f, -5.2f), 0, new Vector2(0.15f, 0.6f));
        Place(pStar, level, "Star", new Vector2(4.9f, -1.9f));
        SaveScene("Level2");
    }

    // Уровень 3: рычаг-мост через яму к возвышению с корзиной.
    static void BuildLevel3(LevelList list)
    {
        LevelBase(list, 10f,
            "Мост — это рычаг. Положите груз на его короткое левое плечо, чтобы мост поднялся, и настройте балку.",
            out var level);

        SetLabel(Place(pRamp, level, "Ramp1", new Vector2(-4f, 2.2f), 15, new Vector2(4.2f, 0.3f)), "Балка");

        // Шарнир рычага в точке (1, -2). Опора под коротким плечом держит мост горизонтально.
        Place(pLever, level, "Lever", new Vector2(1f, -2f));
        Place(pBlock, level, "LeverSupport", new Vector2(-0.75f, -3.825f), 0, new Vector2(0.4f, 3.35f));

        // Возвышение с корзиной справа.
        Place(pBlock, level, "Plateau", new Vector2(8.25f, -3.75f), 0, new Vector2(4.5f, 3.5f));
        Place(pGoal, level, "Goal", new Vector2(8.6f, -0.9f), 0, new Vector2(3.6f, 2.2f));

        Place(pWeight, level, "Weight", new Vector2(-5.5f, -5f));
        Place(pStar, level, "Star", new Vector2(3.8f, -1.2f));
        SaveScene("Level3");
    }
}
