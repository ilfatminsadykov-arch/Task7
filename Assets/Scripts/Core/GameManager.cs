using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum GameState { Setup, Running, Won, Failed }

// Управляет одним уровнем: подготовка -> запуск -> победа/неудача, таймер настройки, попытки,
// звёзды, сохранение результата, интерфейс уровня.
//
// Звёзды:  1 — уровень пройден;  2 — шар собрал звезду на карте;
//          3 — настройка (от начала попытки до нажатия Старт) уложилась в setupTimeLimit.
// Неудача возвращает уровень в начальное состояние и обнуляет таймер настройки.
// Попытки считаются за "заход": от входа на уровень до победы.
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Уровень")]
    public LevelList levelList;
    [Tooltip("Лимит времени настройки для третьей звезды, секунд")]
    public float setupTimeLimit = 7f;
    [TextArea(2, 4)] public string hint = "Настройте механизмы и нажмите Старт.";

    [Header("Ссылки")]
    public Ball ball;
    public PlayerTools tools;

    public GameState State { get; private set; } = GameState.Setup;
    public bool Paused { get; private set; }

    const float BarHeight = 96f;

    readonly List<IResettable> resettables = new List<IResettable>();
    int attempts;
    float setupTime, lastSetupTime;
    bool starCollected;
    bool[] earned = new bool[3];
    bool newRecord;
    string failReason = "";
    string sceneName, levelTitle;
    int levelIndex = -1;

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1;
        AudioListener.volume = SaveSystem.Data.volume;
        if (tools == null) tools = GetComponent<PlayerTools>();

        sceneName = SceneManager.GetActiveScene().name;
        levelIndex = levelList != null ? levelList.IndexOf(sceneName) : -1;
        levelTitle = levelIndex >= 0 ? $"Уровень {levelIndex + 1}. {levelList.levels[levelIndex].title}" : sceneName;
    }

    void Start()
    {
        // Все объекты, которые умеют возвращаться в начальное состояние.
        foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            if (mb is IResettable r) resettables.Add(r);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        if (GameInput.PausePressed) TogglePause();
        if (Paused) return;

        switch (State)
        {
            case GameState.Setup:
                setupTime += Time.deltaTime;
                if (GameInput.StartPressed) StartRun();
                else if (GameInput.RetryPressed) ResetAttempt();
                break;
            case GameState.Running:
                if (GameInput.RetryPressed) ResetAttempt();   // прервать попытку (она засчитана)
                break;
            case GameState.Failed:
                if (GameInput.RetryPressed || GameInput.StartPressed) ResetAttempt();
                break;
            case GameState.Won:
                if (GameInput.RetryPressed) ReloadLevel();
                else if (GameInput.StartPressed) NextLevel();
                break;
        }
    }

    // ---------- сценарий ----------

    public void StartRun()
    {
        if (State != GameState.Setup || Paused) return;
        attempts++;
        lastSetupTime = setupTime;
        starCollected = false;
        State = GameState.Running;
        if (tools != null) tools.Deselect();
        ball.Launch();
        Sfx.Play("start");
    }

    // Вернуть всё в начальное состояние (балки, груз, шар, звезда) и обнулить таймер настройки.
    public void ResetAttempt()
    {
        if (tools != null) tools.Deselect();
        foreach (var r in resettables) r.ResetToStart();
        setupTime = 0;
        starCollected = false;
        failReason = "";
        State = GameState.Setup;
    }

    public void OnStarCollected()
    {
        starCollected = true;
        Sfx.Play("star");
    }

    public void Win()
    {
        if (State != GameState.Running) return;
        State = GameState.Won;
        earned[0] = true;
        earned[1] = starCollected;
        earned[2] = lastSetupTime <= setupTimeLimit;
        int stars = 0;
        foreach (bool e in earned) if (e) stars++;
        newRecord = SaveSystem.SubmitResult(sceneName, stars, attempts, lastSetupTime);
        Sfx.Play("win");
    }

    public void Fail(string reason)
    {
        if (State != GameState.Running) return;
        State = GameState.Failed;
        failReason = reason;
        Sfx.Play("fail");
    }

    void TogglePause()
    {
        if (State == GameState.Won) return;
        Paused = !Paused;
        Time.timeScale = Paused ? 0 : 1;
    }

    // ---------- переходы между сценами ----------

    bool HasNext => levelList != null && levelIndex >= 0 && levelIndex + 1 < levelList.levels.Count;

    void Load(string scene)
    {
        Time.timeScale = 1;
        SceneManager.LoadScene(scene);
    }

    public void ReloadLevel() => Load(sceneName);
    public void GoToMenu() => Load(levelList != null ? levelList.menuScene : "MainMenu");

    public void NextLevel()
    {
        if (HasNext) Load(levelList.levels[levelIndex + 1].sceneName);
        else GoToMenu();
    }

    // ---------- интерфейс ----------

    // Находится ли курсор над панелью интерфейса (чтобы клик по кнопке не выбирал объекты).
    public bool IsPointerOverHud(Vector2 screenPos)
    {
        if (Paused || State == GameState.Won || State == GameState.Failed) return true;
        float yFromTop = (Screen.height - screenPos.y) / Ui.Scale;
        return yFromTop < BarHeight || yFromTop > Ui.RefHeight - 30;
    }

    void OnGUI()
    {
        Ui.Init();
        float w = Ui.BeginScaled();

        DrawWorldLabels();
        DrawTopBar(w);

        if (Paused) DrawPause(w);
        else if (State == GameState.Failed) DrawFail(w);
        else if (State == GameState.Won) DrawWin(w);
    }

    void DrawWorldLabels()
    {
        var cam = Camera.main;
        if (cam == null) return;
        float s = Ui.Scale;
        foreach (var l in WorldLabel.All)
        {
            if (l == null) continue;
            Vector3 sp = cam.WorldToScreenPoint(l.transform.position + (Vector3)l.offset);
            GUI.Label(new Rect(sp.x / s - 90, (Screen.height - sp.y) / s - 12, 180, 24), l.text, Ui.Label);
        }
    }

    void DrawTopBar(float w)
    {
        GUI.Box(new Rect(0, 0, w, BarHeight), GUIContent.none, Ui.Bar);

        float shown = State == GameState.Setup ? setupTime : lastSetupTime;
        bool inTime = shown <= setupTimeLimit;
        string timeColor = inTime ? "#ffffff" : "#ff7070";

        GUI.Label(new Rect(16, 6, w - 760, 30), levelTitle, Ui.Title);
        GUI.Label(new Rect(16, 36, w - 760, 26),
            $"Попытка: {attempts + (State == GameState.Setup ? 1 : 0)}     " +
            $"Настройка: <color={timeColor}>{shown:0.0} с</color> / {setupTimeLimit:0.#} с", Ui.Text);
        // Подсказка уровня — полоса внизу экрана.
        GUI.Box(new Rect(0, Ui.RefHeight - 30, w, 30), GUIContent.none, Ui.Bar);
        GUI.Label(new Rect(16, Ui.RefHeight - 28, w - 32, 26), hint, Ui.Small);

        // Предпросмотр звёзд: пройден / звезда на карте / время настройки.
        var preview = new[] { State == GameState.Won, starCollected, inTime && State != GameState.Failed };
        Ui.Stars(new Rect(w - 720, 22, 132, 44), preview);
        GUI.Label(new Rect(w - 720, 66, 140, 24), "финиш · звезда · время", Ui.Small);

        float x = w - 560, y = 24;
        GUI.enabled = State == GameState.Setup && !Paused;
        if (Ui.Btn(new Rect(x, y, 140, 48), "Старт (Space)")) StartRun();
        GUI.enabled = !Paused && State != GameState.Won;
        if (Ui.Btn(new Rect(x + 148, y, 140, 48), "Заново (R)")) ResetAttempt();
        GUI.enabled = State != GameState.Won;
        if (Ui.Btn(new Rect(x + 296, y, 120, 48), Paused ? "Продолжить" : "Пауза")) TogglePause();
        GUI.enabled = true;
        if (Ui.Btn(new Rect(x + 424, y, 120, 48), "Меню")) GoToMenu();
    }

    Rect CenterRect(float w, float pw, float ph) => new Rect(w / 2 - pw / 2, BarHeight + (Ui.RefHeight - BarHeight) / 2 - ph / 2, pw, ph);

    void DrawPause(float w)
    {
        var r = CenterRect(w, 440, 320);
        GUI.Box(r, GUIContent.none, Ui.Panel);
        GUI.Label(new Rect(r.x, r.y + 16, r.width, 50), "Пауза", Ui.Big);
        float bx = r.x + 60, bw = r.width - 120;
        if (Ui.Btn(new Rect(bx, r.y + 85, bw, 46), "Продолжить")) TogglePause();
        if (Ui.Btn(new Rect(bx, r.y + 139, bw, 46), "Начать уровень сначала")) ReloadLevel();
        if (Ui.Btn(new Rect(bx, r.y + 193, bw, 46), "Выйти в меню")) GoToMenu();
        Ui.VolumeRow(new Rect(r.x + 30, r.y + 260, r.width - 60, 30));
    }

    void DrawFail(float w)
    {
        var r = CenterRect(w, 520, 230);
        GUI.Box(r, GUIContent.none, Ui.Panel);
        GUI.Label(new Rect(r.x, r.y + 14, r.width, 50), "Неудача", Ui.Big);
        GUI.Label(new Rect(r.x + 20, r.y + 70, r.width - 40, 50),
            $"Причина: {failReason}.\nУровень вернётся в исходное состояние, таймер настройки обнулится.", Ui.Center);
        if (Ui.Btn(new Rect(r.x + 40, r.y + 150, 250, 50), "Попробовать снова (R)")) ResetAttempt();
        if (Ui.Btn(new Rect(r.x + 305, r.y + 150, 175, 50), "Меню")) GoToMenu();
    }

    void DrawWin(float w)
    {
        var r = CenterRect(w, 560, 400);
        GUI.Box(r, GUIContent.none, Ui.Panel);
        GUI.Label(new Rect(r.x, r.y + 12, r.width, 50), "Уровень пройден!", Ui.Big);
        Ui.Stars(new Rect(r.x + r.width / 2 - 120, r.y + 70, 240, 80), earned);

        // Три строки-критерия, у каждой своя иконка звезды.
        string[] lines =
        {
            "Уровень пройден",
            "Звезда на карте: " + (earned[1] ? "собрана" : "не собрана"),
            $"Настройка: {lastSetupTime:0.0} с (нужно не больше {setupTimeLimit:0.#} с)"
        };
        float ly = r.y + 160;
        for (int i = 0; i < 3; i++)
        {
            var icon = earned[i] ? Ui.StarFull : Ui.StarEmpty;
            if (icon != null) GUI.DrawTexture(new Rect(r.x + 40, ly + 2, 22, 22), icon, ScaleMode.ScaleToFit);
            GUI.Label(new Rect(r.x + 70, ly, r.width - 100, 26), lines[i], Ui.Text);
            ly += 28;
        }
        string extra = $"Попыток в этом заходе: {attempts}";
        var rec = SaveSystem.Get(sceneName);
        if (newRecord) extra += "     <color=#7dff8a><b>Новый рекорд!</b></color>";
        else if (rec != null) extra += $"     Рекорд: {rec.bestStars} зв. за {rec.bestAttempts} поп.";
        GUI.Label(new Rect(r.x + 40, ly + 6, r.width - 80, 26), extra, Ui.Text);

        float y = r.y + r.height - 70;
        if (HasNext)
        {
            if (Ui.Btn(new Rect(r.x + 30, y, 180, 50), "Дальше (Space)")) NextLevel();
        }
        else GUI.Label(new Rect(r.x + 30, y, 180, 50), "Последний уровень!", Ui.Center);
        if (Ui.Btn(new Rect(r.x + 220, y, 170, 50), "Ещё раз (R)")) ReloadLevel();
        if (Ui.Btn(new Rect(r.x + 400, y, 130, 50), "Меню")) GoToMenu();
    }
}
