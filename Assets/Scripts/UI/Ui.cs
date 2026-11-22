using UnityEngine;

// Общий стиль интерфейса (IMGUI). Текстуры лежат в Resources/UI.
// Интерфейс рассчитан на высоту 720 и масштабируется под экран.
public static class Ui
{
    public const float RefHeight = 720f;

    public static GUIStyle Panel, Bar, Button, Title, Big, Text, Small, Center, Label;
    public static Texture2D StarFull, StarEmpty;
    static bool ready;

    public static float Scale => Screen.height / RefHeight;

    public static void Init()
    {
        if (ready && Panel != null && Panel.normal.background != null) return;
        ready = true;

        var panel = Resources.Load<Texture2D>("UI/panel");
        var bar = Resources.Load<Texture2D>("UI/bar");
        var btn = Resources.Load<Texture2D>("UI/button");
        var btnHover = Resources.Load<Texture2D>("UI/button_hover");
        var btnActive = Resources.Load<Texture2D>("UI/button_active");
        StarFull = Resources.Load<Texture2D>("UI/star_full");
        StarEmpty = Resources.Load<Texture2D>("UI/star_empty");

        Panel = new GUIStyle(GUI.skin.box) { border = new RectOffset(14, 14, 14, 14), padding = new RectOffset(18, 18, 14, 14) };
        if (panel != null) Panel.normal.background = panel;

        Bar = new GUIStyle(GUI.skin.box) { border = new RectOffset(8, 8, 8, 8) };
        if (bar != null) Bar.normal.background = bar;

        Button = new GUIStyle(GUI.skin.button)
        {
            fontSize = 18,
            alignment = TextAnchor.MiddleCenter,
            border = new RectOffset(12, 12, 12, 12),
            padding = new RectOffset(10, 10, 6, 6)
        };
        if (btn != null)
        {
            Button.normal.background = btn;
            Button.hover.background = btnHover != null ? btnHover : btn;
            Button.active.background = btnActive != null ? btnActive : btn;
            Button.focused.background = btn;
        }
        Button.normal.textColor = Button.hover.textColor = Button.active.textColor = Button.focused.textColor = Color.white;

        Text = new GUIStyle(GUI.skin.label) { fontSize = 17, richText = true, wordWrap = true };
        Text.normal.textColor = new Color(0.92f, 0.95f, 1f);
        Small = new GUIStyle(Text) { fontSize = 14 };
        Small.normal.textColor = new Color(0.75f, 0.82f, 0.95f);
        Title = new GUIStyle(Text) { fontSize = 22, fontStyle = FontStyle.Bold, wordWrap = false };
        Big = new GUIStyle(Text) { fontSize = 40, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = false };
        Center = new GUIStyle(Text) { alignment = TextAnchor.MiddleCenter };
        Label = new GUIStyle(Small) { alignment = TextAnchor.MiddleCenter, fontSize = 14, wordWrap = false };
        Label.normal.textColor = new Color(0.85f, 0.92f, 1f, 0.9f);
    }

    // Включить масштабирование. Возвращает ширину экрана в "условных" пикселях.
    public static float BeginScaled()
    {
        float s = Scale;
        GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1));
        return Screen.width / s;
    }

    public static bool Btn(Rect r, string text)
    {
        if (GUI.Button(r, text, Button))
        {
            Sfx.Play("click", 0.6f);
            return true;
        }
        return false;
    }

    // Ряд из трёх звёзд: earned[i] — получена ли i-я звезда.
    public static void Stars(Rect r, bool[] earned)
    {
        float size = Mathf.Min(r.height, r.width / earned.Length);
        for (int i = 0; i < earned.Length; i++)
        {
            var cell = new Rect(r.x + i * size, r.y, size, size);
            var tex = earned[i] ? StarFull : StarEmpty;
            if (tex != null) GUI.DrawTexture(cell, tex, ScaleMode.ScaleToFit);
            else GUI.Label(cell, earned[i] ? "*" : "-", Center);
        }
    }

    public static void Stars(Rect r, int count, int total = 3)
    {
        var arr = new bool[total];
        for (int i = 0; i < total; i++) arr[i] = i < count;
        Stars(r, arr);
    }

    // Строка с ползунком громкости (значение сохраняется).
    public static void VolumeRow(Rect r)
    {
        GUI.Label(new Rect(r.x, r.y, 120, r.height), "Громкость", Text);
        float v = GUI.HorizontalSlider(new Rect(r.x + 125, r.y + r.height / 2 - 6, r.width - 185, 14), SaveSystem.Data.volume, 0f, 1f);
        GUI.Label(new Rect(r.xMax - 55, r.y, 55, r.height), Mathf.RoundToInt(v * 100) + "%", Text);
        if (Mathf.Abs(v - SaveSystem.Data.volume) > 0.001f) SaveSystem.SetVolume(v);
    }
}
