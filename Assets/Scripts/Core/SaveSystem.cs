using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
public class LevelRecord
{
    public string scene;
    public bool completed;
    public int bestStars;
    public int bestAttempts;          // попыток в лучшем заходе
    public float bestSetupTime = -1;  // лучшее время настройки, с
}

[Serializable]
public class SaveData
{
    public float volume = 0.8f;
    public List<LevelRecord> levels = new List<LevelRecord>();
}

// Прогресс игрока в JSON-файле: Application.persistentDataPath/progress.json
public static class SaveSystem
{
    static SaveData data;

    public static string FilePath => Path.Combine(Application.persistentDataPath, "progress.json");

    public static SaveData Data
    {
        get
        {
            if (data == null) Load();
            return data;
        }
    }

    public static void Load()
    {
        data = null;
        try
        {
            if (File.Exists(FilePath)) data = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
        }
        catch (Exception e)
        {
            Debug.LogWarning("Не удалось прочитать сохранение: " + e.Message);
        }
        if (data == null) data = new SaveData();
        if (data.levels == null) data.levels = new List<LevelRecord>();
    }

    public static void Save()
    {
        try
        {
            File.WriteAllText(FilePath, JsonUtility.ToJson(Data, true));
        }
        catch (Exception e)
        {
            Debug.LogWarning("Не удалось записать сохранение: " + e.Message);
        }
    }

    public static LevelRecord Get(string scene) => Data.levels.Find(r => r.scene == scene);

    // Записать результат прохождения. Возвращает true, если это новый лучший результат:
    // больше звёзд, а при равных звёздах — меньше попыток.
    public static bool SubmitResult(string scene, int stars, int attempts, float setupTime)
    {
        var r = Get(scene);
        if (r == null)
        {
            r = new LevelRecord { scene = scene };
            Data.levels.Add(r);
        }

        bool better = !r.completed || stars > r.bestStars || (stars == r.bestStars && attempts < r.bestAttempts);
        r.completed = true;
        if (better)
        {
            r.bestStars = stars;
            r.bestAttempts = attempts;
        }
        if (r.bestSetupTime < 0 || setupTime < r.bestSetupTime) r.bestSetupTime = setupTime;
        Save();
        return better;
    }

    public static void SetVolume(float v)
    {
        Data.volume = Mathf.Clamp01(v);
        AudioListener.volume = Data.volume;
        Save();
    }

    public static void ResetProgress()
    {
        Data.levels.Clear();
        Save();
    }
}
