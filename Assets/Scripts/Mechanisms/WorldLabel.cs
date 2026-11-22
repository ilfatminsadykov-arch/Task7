using System.Collections.Generic;
using UnityEngine;

// Подпись над объектом на сцене (рисует GameManager).
public class WorldLabel : MonoBehaviour
{
    public string text = "Объект";
    public Vector2 offset = new Vector2(0, 0.8f);

    public static readonly List<WorldLabel> All = new List<WorldLabel>();

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);
}
