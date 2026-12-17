using UnityEngine;

// Общая палитра игры (стиль «мягкий минимализм»): одни и те же цвета у спрайтов, интерфейса и эффектов.
// Правило: тёмно-синее — неподвижное, коралловое — то, с чем можно взаимодействовать.
public static class Palette
{
    static Color C(int r, int g, int b, float a = 1f) => new Color(r / 255f, g / 255f, b / 255f, a);

    public static readonly Color Ink = C(61, 64, 91);          // детали и основной текст
    public static readonly Color Muted = C(110, 112, 140);     // второстепенный текст
    public static readonly Color Coral = C(224, 122, 95);      // интерактивное, главная кнопка
    public static readonly Color CoralLight = C(240, 152, 126);
    public static readonly Color Cream = C(242, 204, 143);     // шар
    public static readonly Color Mint = C(129, 178, 154);      // корзина, «включено», успех
    public static readonly Color Yellow = C(255, 196, 61);     // звёзды
    public static readonly Color Teal = C(84, 152, 168);       // ворота
    public static readonly Color Lavender = C(156, 137, 184);  // пневмотруба
    public static readonly Color Shadow = C(70, 50, 110, 0.22f);   // мягкие тени
    public static readonly Color Off = C(200, 196, 220);       // лампа «выключено»

    public static readonly Color[] Confetti = { Coral, Mint, Yellow, Lavender, C(120, 180, 230) };
}
