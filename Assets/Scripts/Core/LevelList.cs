using System;
using System.Collections.Generic;
using UnityEngine;

// Список уровней игры (порядок = порядок открытия). Новый уровень: создать сцену, добавить строку сюда
// и сцену в Build Settings.
[CreateAssetMenu(menuName = "Task7/Level List", fileName = "LevelList")]
public class LevelList : ScriptableObject
{
    public string menuScene = "MainMenu";
    public List<LevelInfo> levels = new List<LevelInfo>();

    public int IndexOf(string sceneName) => levels.FindIndex(l => l.sceneName == sceneName);
}

[Serializable]
public class LevelInfo
{
    public string sceneName;
    public string title;
}
