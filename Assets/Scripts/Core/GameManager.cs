using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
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
    [Tooltip("Запуск дольше этого (шар застрял или прыгает по кругу) считается неудачей, секунд")]
    public float runTimeLimit = 30f;

    [Header("Ссылки")]
    public Ball ball;
    public PlayerTools tools;

    public GameState State { get; private set; } = GameState.Setup;
    public bool Paused { get; private set; }

    readonly List<IResettable> resettables = new List<IResettable>();
    int attempts;
    float setupTime, lastSetupTime, runTime;
    bool starCollected;
    bool[] earned = new bool[3];
    bool newRecord;
    string failReason = "";
    string sceneName, levelTitle, levelName;
    int levelIndex = -1;

    // Данные для интерфейса (LevelHud).
    public int Attempts => attempts;
    public int CurrentAttempt => attempts + (State == GameState.Setup ? 1 : 0);
    public float SetupTime => setupTime;
    public float LastSetupTime => lastSetupTime;
    public bool StarCollected => starCollected;
    public bool[] Earned => earned;
    public bool NewRecord => newRecord;
    public string FailReason => failReason;
    public string LevelTitle => levelTitle;            // "Уровень 1. Балка"
    public string LevelName => levelName;              // "Балка"
    public int LevelNumber => levelIndex + 1;          // 0, если уровня нет в списке
    public string SceneName => sceneName;

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1;
        AudioListener.volume = SaveSystem.Data.volume;
        if (tools == null) tools = GetComponent<PlayerTools>();

        sceneName = SceneManager.GetActiveScene().name;
        levelIndex = levelList != null ? levelList.IndexOf(sceneName) : -1;
        levelName = levelIndex >= 0 ? levelList.levels[levelIndex].title : sceneName;
        levelTitle = levelIndex >= 0 ? $"Уровень {levelIndex + 1}. {levelName}" : sceneName;
    }

    void Start()
    {
        // Все объекты, которые умеют возвращаться в начальное состояние.
        foreach (var mb in FindObjectsByType<MonoBehaviour>())
            if (mb is IResettable r) resettables.Add(r);

        gameObject.AddComponent<LevelHud>().Init(this);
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
                runTime += Time.deltaTime;
                if (GameInput.RetryPressed) ResetAttempt();   // прервать попытку (она засчитана)
                else if (runTime > runTimeLimit) Fail("шар слишком долго не может добраться до корзины");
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
        runTime = 0;
        State = GameState.Running;
        if (tools != null) tools.Deselect();
        ball.Launch();
        Sfx.Play("start");
        Fx.Puff(ball.transform.position, 6);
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
        Vector2 p = ball.transform.position;
        Fx.Confetti(p, 60);
        Fx.Burst(p, Palette.Yellow, 16, 5f, 0.5f, 0.8f);
        CameraShake.Add(0.3f);
    }

    public void Fail(string reason)
    {
        if (State != GameState.Running) return;
        State = GameState.Failed;
        failReason = reason;
        Sfx.Play("fail");
        Fx.Puff(ball.transform.position, 12, new Color(0.45f, 0.42f, 0.6f, 0.45f), 0.7f);
        CameraShake.Add(0.25f);
    }

    public void TogglePause()
    {
        if (State == GameState.Won) return;
        Paused = !Paused;
        Time.timeScale = Paused ? 0 : 1;
    }

    // ---------- переходы между сценами ----------

    public bool HasNext => levelList != null && levelIndex >= 0 && levelIndex + 1 < levelList.levels.Count;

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

    // Находится ли курсор над интерфейсом (чтобы клик по кнопке не выбирал объекты на сцене).
    // Все плашки интерфейса ловят луч, поэтому достаточно спросить EventSystem.
    public bool IsPointerOverHud(Vector2 screenPos)
    {
        if (Paused || State == GameState.Won || State == GameState.Failed) return true;
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }
}
