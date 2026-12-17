using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Сборщик проекта: меню Task7 -> "Собрать префабы и уровни".
// 1) настраивает импорт картинок, 2) создаёт префабы механизмов в Assets/Prefabs,
// 3) создаёт сцены MainMenu, Level1..Level6 из этих префабов, 4) прописывает сцены в Build Settings.
// После сборки уровни — обычные сцены: их можно править мышкой, двигать объекты, добавлять новые префабы.
// Повторный запуск ПЕРЕЗАПИШЕТ префабы и сцены (ручные правки в них пропадут).
public static class Task7Builder
{
    const string SpritesDir = "Assets/Art/Sprites/";
    const string UiDir = "Assets/Resources/UI/";
    const string FxDir = "Assets/Resources/Fx/";
    const string PrefabsDir = "Assets/Prefabs/";
    const string ScenesDir = "Assets/Scenes/";
    const string DataDir = "Assets/Data/";

    static Material spriteMaterial;
    static GameObject pBall, pBlock, pRamp, pWeight, pPlate, pGate, pGoal, pStar, pLever, pSwitch, pVent, pTubeIn, pTubeOut, pPipe,
        pConveyor, pTrampoline;

    // Цвет камеры под фоном (виден только на очень широких экранах) — средний цвет пастельного фона.
    static readonly Color[] BgColors =
    {
        new Color(0.88f, 0.80f, 0.84f), new Color(0.89f, 0.82f, 0.85f), new Color(0.76f, 0.87f, 0.90f),
        new Color(0.98f, 0.83f, 0.74f), new Color(0.82f, 0.84f, 0.96f), new Color(0.96f, 0.83f, 0.89f),
        new Color(0.85f, 0.82f, 0.82f),
    };

    [MenuItem("Task7/Собрать префабы и уровни")]
    public static void BuildAll()
    {
        if (!EditorUtility.DisplayDialog("Task7",
                "Будут созданы (или перезаписаны) префабы в Assets/Prefabs и сцены MainMenu, Level1–Level6.\n\n" +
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
        BuildLevel4(list);
        BuildLevel5(list);
        BuildLevel6(list);

        var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>
        {
            new EditorBuildSettingsScene(ScenesDir + "MainMenu.unity", true)
        };
        foreach (var l in list.levels) scenes.Add(new EditorBuildSettingsScene(ScenesDir + l.sceneName + ".unity", true));
        EditorBuildSettings.scenes = scenes.ToArray();

        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(ScenesDir + "MainMenu.unity");
        EditorUtility.DisplayDialog("Task7", "Готово! Открыта сцена MainMenu — нажмите Play.", "OK");
    }

    // ---------------- импорт картинок ----------------

    static void ConfigureTextures()
    {
        // имя, пикселей на единицу, рамка 9-slice (лево, низ, право, верх)
        const float P32 = 640f / 3f;   // 213.33: рамка 32 px = 0.15 ед. — у деталей толщиной 0.3 получаются капсулы
        for (int i = 0; i <= 6; i++) ConfigSprite("background_" + i, 100, Vector4.zero);
        ConfigSprite("block", P32, new Vector4(32, 32, 32, 32));
        ConfigSprite("plank", P32, new Vector4(32, 31, 32, 31));   // 1 px по центру остаётся для растяжения
        ConfigSprite("conveyor", P32, new Vector4(32, 31, 32, 31));
        ConfigSprite("gate", 160, new Vector4(31, 32, 31, 32));
        ConfigSprite("crate", 256, Vector4.zero);
        ConfigSprite("ball", 256, Vector4.zero);
        ConfigSprite("plate", 200, new Vector4(16, 15, 16, 15));
        ConfigSprite("goal", 128, new Vector4(32, 32, 32, 32));
        ConfigSprite("star", 256, Vector4.zero);
        ConfigSprite("pixel", 8, Vector4.zero);
        ConfigSprite("hub", 256, Vector4.zero);
        ConfigSprite("lamp", 256, Vector4.zero);
        ConfigSprite("vent", 200, new Vector4(24, 23, 24, 23));
        ConfigSprite("tube_mouth", 128, Vector4.zero);
        ConfigSprite("pipe", 128, new Vector4(31, 32, 31, 32));
        ConfigSprite("chevron", 400, Vector4.zero);
        ConfigSprite("trampoline", 320, Vector4.zero);   // 512x128 = 1.6 x 0.4 ед.
        ConfigSprite("arrow", 160, Vector4.zero);

        // Картинки интерфейса и эффектов грузятся из Resources как текстуры; спрайты из них делает код.
        var runtimeTextures = new System.Collections.Generic.List<string>();
        foreach (var dir in new[] { UiDir, FxDir })
            foreach (var file in Directory.GetFiles(dir, "*.png"))
                runtimeTextures.Add(file.Replace('\\', '/'));

        foreach (var path in runtimeTextures)
        {
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) { Debug.LogError("Нет текстуры " + path); continue; }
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

    static void Shadowed(GameObject go, SpriteRenderer source = null)
    {
        var d = go.AddComponent<DropShadow>();
        d.source = source;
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
        Shadowed(go);
        Label(go, "Шар", new Vector2(0, 0.45f));
        pBall = SavePrefab(go, "Ball");

        // Статичный блок (пол, стены, полки): тёмно-синий, скруглённые углы (9-slice)
        go = NewSprite("Block", "block", SpriteDrawMode.Sliced, 0);
        Resizable(go, new Vector2(2, 1), true);
        Shadowed(go);
        pBlock = SavePrefab(go, "Block");

        // Поворотная балка
        go = NewSprite("Ramp", "plank", SpriteDrawMode.Sliced, 2);
        Resizable(go, new Vector2(4.2f, 0.3f), true);
        go.AddComponent<RotatablePlatform>();
        Shadowed(go);
        Label(go, "Балка · поворот Q/E или колесом", new Vector2(0, 0.45f));
        pRamp = SavePrefab(go, "Ramp");

        // Груз
        go = NewSprite("Weight", "crate", SpriteDrawMode.Simple, 4);
        go.AddComponent<BoxCollider2D>().size = Vector2.one;
        rb = go.AddComponent<Rigidbody2D>();
        rb.mass = 5f;
        go.AddComponent<DraggableWeight>();
        Shadowed(go);
        Label(go, "Груз · перетащите мышью", new Vector2(0, 0.65f));
        pWeight = SavePrefab(go, "Weight");

        // Нажимная плита (без коллайдера: груз лежит на полу, плита только "чувствует" его)
        go = NewSprite("PressurePlate", "plate", SpriteDrawMode.Sliced, 3);
        Resizable(go, new Vector2(1.6f, 0.16f), false);
        go.AddComponent<PressurePlate>();
        Label(go, "Плита · откроет ворота под грузом", new Vector2(0, 0.3f));
        pPlate = SavePrefab(go, "PressurePlate");

        // Ворота
        go = NewSprite("Gate", "gate", SpriteDrawMode.Sliced, 3);
        Resizable(go, new Vector2(0.4f, 5f), true);
        rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        go.AddComponent<Gate>();
        Shadowed(go);
        Label(go, "Ворота", new Vector2(0, 0.5f));
        pGate = SavePrefab(go, "Gate");

        // Корзина-цель
        go = NewSprite("Goal", "goal", SpriteDrawMode.Sliced, -1);
        Resizable(go, new Vector2(3.3f, 3f), true);
        go.GetComponent<BoxCollider2D>().isTrigger = true;
        go.AddComponent<GoalZone>();
        Label(go, "Корзина · сюда нужен шар", new Vector2(0, 0.2f));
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
        var post = NewSprite("Post", "block", SpriteDrawMode.Sliced, 1, root.transform);
        post.transform.localPosition = new Vector3(0, -1.85f, 0);
        Resizable(post, new Vector2(0.35f, 3.4f), false);

        var beam = new GameObject("Beam");
        beam.transform.SetParent(root.transform, false);
        beam.transform.localRotation = Quaternion.Euler(0, 0, -40f);   // без груза длинное плечо опущено
        rb = beam.AddComponent<Rigidbody2D>();
        rb.mass = 0.6f;   // лёгкий мост: груз в люльке надёжно перевешивает шар на длинном плече
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        var hinge = beam.AddComponent<HingeJoint2D>();
        hinge.anchor = Vector2.zero;
        hinge.autoConfigureConnectedAnchor = true;
        hinge.useLimits = false;
        beam.AddComponent<LeverBeam>();

        var arm = NewSprite("Arm", "block", SpriteDrawMode.Sliced, 2, beam.transform);
        arm.transform.localPosition = new Vector3(1.45f, 0, 0);
        Resizable(arm, new Vector2(6.9f, 0.3f), true);

        // "Люлька" для груза на коротком плече: два бортика. Груз, брошенный на опущенный мост,
        // съезжает к правому бортику и остаётся у конца плеча — там его вес поднимает мост.
        // Положение бортиков и масса балки (0.6) проверены моделированием в Box2D (Tools/sim_levels.py).
        var lip = NewSprite("Lip", "block", SpriteDrawMode.Sliced, 2, beam.transform);
        lip.transform.localPosition = new Vector3(-1.94f, 0.4f, 0);
        Resizable(lip, new Vector2(0.12f, 0.5f), true);

        var stopper = NewSprite("Stopper", "block", SpriteDrawMode.Sliced, 2, beam.transform);
        stopper.transform.localPosition = new Vector3(-0.7f, 0.45f, 0);
        Resizable(stopper, new Vector2(0.12f, 0.6f), true);

        Label(root, "Рычаг", new Vector2(0, 0.9f));
        pLever = SavePrefab(root, "Lever");

        // Стрелка: коралловая доска с двумя положениями + ось с лампой (серая — выкл, мятная — вкл).
        go = NewSprite("Switch", "plank", SpriteDrawMode.Sliced, 2);
        Resizable(go, new Vector2(2.6f, 0.3f), true);
        var sw = go.AddComponent<ToggleSwitch>();
        var hub = NewSprite("Hub", "hub", SpriteDrawMode.Simple, 3, go.transform);
        hub.transform.localScale = new Vector3(0.9f, 0.9f, 1);
        var lamp = NewSprite("Lamp", "lamp", SpriteDrawMode.Simple, 4, go.transform);
        sw.lamp = lamp.GetComponent<SpriteRenderer>();
        Shadowed(go);
        Label(go, "Стрелка · клик перекидывает", new Vector2(0, 0.45f));
        pSwitch = SavePrefab(go, "Switch");

        // Паровой клапан: решётка на полу (триггер — по ней кликают) + лампа; столб пара задаётся на уровне.
        go = NewSprite("SteamVent", "vent", SpriteDrawMode.Sliced, 3);
        Resizable(go, new Vector2(2.8f, 0.24f), true);
        go.GetComponent<BoxCollider2D>().isTrigger = true;
        var vent = go.AddComponent<SteamVent>();
        lamp = NewSprite("Lamp", "lamp", SpriteDrawMode.Simple, 4, go.transform);
        lamp.transform.localScale = new Vector3(1.4f, 1.4f, 1);
        vent.lamp = lamp.GetComponent<SpriteRenderer>();
        Shadowed(go);
        Label(go, "Паровой клапан · клик включает", new Vector2(0, 0.35f));
        pVent = SavePrefab(go, "SteamVent");

        // Пневмотруба: вход (триггер + раструб), выход (раструб), труба между ними (декор).
        go = new GameObject("TubeIn");
        go.AddComponent<BoxCollider2D>().isTrigger = true;
        Resizable(go, new Vector2(1.6f, 1.4f), false);
        go.AddComponent<PneumaticTube>();
        var mouth = NewSprite("Mouth", "tube_mouth", SpriteDrawMode.Simple, 1, go.transform);
        mouth.transform.localScale = new Vector3(1.3f, 1.3f, 1);
        Label(go, "Пневмотруба", new Vector2(0, 0.8f));
        pTubeIn = SavePrefab(go, "TubeIn");

        go = NewSprite("TubeOut", "tube_mouth", SpriteDrawMode.Simple, 1);
        go.transform.localScale = new Vector3(0.9f, 0.9f, 1);
        pTubeOut = SavePrefab(go, "TubeOut");

        go = NewSprite("Pipe", "pipe", SpriteDrawMode.Sliced, -5);
        Resizable(go, new Vector2(0.5f, 4f), false);
        pPipe = SavePrefab(go, "Pipe");

        // Конвейер: лента с бегущими шевронами, клик меняет направление.
        go = NewSprite("Conveyor", "conveyor", SpriteDrawMode.Sliced, 2);
        Resizable(go, new Vector2(6f, 0.3f), true);
        var belt = go.AddComponent<ConveyorBelt>();
        belt.chevronSprite = S("chevron");
        Shadowed(go);
        Label(go, "Конвейер · клик меняет направление", new Vector2(0, 0.45f));
        pConveyor = SavePrefab(go, "Conveyor");

        // Батут: коллайдер на корне, картинка — дочерняя (сжимается при отскоке), стрелка показывает направление.
        go = new GameObject("Trampoline");
        go.AddComponent<BoxCollider2D>().size = new Vector2(1.6f, 0.3f);
        var tr = go.AddComponent<Trampoline>();
        var visual = NewSprite("Visual", "trampoline", SpriteDrawMode.Simple, 3, go.transform);
        visual.transform.localPosition = new Vector3(0, -0.02f, 0);
        tr.visual = visual.transform;
        var arrow = NewSprite("Arrow", "arrow", SpriteDrawMode.Simple, 8, go.transform);
        arrow.transform.localPosition = new Vector3(0, 0.85f, 0);
        arrow.transform.localScale = new Vector3(0.9f, 0.9f, 1);
        tr.arrow = arrow.GetComponent<SpriteRenderer>();
        tr.arrow.color = new Color(Palette.Coral.r, Palette.Coral.g, Palette.Coral.b, 0.9f);
        Shadowed(go, visual.GetComponent<SpriteRenderer>());
        Label(go, "Батут · клик меняет наклон", new Vector2(0, 0.45f));
        pTrampoline = SavePrefab(go, "Trampoline");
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
        list.levels.Add(new LevelInfo { sceneName = "Level3", title = "Стрелка" });
        list.levels.Add(new LevelInfo { sceneName = "Level4", title = "Батут и конвейер" });
        list.levels.Add(new LevelInfo { sceneName = "Level5", title = "Стрелки и пневмопочта" });
        list.levels.Add(new LevelInfo { sceneName = "Level6", title = "Паровой подъёмник" });
        AssetDatabase.CreateAsset(list, path);
        return list;
    }

    // Пустая сцена: камера и пастельный фон (у каждого уровня свой, 0 — меню).
    static void NewScene(int bg)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 7.4f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = BgColors[Mathf.Clamp(bg, 0, BgColors.Length - 1)];
        camGo.transform.position = new Vector3(0, 0.4f, -10);   // пол — над подсказкой, верх стен — под плашками интерфейса
        camGo.AddComponent<AudioListener>();

        var back = NewSprite("Background", "background_" + Mathf.Clamp(bg, 0, 6), SpriteDrawMode.Simple, -100);
        back.transform.position = new Vector3(0, 0.4f, 0);
        back.transform.localScale = new Vector3(1.45f, 1.45f, 1);   // 1920x1080 при 100 px/ед. с запасом на тряску камеры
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
    static GameManager LevelBase(LevelList list, int number, float setupLimit, string hint, out Transform level)
    {
        NewScene(number);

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
        NewScene(0);
        var menu = new GameObject("MainMenu").AddComponent<MainMenu>();
        menu.levelList = list;
        SaveScene("MainMenu");
    }

    // Уровень 1: одна балка.
    static void BuildLevel1(LevelList list)
    {
        LevelBase(list, 1, 5f,
            "Кликните по коралловой балке и поверните её (Q/E или колесо), чтобы шар скатился вправо. Затем Space.",
            out var level);

        Place(pRamp, level, "Ramp1", new Vector2(-4f, 2.2f), 15, new Vector2(4.2f, 0.3f));

        Place(pGoal, level, "Goal", new Vector2(6.25f, -4f), 0, new Vector2(8.5f, 3f));
        Place(pBlock, level, "GoalRim", new Vector2(2f, -5.2f), 0, new Vector2(0.15f, 0.6f));
        Place(pStar, level, "Star", new Vector2(1.4f, -0.3f));
        SaveScene("Level1");
    }

    // Уровень 2: две балки, груз, плита, ворота.
    static void BuildLevel2(LevelList list)
    {
        LevelBase(list, 2, 10f,
            "Поверните обе балки и перетащите груз на плиту — она откроет ворота.",
            out var level);

        SetLabel(Place(pRamp, level, "Ramp1", new Vector2(-4f, 2.2f), 15, new Vector2(4.2f, 0.3f)), "Балка 1 · поворот Q/E или колесом");
        SetLabel(Place(pRamp, level, "Ramp2", new Vector2(1.6f, -0.8f), 10, new Vector2(4.6f, 0.3f)), "Балка 2 · поворот Q/E или колесом");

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

    // Уровень 3: знакомство со стрелкой. Одно действие — клик по стрелке: она встаёт заслонкой,
    // шар отскакивает назад и по нижнему жёлобу катится влево через звезду в корзину.
    // Без клика шар уходит вправо в тупик. Проверено в Box2D: Tools/sim_levels.py (LEVEL3).
    static void BuildLevel3(LevelList list)
    {
        LevelBase(list, 3, 4f,
            "Кликните по стрелке — она перекинется и отправит шар назад, влево к корзине. Затем Space.",
            out var level);

        Place(pBlock, level, "Chute", new Vector2(-4.2f, 2.3f), -10, new Vector2(5f, 0.3f));
        Place(pBlock, level, "LowerChute", new Vector2(-2.7f, -2f), 14, new Vector2(7.4f, 0.3f));
        Place(pBlock, level, "DeadEndStop", new Vector2(6f, -5f), 0, new Vector2(0.3f, 1f));

        PlaceSwitch(level, "Switch1", "Стрелка · клик перекидывает", new Vector2(0.6f, 0.6f), -25, 60, 3f);

        Place(pGoal, level, "Goal", new Vector2(-8.2f, -4.3f), 0, new Vector2(4.2f, 2.4f));
        Place(pStar, level, "Star", new Vector2(-3f, -1.55f));
        SaveScene("Level3");
    }

    static ToggleSwitch PlaceSwitch(Transform level, string name, string label, Vector2 pos, float offAngle, float onAngle,
        float length = 2.6f)
    {
        var go = Place(pSwitch, level, name, pos, offAngle, new Vector2(length, 0.3f));
        var sw = go.GetComponent<ToggleSwitch>();
        sw.offAngle = offAngle;
        sw.onAngle = onAngle;
        SetLabel(go, label);
        Record(go);
        return sw;
    }

    // Пневмотруба: вход (триггер) -> выход; труба-декор идёт вертикально по x = pipeX.
    static void PlaceTube(Transform level, Vector2 inPos, Vector2 inSize, Vector2 outPos, Vector2 outMouth,
        Vector2 exitVelocity, float pipeX)
    {
        var exit = new GameObject("TubeExitPoint").transform;
        exit.SetParent(level, false);
        exit.position = outPos;
        var tubeIn = Place(pTubeIn, level, "TubeIn", inPos, 0, inSize);
        var tube = tubeIn.GetComponent<PneumaticTube>();
        tube.exit = exit;
        tube.exitVelocity = exitVelocity;
        PrefabUtility.RecordPrefabInstancePropertyModifications(tube);
        Place(pTubeOut, level, "TubeOut", outMouth);
        float y0 = inPos.y, y1 = outMouth.y;
        Place(pPipe, level, "Pipe", new Vector2(pipeX, (y0 + y1) / 2), 0, new Vector2(0.5f, y1 - y0));
    }

    // Уровень 4: батут и конвейер. Конвейер по умолчанию везёт шар влево, в тупик — клик разворачивает его
    // вправо, к батуту. Батут по клику меняет наклон: 25° (как на старте) — шар летит назад,
    // -20° — дугой через звезду в корзину, -45° — в корзину без звезды.
    // Проверено в Box2D: Tools/sim_levels.py (LEVEL_TC), все комбинации + разброс параметров.
    static void BuildLevel4(LevelList list)
    {
        LevelBase(list, 4, 6f,
            "Клик по конвейеру меняет направление ленты, клик по батуту — его наклон. Стрелка над батутом покажет полёт.",
            out var level);

        Place(pBlock, level, "Chute", new Vector2(-4.2f, 2.3f), -10, new Vector2(5f, 0.3f));
        Place(pBlock, level, "Bumper", new Vector2(0.75f, 1.5f), 0, new Vector2(0.3f, 2.2f));   // шар падает на середину ленты
        Place(pBlock, level, "GoalWall", new Vector2(7.6f, -4.6f), 0, new Vector2(0.3f, 1.8f));

        var belt = Place(pConveyor, level, "Conveyor", new Vector2(0f, -1.2f), 0, new Vector2(6f, 0.3f)).GetComponent<ConveyorBelt>();
        belt.speed = 3f;
        belt.startRight = false;
        PrefabUtility.RecordPrefabInstancePropertyModifications(belt);

        var tramp = Place(pTrampoline, level, "Trampoline", new Vector2(6f, -5.35f), 25).GetComponent<Trampoline>();
        tramp.angles = new[] { 25f, -20f, -45f };
        tramp.launchSpeed = 9f;
        PrefabUtility.RecordPrefabInstancePropertyModifications(tramp);

        Place(pGoal, level, "Goal", new Vector2(9.2f, -4.3f), 0, new Vector2(2.6f, 2.4f));
        Place(pStar, level, "Star", new Vector2(8.6f, -1.4f));
        SaveScene("Level4");
    }

    // Уровень 5: две стрелки и пневмопочта. Стрелка 1 обязательна (иначе шар уходит в тупик),
    // стрелка 2 — за звезду (шар отскакивает назад и катится нижним жёлобом через звезду).
    // Проверено в Box2D: Tools/sim_levels.py (LEVEL4), все 4 комбинации.
    static void BuildLevel5(LevelList list)
    {
        LevelBase(list, 5, 6f,
            "Кликайте по стрелкам, чтобы перекинуть их. Шар должен попасть в пневмотрубу — она поднимет его к корзине.",
            out var level);

        Place(pBlock, level, "Chute", new Vector2(-4.2f, 2.3f), -10, new Vector2(5f, 0.3f));
        Place(pBlock, level, "LowerChute", new Vector2(4f, -3.7f), -9, new Vector2(7.5f, 0.3f));
        Place(pBlock, level, "UpperShelf", new Vector2(6.4f, 3.3f), 4, new Vector2(7f, 0.3f));
        Place(pBlock, level, "GoalFloor", new Vector2(2f, 3f), 0, new Vector2(2.6f, 0.3f));
        Place(pBlock, level, "GoalBack", new Vector2(0.85f, 3.6f), 0, new Vector2(0.3f, 1.2f));
        Place(pBlock, level, "DeadEndStop", new Vector2(-2.6f, -5f), 0, new Vector2(0.3f, 1f));

        PlaceSwitch(level, "Switch1", "Стрелка 1 · клик перекидывает", new Vector2(0.2f, 1f), 28, -28);
        PlaceSwitch(level, "Switch2", "Стрелка 2 · клик перекидывает", new Vector2(3f, -1f), -25, 70);

        PlaceTube(level, new Vector2(8.8f, -4.7f), new Vector2(1.6f, 1.4f), new Vector2(9.4f, 5f),
            new Vector2(9.85f, 5f), new Vector2(-3.5f, 0.5f), 9.95f);

        Place(pGoal, level, "Goal", new Vector2(2f, 3.95f), 0, new Vector2(2f, 1.5f));
        Place(pStar, level, "Star", new Vector2(2.4f, -2.75f));
        SaveScene("Level5");
    }

    // Уровень 6 (финал): груз на плиту открывает ворота, паровой клапан поднимает шар по шахте,
    // стрелка — за звезду. Проверено в Box2D: Tools/sim_levels.py (LEVEL5), все 8 комбинаций.
    static void BuildLevel6(LevelList list)
    {
        LevelBase(list, 6, 10f,
            "Груз на плиту откроет ворота, клик по паровому клапану включит подъёмник. Стрелка — путь через звезду.",
            out var level);

        Place(pBlock, level, "Chute", new Vector2(-4.2f, 2.3f), -10, new Vector2(5f, 0.3f));
        Place(pBlock, level, "LowerChute", new Vector2(-0.5f, -2.3f), -12, new Vector2(8f, 0.3f));
        Place(pBlock, level, "LowerChuteStop", new Vector2(-4.45f, -1f), 0, new Vector2(0.3f, 1f));
        Place(pBlock, level, "ShaftWall", new Vector2(7.25f, -0.3f), 0, new Vector2(0.3f, 5.4f));
        Place(pBlock, level, "ShaftCap", new Vector2(8.7f, 4.9f), -15, new Vector2(4f, 0.3f));
        Place(pBlock, level, "UpperShelf", new Vector2(4.8f, 2.5f), 6, new Vector2(5.6f, 0.3f));
        Place(pBlock, level, "GoalBack", new Vector2(1.95f, 3.1f), 0, new Vector2(0.3f, 1.2f));

        PlaceSwitch(level, "Switch1", "Стрелка · клик перекидывает", new Vector2(0.3f, 1f), -28, 28);

        // ворота поднимаются ровно под верхнюю полку
        var gate = Place(pGate, level, "Gate", new Vector2(6.2f, -4f), 0, new Vector2(0.4f, 3f)).GetComponent<Gate>();
        gate.openOffset = new Vector2(0, 2.6f);
        PrefabUtility.RecordPrefabInstancePropertyModifications(gate);
        var plate = Place(pPlate, level, "PressurePlate", new Vector2(-7f, -5.42f), 0, new Vector2(1.6f, 0.16f))
            .GetComponent<PressurePlate>();
        plate.gate = gate;
        PrefabUtility.RecordPrefabInstancePropertyModifications(plate);
        Place(pWeight, level, "Weight", new Vector2(-4.5f, -5f));

        // клапан на дне шахты; столб пара — от пола до козырька (как в симуляции: центр (8.95, -0.25), 3.1 x 10.5)
        var ventPos = new Vector2(8.95f, -5.38f);
        var vent = Place(pVent, level, "SteamVent", ventPos, 0, new Vector2(2.8f, 0.24f)).GetComponent<SteamVent>();
        vent.zoneOffset = new Vector2(8.95f, -0.25f) - ventPos;
        vent.zoneSize = new Vector2(3.1f, 10.5f);
        vent.targetVelocity = new Vector2(0, 4f);
        vent.responsiveness = 5f;
        PrefabUtility.RecordPrefabInstancePropertyModifications(vent);

        Place(pGoal, level, "Goal", new Vector2(3.2f, 3.4f), 0, new Vector2(2.2f, 1.4f));
        Place(pStar, level, "Star", new Vector2(0.2f, -1.95f));
        SaveScene("Level6");
    }
}
