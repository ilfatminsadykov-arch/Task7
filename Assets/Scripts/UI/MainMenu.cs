using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Главное меню на Canvas: заголовок, карточки уровней сеткой (номер, название, звёзды, лучший результат),
// нижняя плашка — всего звёзд, громкость, сброс прогресса, выход. Уровень открывается, когда пройден предыдущий.
public class MainMenu : MonoBehaviour
{
    public LevelList levelList;
    public string gameTitle = "Механизмы";
    public string subtitle = "Физическая головоломка: настрой механизмы и доставь шар в корзину";

    const float CardW = 250, CardH = 140, Gap = 20;

    Button resetButton;
    bool confirmReset;

    void Awake()
    {
        Time.timeScale = 1;
        AudioListener.volume = SaveSystem.Data.volume;
    }

    void Start() => Build();

    bool IsUnlocked(int i)
    {
        if (i == 0) return true;
        var prev = SaveSystem.Get(levelList.levels[i - 1].sceneName);
        return prev != null && prev.completed;
    }

    void Build()
    {
        var root = UiKit.CreateCanvas("MenuCanvas", 10).transform;

        var title = UiKit.Title(root, gameTitle, 58);
        title.horizontalOverflow = HorizontalWrapMode.Overflow;
        UiKit.Top(title.rectTransform, 34, new Vector2(900, 72));
        UiKit.Top(UiKit.Img(root, "divider", null, "Accent").rectTransform, 110, new Vector2(64, 6));
        var sub = UiKit.Txt(root, subtitle, 17, UiKit.InkDim, TextAnchor.MiddleCenter);
        UiKit.Top(sub.rectTransform, 126, new Vector2(900, 28));
        UiPop.Play(title.gameObject);

        if (levelList == null)
        {
            UiKit.Top(UiKit.Txt(root, "Не назначен список уровней (LevelList)", 20, UiKit.Bad, TextAnchor.MiddleCenter).rectTransform,
                240, new Vector2(800, 40));
            return;
        }

        // карточки уровней: по 3 в ряд
        int count = levelList.levels.Count;
        int cols = Mathf.Min(3, Mathf.Max(1, count));
        int rows = (count + cols - 1) / cols;
        float gridW = cols * CardW + (cols - 1) * Gap;
        float top = 186;
        int totalStars = 0;
        for (int i = 0; i < count; i++)
        {
            int r = i / cols, c = i % cols;
            float x = -gridW / 2 + CardW / 2 + c * (CardW + Gap);
            float y = top + r * (CardH + Gap);
            totalStars += BuildCard(root, i, new Vector2(x, y));
        }

        // нижняя плашка
        float barY = top + rows * (CardH + Gap) + 8;
        var bar = UiKit.Img(root, "button", null, "BottomBar");
        bar.raycastTarget = true;
        var sh = bar.gameObject.AddComponent<Shadow>();
        sh.effectColor = new Color(0.27f, 0.2f, 0.43f, 0.12f);
        sh.effectDistance = new Vector2(0, -3f);
        UiKit.Top(bar.rectTransform, barY, new Vector2(Mathf.Max(gridW, 790), 64));
        var b = bar.transform;
        UiPop.Play(bar.gameObject, 0.15f + 0.06f * count);

        var icon = UiKit.Img(b, "star_full", null, "TotalIcon");
        UiKit.Place(icon.rectTransform, new Vector2(0, 0.5f), new Vector2(26, 0), new Vector2(28, 28), new Vector2(0, 0.5f));
        var total = UiKit.Txt(b, $"<b>{totalStars}</b> / {count * 3}", 18, UiKit.Ink);
        UiKit.Place(total.rectTransform, new Vector2(0, 0.5f), new Vector2(62, 0), new Vector2(110, 34), new Vector2(0, 0.5f));

        UiKit.Place(UiKit.VolumeRow(b, 250), new Vector2(0, 0.5f), new Vector2(170, 0), new Vector2(250, 34), new Vector2(0, 0.5f));

        // на белой плашке кнопки чуть темнее (подложка "button_active")
        var tinted = new SpriteState
        {
            highlightedSprite = UiKit.Spr("button_hover"), pressedSprite = UiKit.Spr("button_active"),
            selectedSprite = UiKit.Spr("button_active"), disabledSprite = UiKit.Spr("button_disabled"),
        };
        var exit = UiKit.Btn(b, "Выход", Quit, 16, false, "exit");
        exit.GetComponent<Image>().sprite = UiKit.Spr("button_active");
        exit.spriteState = tinted;
        UiKit.Place(UiKit.Rt(exit), new Vector2(1, 0.5f), new Vector2(-10, 0), new Vector2(124, 46));

        resetButton = UiKit.Btn(b, "Сбросить", OnReset, 16, false, "reset");
        resetButton.GetComponent<Image>().sprite = UiKit.Spr("button_active");
        resetButton.spriteState = tinted;
        UiKit.Place(UiKit.Rt(resetButton), new Vector2(1, 0.5f), new Vector2(-144, 0), new Vector2(170, 46));

        var help = UiKit.Txt(root,
            "ЛКМ — выбрать балку, тащить груз, переключить механизм  ·  Q/E или колесо — поворот  ·  Space — старт  ·  R — заново  ·  Esc — пауза",
            13, UiKit.InkDim, TextAnchor.MiddleCenter, false, "Help");
        UiKit.Top(help.rectTransform, barY + 80, new Vector2(1100, 24));
    }

    // Карточка уровня; возвращает лучшее число звёзд.
    int BuildCard(Transform root, int i, Vector2 pos)
    {
        var info = levelList.levels[i];
        var rec = SaveSystem.Get(info.sceneName);
        bool unlocked = IsUnlocked(i);
        bool done = rec != null && rec.completed;
        int best = rec != null ? rec.bestStars : 0;

        var box = UiKit.Panel(root, "Card" + (i + 1), out var body);
        UiKit.Place(box, new Vector2(0.5f, 1f), new Vector2(pos.x, -pos.y), new Vector2(CardW, CardH), new Vector2(0.5f, 1f));
        UiPop.Play(box.gameObject, 0.1f + 0.06f * i);

        // вся карточка — кнопка
        var img = body.GetComponent<Image>();
        var btn = img.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.transition = Selectable.Transition.ColorTint;
        btn.colors = new ColorBlock
        {
            normalColor = Color.white, highlightedColor = new Color(1f, 0.97f, 0.95f), pressedColor = new Color(0.93f, 0.91f, 0.97f),
            selectedColor = Color.white, disabledColor = new Color(1, 1, 1, 0.6f), colorMultiplier = 1, fadeDuration = 0.08f,
        };
        btn.navigation = new Navigation { mode = Navigation.Mode.None };
        string scene = info.sceneName;
        btn.onClick.AddListener(() => { Sfx.Play("click", 0.6f); SceneManager.LoadScene(scene); });
        btn.interactable = unlocked;
        var fx = img.gameObject.AddComponent<UiButtonFx>();
        fx.scaleTarget = box;   // увеличиваем карточку вместе с тенью

        // номер в коралловом кружке (или замок)
        var dot = UiKit.Img(body, "dot", unlocked ? Palette.Coral : Palette.Off, "Number");
        UiKit.Place(dot.rectTransform, new Vector2(0, 1), new Vector2(18, -18), new Vector2(44, 44));
        if (unlocked)
        {
            var num = UiKit.Txt(dot.transform, (i + 1).ToString(), 21, Color.white, TextAnchor.MiddleCenter, true, "N");
            UiKit.Fill(num.rectTransform, 0, 0, 0, 2);
        }
        else
        {
            var lk = UiKit.Img(dot.transform, "icon_lock", Color.white, "Lock");
            UiKit.Fill(lk.rectTransform, 12, 12, 11, 13);
        }

        var t = UiKit.Txt(body, info.title, 18, unlocked ? UiKit.Ink : UiKit.InkDim, TextAnchor.MiddleLeft, true, "Title");
        UiKit.Place(t.rectTransform, new Vector2(0, 1), new Vector2(74, -14), new Vector2(CardW - 74 - 14, 52));
        t.resizeTextForBestFit = true;
        t.resizeTextMinSize = 12;
        t.resizeTextMaxSize = 18;
        t.lineSpacing = 0.9f;

        string status;
        if (!unlocked) status = "пройдите предыдущий уровень";
        else if (!done) status = "ещё не пройден";
        else status = $"{rec.bestAttempts} {Word(rec.bestAttempts)}  ·  настройка {rec.bestSetupTime:0.0} с";
        var st = UiKit.Txt(body, status, 13, UiKit.InkDim, TextAnchor.MiddleLeft, false, "Status");
        UiKit.Place(st.rectTransform, new Vector2(0, 1), new Vector2(18, -72), new Vector2(CardW - 36, 22));

        var stars = UiStars.Create(body, 26, 6);
        UiKit.Place((RectTransform)stars.transform, new Vector2(0, 0), new Vector2(18, 16), new Vector2(26 * 3 + 12, 26),
            new Vector2(0, 0));
        stars.Set(new[] { best >= 1, best >= 2, best >= 3 }, false);

        if (unlocked)
        {
            // кружок действия: «играть» у нового уровня, «ещё раз» у пройденного
            var play = UiKit.Img(body, "dot", done ? Palette.Mint : Palette.Coral, "Play");
            UiKit.Place(play.rectTransform, new Vector2(1, 0), new Vector2(-14, 12), new Vector2(36, 36));
            var pi = UiKit.Img(play.transform, done ? "icon_retry" : "icon_play", Color.white, "Icon");
            UiKit.Fill(pi.rectTransform, 10, 9, 10, 10);
        }
        return best;
    }

    void OnReset()
    {
        if (!confirmReset)
        {
            confirmReset = true;
            UiKit.Label(resetButton).text = "Точно?";
            return;
        }
        SaveSystem.ResetProgress();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);   // перерисовать меню
    }

    static string Word(int n)
    {
        int a = n % 100, b = n % 10;
        if (a >= 11 && a <= 14) return "попыток";
        if (b == 1) return "попытка";
        if (b >= 2 && b <= 4) return "попытки";
        return "попыток";
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
