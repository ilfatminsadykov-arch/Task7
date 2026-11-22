using UnityEngine;
using UnityEngine.SceneManagement;

// Главное меню: выбор уровня, звёзды и попытки по каждому уровню, громкость, сброс прогресса.
// Уровень открывается, когда пройден предыдущий.
public class MainMenu : MonoBehaviour
{
    public LevelList levelList;
    public string gameTitle = "Механизмы";
    public string subtitle = "Физическая головоломка: настрой механизмы и доставь шар в корзину";

    bool confirmReset;

    void Awake()
    {
        Time.timeScale = 1;
        AudioListener.volume = SaveSystem.Data.volume;
    }

    bool IsUnlocked(int i)
    {
        if (i == 0) return true;
        var prev = SaveSystem.Get(levelList.levels[i - 1].sceneName);
        return prev != null && prev.completed;
    }

    void OnGUI()
    {
        Ui.Init();
        float w = Ui.BeginScaled();

        GUI.Label(new Rect(0, 30, w, 60), gameTitle, Ui.Big);
        GUI.Label(new Rect(0, 90, w, 30), subtitle, Ui.Center);

        if (levelList == null)
        {
            GUI.Label(new Rect(0, 200, w, 40), "Не назначен список уровней (LevelList)", Ui.Center);
            return;
        }

        int count = levelList.levels.Count;
        float pw = 720, rowH = 76, ph = 90 + count * (rowH + 8) + 150;
        var p = new Rect(w / 2 - pw / 2, 140, pw, ph);
        GUI.Box(p, GUIContent.none, Ui.Panel);

        int totalStars = 0;
        float y = p.y + 20;
        GUI.Label(new Rect(p.x + 30, y, 400, 30), "<b>Выбор уровня</b>", Ui.Text);
        y += 40;

        for (int i = 0; i < count; i++)
        {
            var info = levelList.levels[i];
            var rec = SaveSystem.Get(info.sceneName);
            bool unlocked = IsUnlocked(i);
            if (rec != null) totalStars += rec.bestStars;

            GUI.enabled = unlocked;
            if (Ui.Btn(new Rect(p.x + 30, y, 330, rowH - 12), $"{i + 1}. {info.title}"))
                SceneManager.LoadScene(info.sceneName);
            GUI.enabled = true;

            Ui.Stars(new Rect(p.x + 380, y + 4, 120, 40), rec != null ? rec.bestStars : 0);
            string status;
            if (!unlocked) status = "закрыт: пройдите предыдущий";
            else if (rec == null || !rec.completed) status = "не пройден";
            else status = $"за {rec.bestAttempts} {Word(rec.bestAttempts)}\nлучшая настройка {rec.bestSetupTime:0.0} с";
            GUI.Label(new Rect(p.x + 510, y, 200, rowH - 12), status, Ui.Small);
            y += rowH + 8;
        }

        GUI.Label(new Rect(p.x + 30, y, 400, 30), $"Звёзд собрано: <b>{totalStars} / {count * 3}</b>", Ui.Text);
        y += 40;
        Ui.VolumeRow(new Rect(p.x + 30, y, 400, 30));

        if (Ui.Btn(new Rect(p.x + 450, y - 6, 240, 42), confirmReset ? "Точно сбросить?" : "Сбросить прогресс"))
        {
            if (confirmReset) { SaveSystem.ResetProgress(); confirmReset = false; }
            else confirmReset = true;
        }
        y += 52;
        if (Ui.Btn(new Rect(p.x + 30, y, 160, 42), "Выход")) Quit();
        GUI.Label(new Rect(p.x + 210, y, 480, 44),
            "Управление: ЛКМ — выбрать балку / тащить груз, Q/E или колесо — поворот, Space — старт, R — заново, Esc — пауза",
            Ui.Small);
    }

    static string Word(int n)
    {
        int a = n % 100, b = n % 10;
        if (a >= 11 && a <= 14) return "попыток";
        if (b == 1) return "попытку";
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
