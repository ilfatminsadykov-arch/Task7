using UnityEngine;
using UnityEngine.UI;

// Интерфейс уровня на Canvas — плавающие «пилюли» поверх сцены:
//  слева сверху — номер уровня в кольце-таймере настройки, название и попытка;
//  по центру — три звезды-цели; справа — «Старт» и круглые кнопки (заново, пауза, меню);
//  внизу — подсказка; при наведении на объект — его подпись; окна паузы / неудачи / победы.
// Создаётся GameManager'ом в Start, данные берёт из него же.
public class LevelHud : MonoBehaviour
{
    GameManager gm;
    RectTransform root;

    Image ring, ringBg;
    Text levelNumber, info;
    float ringShown = 1f;
    UiStars previewStars;
    Button bStart, bRetry, bPause;
    Image pauseIcon;

    GameObject pauseScreen, failScreen, winScreen;
    Text failReason;
    UiStars winStars;
    readonly Text[] winLines = new Text[3];
    readonly Image[] winIcons = new Image[3];
    Text winExtra, lastLevel;
    Button bNext;

    RectTransform tooltip;
    Text tooltipText;
    CanvasGroup tooltipGroup;
    WorldLabel hovered;

    GameState shownState;
    bool shownPaused;

    public void Init(GameManager manager)
    {
        gm = manager;
        Build();
        shownState = gm.State;
        shownPaused = gm.Paused;
        Update();
    }

    // ---------------- построение ----------------

    void Build()
    {
        var canvas = UiKit.CreateCanvas("HUD", 10);
        root = (RectTransform)canvas.transform;

        BuildTooltip();

        // --- слева сверху: кольцо-таймер с номером уровня, название, попытка
        var left = UiKit.Img(root, "button", null, "LevelPill");
        left.raycastTarget = true;
        UiKit.Place(left.rectTransform, new Vector2(0, 1), new Vector2(20, -18), new Vector2(380, 64));
        AddPillShadow(left);

        ringBg = UiKit.Img(left.transform, "ring_bg", null, "RingBg");
        UiKit.Place(ringBg.rectTransform, new Vector2(0, 0.5f), new Vector2(8, 0), new Vector2(50, 50), new Vector2(0, 0.5f));
        ring = UiKit.Img(ringBg.transform, "ring_fill", Palette.Mint, "Ring");
        UiKit.Fill(ring.rectTransform);
        ring.type = Image.Type.Filled;
        ring.fillMethod = Image.FillMethod.Radial360;
        ring.fillOrigin = (int)Image.Origin360.Top;
        ring.fillClockwise = true;
        levelNumber = UiKit.Txt(ringBg.transform, gm.LevelNumber > 0 ? gm.LevelNumber.ToString() : "·", 21, Palette.Coral,
            TextAnchor.MiddleCenter, true, "Number");
        UiKit.Fill(levelNumber.rectTransform, 0, 0, 0, 2);

        var title = UiKit.Txt(left.transform, gm.LevelName, 19, UiKit.Ink, TextAnchor.MiddleLeft, true, "LevelTitle");
        UiKit.Place(title.rectTransform, new Vector2(0, 1), new Vector2(70, -7), new Vector2(300, 28));
        title.resizeTextForBestFit = true;
        title.resizeTextMinSize = 12;
        title.resizeTextMaxSize = 19;
        info = UiKit.Txt(left.transform, "", 14, UiKit.InkDim, TextAnchor.MiddleLeft, false, "Info");
        info.horizontalOverflow = HorizontalWrapMode.Overflow;
        UiKit.Place(info.rectTransform, new Vector2(0, 1), new Vector2(70, -34), new Vector2(300, 22));

        // --- по центру: звёзды-цели (финиш, звезда на карте, время)
        var mid = UiKit.Img(root, "button", null, "StarsPill");
        mid.raycastTarget = true;
        UiKit.Place(mid.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -18), new Vector2(170, 52), new Vector2(0.5f, 1));
        AddPillShadow(mid);
        previewStars = UiStars.Create(mid.transform, 32, 12);
        UiKit.Place((RectTransform)previewStars.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(32 * 3 + 24, 32));
        var cap = UiKit.Txt(root, "финиш · звезда · время", 12, UiKit.InkDim, TextAnchor.MiddleCenter, false, "StarsCaption");
        cap.horizontalOverflow = HorizontalWrapMode.Overflow;
        UiKit.Place(cap.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -74), new Vector2(200, 18), new Vector2(0.5f, 1));

        // --- справа сверху: кнопки справа налево
        float x = -20;
        x = PlaceTop(UiKit.IconBtn(root, "menu", gm.GoToMenu), x, 56);
        bPause = UiKit.IconBtn(root, "pause", gm.TogglePause);
        pauseIcon = UiKit.Icon(bPause);
        x = PlaceTop(bPause, x, 56);
        bRetry = UiKit.IconBtn(root, "retry", gm.ResetAttempt);
        x = PlaceTop(bRetry, x, 56);
        bStart = UiKit.Btn(root, "Старт", gm.StartRun, 21, true, "play");
        PlaceTop(bStart, x - 4, 150);

        // --- внизу: подсказка
        var hintPill = UiKit.Img(root, "button", new Color(1, 1, 1, 0.82f), "HintPill");
        hintPill.raycastTarget = true;
        var hint = UiKit.Txt(hintPill.transform, gm.hint, 15, UiKit.Ink, TextAnchor.MiddleCenter, false, "Hint");
        UiKit.Fill(hint.rectTransform, 26, 26, 0, 1);
        hint.resizeTextForBestFit = true;
        hint.resizeTextMinSize = 11;
        hint.resizeTextMaxSize = 15;
        float hintW = Mathf.Clamp(hint.preferredWidth + 60f, 300f, 1160f);
        UiKit.Place(hintPill.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(hintW, 40), new Vector2(0.5f, 0));

        BuildPause();
        BuildFail();
        BuildWin();
    }

    static void AddPillShadow(Image img)
    {
        var sh = img.gameObject.AddComponent<Shadow>();
        sh.effectColor = new Color(0.27f, 0.2f, 0.43f, 0.12f);
        sh.effectDistance = new Vector2(0, -3f);
    }

    float PlaceTop(Button b, float right, float width)
    {
        UiKit.Place(UiKit.Rt(b), new Vector2(1, 1), new Vector2(right, -22), new Vector2(width, 56), new Vector2(1, 1));
        return right - width - 10;
    }

    void BuildTooltip()
    {
        var img = UiKit.Img(root, "button", new Color(1, 1, 1, 0.94f), "Tooltip");
        tooltip = img.rectTransform;
        tooltip.pivot = new Vector2(0.5f, 0f);
        AddPillShadow(img);
        tooltipText = UiKit.Txt(tooltip, "", 14, UiKit.Ink, TextAnchor.MiddleCenter, true, "Text");
        tooltipText.horizontalOverflow = HorizontalWrapMode.Overflow;
        UiKit.Fill(tooltipText.rectTransform, 0, 0, 0, 1);
        tooltipGroup = img.gameObject.AddComponent<CanvasGroup>();
        tooltipGroup.blocksRaycasts = false;
        tooltipGroup.alpha = 0;
    }

    // Затемнение на весь экран + белая панель с мягкой тенью по центру.
    GameObject Overlay(string name, float w, float h, out RectTransform panel)
    {
        var dim = UiKit.Solid(root, new Color(0.24f, 0.2f, 0.36f, 0.38f), name);
        UiKit.Fill(dim.rectTransform);
        var box = UiKit.Panel(dim.transform, "Panel", out panel);
        UiKit.Place(box, new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(w, h));
        dim.gameObject.SetActive(false);
        return dim.gameObject;
    }

    static RectTransform Accent(RectTransform panel, float y)
    {
        var d = UiKit.Img(panel, "divider", null, "Divider");
        return UiKit.Top(d.rectTransform, y, new Vector2(56, 5));
    }

    void BuildPause()
    {
        pauseScreen = Overlay("PauseScreen", 400, 360, out var p);
        UiKit.Top(UiKit.Title(p, "Пауза", 34).rectTransform, 26, new Vector2(360, 46));
        Accent(p, 78);
        UiKit.Top(UiKit.Rt(UiKit.Btn(p, "Продолжить", gm.TogglePause, 19, true, "play")), 106, new Vector2(300, 50));
        UiKit.Top(UiKit.Rt(UiKit.Btn(p, "Начать уровень сначала", gm.ReloadLevel, 17, false, "retry")), 166, new Vector2(300, 50));
        UiKit.Top(UiKit.Rt(UiKit.Btn(p, "Выйти в меню", gm.GoToMenu, 17, false, "menu")), 226, new Vector2(300, 50));
        UiKit.Top(UiKit.VolumeRow(p, 300), 298, new Vector2(300, 34));
    }

    void BuildFail()
    {
        failScreen = Overlay("FailScreen", 500, 290, out var p);
        UiKit.Top(UiKit.Title(p, "Не получилось", 34, Palette.Coral).rectTransform, 26, new Vector2(460, 46));
        Accent(p, 78);
        failReason = UiKit.Txt(p, "", 17, UiKit.Ink, TextAnchor.MiddleCenter, false, "Reason");
        UiKit.Top(failReason.rectTransform, 98, new Vector2(440, 72));
        UiKit.Top(UiKit.Rt(UiKit.Btn(p, "Ещё раз  <size=12>R</size>", gm.ResetAttempt, 19, true, "retry")),
            200, new Vector2(230, 54), -40);
        UiKit.Top(UiKit.Rt(UiKit.IconBtn(p, "menu", gm.GoToMenu)), 200, new Vector2(54, 54), 120);
    }

    void BuildWin()
    {
        winScreen = Overlay("WinScreen", 540, 440, out var p);
        UiKit.Top(UiKit.Title(p, "Уровень пройден!", 34).rectTransform, 24, new Vector2(500, 46));
        Accent(p, 76);

        winStars = UiStars.Create(p, 70, 20);
        UiKit.Top((RectTransform)winStars.transform, 96, new Vector2(70 * 3 + 40, 70));

        for (int i = 0; i < 3; i++)
        {
            float y = 190 + i * 32;
            winIcons[i] = UiKit.Img(p, "icon_check", Palette.Mint, "Icon" + i);
            UiKit.Place(winIcons[i].rectTransform, new Vector2(0, 1), new Vector2(64, -y - 3), new Vector2(22, 22));
            winLines[i] = UiKit.Txt(p, "", 16, UiKit.Ink, TextAnchor.MiddleLeft, false, "Line" + i);
            UiKit.Place(winLines[i].rectTransform, new Vector2(0, 1), new Vector2(98, -y), new Vector2(420, 28));
        }
        winExtra = UiKit.Txt(p, "", 14, UiKit.InkDim, TextAnchor.MiddleCenter, false, "Extra");
        UiKit.Top(winExtra.rectTransform, 296, new Vector2(480, 26));

        bNext = UiKit.Btn(p, "Дальше  <size=12>Space</size>", gm.NextLevel, 20, true, "next");
        UiKit.Top(UiKit.Rt(bNext), 352, new Vector2(240, 56), -50);
        lastLevel = UiKit.Txt(p, "Это был последний уровень!", 16, Palette.Coral, TextAnchor.MiddleCenter, true, "LastLevel");
        UiKit.Top(lastLevel.rectTransform, 352, new Vector2(260, 56), -50);
        UiKit.Top(UiKit.Rt(UiKit.IconBtn(p, "retry", gm.ReloadLevel)), 352, new Vector2(56, 56), 116);
        UiKit.Top(UiKit.Rt(UiKit.IconBtn(p, "menu", gm.GoToMenu)), 352, new Vector2(56, 56), 182);
    }

    // ---------------- обновление ----------------

    void Update()
    {
        if (gm == null) return;

        float limit = Mathf.Max(0.1f, gm.setupTimeLimit);
        float shown = gm.State == GameState.Setup ? gm.SetupTime : gm.LastSetupTime;
        bool inTime = shown <= limit;
        info.text = $"Попытка {gm.CurrentAttempt}   ·   настройка " +
                    $"<color={(inTime ? "#3d405b" : "#e07a5f")}><b>{shown:0.0}</b></color> / {limit:0.#} с";

        // Кольцо — оставшееся время настройки: мятное, к концу жёлтое; время вышло — кольцо пустое и мигает.
        float remain = Mathf.Clamp01(1f - shown / limit);
        ringShown = Mathf.Lerp(ringShown, remain, 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime));
        ring.fillAmount = ringShown;
        ring.color = remain > 0.3f ? Palette.Mint : Color.Lerp(Palette.Yellow, Palette.Mint, remain / 0.3f);
        if (!inTime && gm.State == GameState.Setup)
            ringBg.color = Color.Lerp(Color.white, Palette.CoralLight, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f));
        else ringBg.color = inTime ? Color.white : Palette.CoralLight;

        previewStars.Set(new[] { gm.State == GameState.Won, gm.StarCollected, inTime && gm.State != GameState.Failed });

        bStart.interactable = gm.State == GameState.Setup && !gm.Paused;
        bRetry.interactable = !gm.Paused && gm.State != GameState.Won;
        bPause.interactable = gm.State != GameState.Won;
        if (pauseIcon != null) pauseIcon.sprite = UiKit.Spr(gm.Paused ? "icon_play" : "icon_pause");

        if (gm.State != shownState || gm.Paused != shownPaused)
        {
            shownState = gm.State;
            shownPaused = gm.Paused;
            ShowScreens();
        }
    }

    void ShowScreens()
    {
        Show(pauseScreen, gm.Paused);
        Show(failScreen, !gm.Paused && gm.State == GameState.Failed);
        Show(winScreen, !gm.Paused && gm.State == GameState.Won);
    }

    void Show(GameObject screen, bool on)
    {
        if (screen.activeSelf == on) return;
        screen.SetActive(on);
        if (!on) return;
        if (screen == failScreen)
            failReason.text = $"{Capital(gm.FailReason)}.\n<size=14><color=#6e708c>Уровень вернётся в исходное состояние, таймер настройки обнулится.</color></size>";
        if (screen == winScreen) FillWin();
        UiPop.Play(screen.transform.GetChild(0).gameObject);
    }

    static string Capital(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1);

    void FillWin()
    {
        var e = gm.Earned;
        winStars.Reveal(e);
        string[] lines =
        {
            "Шар в корзине",
            "Звезда на карте " + (e[1] ? "собрана" : "не собрана"),
            $"Настройка {gm.LastSetupTime:0.0} с (нужно не больше {gm.setupTimeLimit:0.#} с)",
        };
        for (int i = 0; i < 3; i++)
        {
            winLines[i].text = lines[i];
            winLines[i].color = e[i] ? UiKit.Ink : UiKit.InkDim;
            winIcons[i].sprite = UiKit.Spr(e[i] ? "icon_check" : "star_empty");
            winIcons[i].color = e[i] ? Palette.Mint : Color.white;
        }

        string extra = $"Попыток в этом заходе: {gm.Attempts}";
        var rec = SaveSystem.Get(gm.SceneName);
        if (gm.NewRecord) extra += "   ·   <color=#e07a5f><b>Новый рекорд!</b></color>";
        else if (rec != null) extra += $"   ·   рекорд: {rec.bestStars} зв. за {rec.bestAttempts} поп.";
        winExtra.text = extra;

        bNext.gameObject.SetActive(gm.HasNext);
        lastLevel.gameObject.SetActive(!gm.HasNext);
    }

    // Подпись объекта под курсором: видна только во время подготовки, плавно появляется над объектом.
    void LateUpdate()
    {
        if (gm == null) return;
        var cam = Camera.main;
        WorldLabel target = null;
        if (cam != null && gm.State == GameState.Setup && !gm.Paused && !gm.IsPointerOverHud(GameInput.MouseScreen))
            target = LabelUnderMouse(cam);
        if (target == null && gm.tools != null && gm.tools.Selected != null && gm.State == GameState.Setup && !gm.Paused)
            target = gm.tools.Selected.GetComponent<WorldLabel>();   // выбранная балка подписана, пока выбрана

        if (target != null && target != hovered)
        {
            hovered = target;
            tooltipText.text = target.text;
            tooltip.sizeDelta = new Vector2(tooltipText.preferredWidth + 32f, 30f);
        }
        float goal = target != null ? 1f : 0f;
        tooltipGroup.alpha = Mathf.MoveTowards(tooltipGroup.alpha, goal, Time.unscaledDeltaTime * 8f);
        if (tooltipGroup.alpha <= 0f) hovered = null;
        if (hovered == null || cam == null) return;

        Vector3 sp = cam.WorldToScreenPoint(hovered.transform.position + (Vector3)hovered.offset);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root, sp, null, out var local);
        tooltip.anchorMin = tooltip.anchorMax = new Vector2(0.5f, 0.5f);
        tooltip.anchoredPosition = local + new Vector2(0, 4f);
    }

    static WorldLabel LabelUnderMouse(Camera cam)
    {
        Vector2 mouse = cam.ScreenToWorldPoint(GameInput.MouseScreen);
        WorldLabel any = null;
        foreach (var col in Physics2D.OverlapPointAll(mouse))
        {
            var l = col.GetComponentInParent<WorldLabel>();
            if (l == null) continue;
            // интерактивные объекты важнее (корзина — большой триггер, она не должна их перекрывать)
            if (col.GetComponent<IClickable>() != null || col.GetComponent<RotatablePlatform>() != null ||
                col.GetComponent<DraggableWeight>() != null) return l;
            if (any == null) any = l;
        }
        return any;
    }
}
