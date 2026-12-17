using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Набор "кирпичиков" интерфейса на Canvas (uGUI) в стиле «мягкий минимализм»: белые панели с мягкой
// тенью, кнопки-пилюли (белые и коралловая главная), круглые кнопки со значками, тексты без обводок.
// Картинки лежат в Resources/UI (нарисованы в 2x), шрифты IBM Plex Sans — в Resources/Fonts.
// Весь интерфейс строится из кода, поэтому его не нужно собирать руками в сцене.
public static class UiKit
{
    // Интерфейс рассчитан на 1280x720 и масштабируется под экран по высоте.
    public static readonly Vector2 RefResolution = new Vector2(1280, 720);

    public static Color Ink => Palette.Ink;
    public static Color InkDim => Palette.Muted;
    public static Color Good => Palette.Mint;
    public static Color Bad => Palette.Coral;
    public static Color Gold => Palette.Yellow;

    static Font titleFont, bodyFont;
    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    // Рамки 9-slice в пикселях текстуры (2x): (лево, низ, право, верх). У пилюль рамка на 2 px меньше
    // половины высоты — посередине остаётся полоска, которая растягивается.
    static readonly Dictionary<string, Vector4> borders = new Dictionary<string, Vector4>
    {
        { "panel", new Vector4(64, 64, 64, 64) },
        { "card", new Vector4(36, 36, 36, 36) },
        { "button", new Vector4(48, 46, 48, 46) },
        { "primary", new Vector4(48, 46, 48, 46) },
        { "track", new Vector4(16, 14, 16, 14) },
        { "track_fill", new Vector4(16, 14, 16, 14) },
        { "shadow", new Vector4(96, 96, 96, 96) },
    };

    public static Font TitleFont
    {
        get { if (titleFont == null) titleFont = LoadFont("Fonts/IBMPlexSans-SemiBold"); return titleFont; }
    }

    public static Font BodyFont
    {
        get { if (bodyFont == null) bodyFont = LoadFont("Fonts/IBMPlexSans-Medium"); return bodyFont; }
    }

    static Font LoadFont(string path)
    {
        var f = Resources.Load<Font>(path);
        if (f == null) f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        return f;
    }

    // Спрайт из Resources/UI с нужной рамкой 9-slice. 200 px на единицу: текстуры в 2x выглядят чётко.
    public static Sprite Spr(string name)
    {
        if (cache.TryGetValue(name, out var s) && s != null) return s;
        var tex = Resources.Load<Texture2D>("UI/" + name);
        if (tex == null)
        {
            Debug.LogWarning("Нет текстуры Resources/UI/" + name);
            return null;
        }
        string key = name.StartsWith("button") ? "button" : name.StartsWith("primary") ? "primary" : name;
        borders.TryGetValue(key, out var b);
        s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 200f, 0,
            SpriteMeshType.FullRect, b);
        s.name = name;
        cache[name] = s;
        return s;
    }

    // ---------------- холст ----------------

    public static Canvas CreateCanvas(string name, int order)
    {
        EnsureEventSystem();
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = RefResolution;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 1f;   // по высоте
        return canvas;
    }

    // Без EventSystem кнопки не нажимаются. Модуль ввода — под новый или старый Input.
    public static void EnsureEventSystem()
    {
        if (EventSystem.current != null) return;
        var go = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
        var module = go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        module.AssignDefaultActions();
#else
        go.AddComponent<StandaloneInputModule>();
#endif
    }

    // ---------------- разметка ----------------

    public static RectTransform Node(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    // Поставить элемент: якорь и опора (0..1), смещение и размер в единицах холста.
    public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot ?? anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    // Растянуть по родителю с отступами.
    public static RectTransform Fill(RectTransform rt, float left = 0, float right = 0, float top = 0, float bottom = 0)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
        return rt;
    }

    // Элемент сверху по центру родителя, y — отступ от верхнего края.
    public static RectTransform Top(RectTransform rt, float y, Vector2 size, float x = 0)
        => Place(rt, new Vector2(0.5f, 1f), new Vector2(x, -y), size, new Vector2(0.5f, 1f));

    public static RectTransform Rt(Component c) => (RectTransform)c.transform;

    // ---------------- элементы ----------------

    public static Image Img(Transform parent, string sprite, Color? color = null, string name = null)
    {
        var rt = Node(parent, name ?? sprite);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = Spr(sprite);
        img.color = color ?? Color.white;
        if (img.sprite != null && img.sprite.border != Vector4.zero) img.type = Image.Type.Sliced;
        else img.preserveAspect = true;
        img.raycastTarget = false;
        return img;
    }

    // Сплошной прямоугольник (например, затемнение экрана). Перехватывает клики.
    public static Image Solid(Transform parent, Color color, string name)
    {
        var rt = Node(parent, name);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = true;
        return img;
    }

    // Мягкая размытая тень под элементом: ставится первым ребёнком контейнера и выходит за его края.
    public static Image SoftShadow(RectTransform container, float spread = 26f, float dy = 10f, float alpha = 1f)
    {
        var sh = Img(container, "shadow", new Color(Palette.Shadow.r, Palette.Shadow.g, Palette.Shadow.b, Palette.Shadow.a * alpha), "Shadow");
        Fill(sh.rectTransform, -spread, -spread, -spread + dy, -spread - dy);
        sh.transform.SetAsFirstSibling();
        return sh;
    }

    // Панель: контейнер (его и ставят через Place/Top) = мягкая тень + белая подложка body.
    public static RectTransform Panel(Transform parent, string name, out RectTransform body, string sprite = "panel")
    {
        var root = Node(parent, name);
        SoftShadow(root);
        var b = Img(root, sprite, null, "Body");
        b.raycastTarget = true;
        body = Fill(b.rectTransform);
        return root;
    }

    public static Text Txt(Transform parent, string text, int size, Color color,
        TextAnchor align = TextAnchor.MiddleLeft, bool title = false, string name = "Text")
    {
        var rt = Node(parent, name);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = title ? TitleFont : BodyFont;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.supportRichText = true;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        t.text = text;
        return t;
    }

    // Заголовок: полужирный, тёмно-синий (или заданный цвет).
    public static Text Title(Transform parent, string text, int size, Color? color = null)
        => Txt(parent, text, size, color ?? Ink, TextAnchor.MiddleCenter, true, "Title");

    // Кнопка-пилюля. primary — коралловая с белой надписью (главное действие), иначе белая с тёмной.
    // icon — значок слева от надписи (имя без "icon_"), можно null.
    public static Button Btn(Transform parent, string text, UnityAction onClick, int fontSize = 19,
        bool primary = false, string icon = null)
    {
        string skin = primary ? "primary" : "button";
        var img = Img(parent, skin, null, "Button");
        img.raycastTarget = true;
        var b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        b.transition = Selectable.Transition.SpriteSwap;
        b.spriteState = new SpriteState
        {
            highlightedSprite = Spr(skin + "_hover"),
            pressedSprite = Spr(skin + "_active"),
            selectedSprite = Spr(skin),
            disabledSprite = Spr(skin + "_disabled"),
        };
        // Без навигации кнопка не становится "выбранной" после клика — пробел не нажмёт её повторно.
        b.navigation = new Navigation { mode = Navigation.Mode.None };
        b.onClick.AddListener(() =>
        {
            Sfx.Play("click", 0.6f);
            onClick?.Invoke();
        });
        // лёгкая тень снизу (дублирует форму кнопки со смещением)
        var sh = img.gameObject.AddComponent<Shadow>();
        sh.effectColor = new Color(0.27f, 0.2f, 0.43f, primary ? 0.22f : 0.12f);
        sh.effectDistance = new Vector2(0, -3f);

        Color fg = primary ? Color.white : Ink;
        float left = 18;
        if (!string.IsNullOrEmpty(icon))
        {
            var ic = Img(img.transform, "icon_" + icon, fg, "Icon");
            float s = fontSize * 0.95f;
            Place(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(20, 0), new Vector2(s, s), new Vector2(0, 0.5f));
            left = 20 + s + 6;
        }
        var t = Txt(img.transform, text, fontSize, fg, TextAnchor.MiddleCenter, true, "Label");
        Fill(t.rectTransform, left, 18, 0, 2);
        t.resizeTextForBestFit = true;
        t.resizeTextMinSize = 11;
        t.resizeTextMaxSize = fontSize;

        img.gameObject.AddComponent<UiButtonFx>();
        return b;
    }

    // Круглая кнопка со значком (размер задаётся при размещении; значок — 46% кнопки).
    public static Button IconBtn(Transform parent, string icon, UnityAction onClick, bool primary = false)
    {
        var b = Btn(parent, "", onClick, 18, primary);
        Object.DestroyImmediate(Label(b).gameObject);
        var ic = Img(b.transform, "icon_" + icon, primary ? Color.white : Ink, "Icon");
        ic.rectTransform.anchorMin = new Vector2(0.27f, 0.27f);
        ic.rectTransform.anchorMax = new Vector2(0.73f, 0.73f);
        ic.rectTransform.offsetMin = ic.rectTransform.offsetMax = Vector2.zero;
        return b;
    }

    public static Text Label(Button b) => b.GetComponentInChildren<Text>();

    public static Image Icon(Button b)
    {
        var t = b.transform.Find("Icon");
        return t != null ? t.GetComponent<Image>() : null;
    }

    // Строка "[значок] [=====o----] 80%". Значение сразу сохраняется.
    public static RectTransform VolumeRow(Transform parent, float width)
    {
        var row = Node(parent, "Volume");
        row.sizeDelta = new Vector2(width, 34);

        var icon = Img(row, "icon_sound", InkDim, "SoundIcon");
        Place(icon.rectTransform, new Vector2(0, 0.5f), Vector2.zero, new Vector2(24, 24), new Vector2(0, 0.5f));
        var pct = Txt(row, "", 16, InkDim, TextAnchor.MiddleRight);
        Place(pct.rectTransform, new Vector2(1, 0.5f), Vector2.zero, new Vector2(52, 34));

        var sRt = Node(row, "Slider");
        Place(sRt, new Vector2(0, 0.5f), new Vector2(38, 0), new Vector2(width - 38 - 62, 14), new Vector2(0, 0.5f));
        var bg = Img(sRt, "track");
        Fill(bg.rectTransform);

        var fillArea = Node(sRt, "Fill Area");
        Fill(fillArea, 0, 7, 0, 0);
        var fill = Img(fillArea, "track_fill");
        fill.rectTransform.sizeDelta = new Vector2(7, 0);

        var handleArea = Node(sRt, "Handle Area");
        Fill(handleArea, 10, 10, 0, 0);
        var handle = Img(handleArea, "knob");
        handle.raycastTarget = true;
        handle.rectTransform.sizeDelta = new Vector2(30, 16);   // ручка крупнее желоба

        var slider = sRt.gameObject.AddComponent<Slider>();
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.direction = Slider.Direction.LeftToRight;
        slider.navigation = new Navigation { mode = Navigation.Mode.None };
        slider.minValue = 0;
        slider.maxValue = 1;
        slider.value = SaveSystem.Data.volume;
        pct.text = Mathf.RoundToInt(slider.value * 100) + "%";
        slider.onValueChanged.AddListener(v =>
        {
            SaveSystem.SetVolume(v);
            pct.text = Mathf.RoundToInt(v * 100) + "%";
        });
        return row;
    }

    // Разлёт искр в интерфейсе (например, при появлении звезды).
    public static void Sparks(RectTransform at, Color color, int count, float speed = 260f, float size = 26f)
    {
        var canvas = at.GetComponentInParent<Canvas>();
        if (canvas == null) return;
        var root = canvas.rootCanvas.transform;
        for (int i = 0; i < count; i++)
        {
            var img = Img(root, "glow", Color.Lerp(color, Color.white, Random.Range(0f, 0.5f)), "Spark");
            img.rectTransform.position = at.position;
            float s = size * Random.Range(0.5f, 1.2f);
            img.rectTransform.sizeDelta = new Vector2(s, s);
            var sp = img.gameObject.AddComponent<UiSpark>();
            sp.velocity = Random.insideUnitCircle.normalized * speed * Random.Range(0.4f, 1f);
            sp.life = Random.Range(0.45f, 0.8f);
        }
    }

    // Плавное "выпрыгивание" (с перелётом) — общая формула для анимаций интерфейса.
    public static float BackOut(float x)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        x = Mathf.Clamp01(x) - 1f;
        return 1f + c3 * x * x * x + c1 * x * x;
    }
}
