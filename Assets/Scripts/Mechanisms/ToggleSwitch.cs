using UnityEngine;

// Стрелка: доска с двумя положениями, переключается кликом во время подготовки.
// В одном положении направляет шар в одну сторону, в другом — в другую. Подбирать угол не нужно.
// Лампа на оси: светло-серая — положение "выкл" (как на старте), мятная — "вкл".
public class ToggleSwitch : MonoBehaviour, IResettable, IClickable
{
    public float offAngle = 28f;
    public float onAngle = -28f;
    public float turnSpeed = 400f;            // градусов в секунду при перекидывании
    public SpriteRenderer lamp;
    public Color offColor = Palette.Off;
    public Color onColor = Palette.Mint;

    public bool On { get; private set; }
    float angle;

    void Awake()
    {
        angle = offAngle;
        Apply();
    }

    public void Click()
    {
        On = !On;
        Fx.Burst(transform.position, On ? onColor : offColor, 8, 2.5f, 0.35f, 0.4f, -2f);
    }

    public void ResetToStart()
    {
        On = false;
        angle = offAngle;
        Apply();
    }

    void Update()
    {
        float target = On ? onAngle : offAngle;
        if (!Mathf.Approximately(angle, target))
        {
            angle = Mathf.MoveTowards(angle, target, turnSpeed * Time.deltaTime);
            transform.rotation = Quaternion.Euler(0, 0, angle);
        }
        if (lamp != null)
        {
            float pulse = On ? 0.88f + 0.12f * Mathf.Sin(Time.unscaledTime * 5f) : 1f;
            var c = (On ? onColor : offColor) * pulse;
            c.a = 1f;
            lamp.color = c;
        }
    }

    void Apply()
    {
        transform.rotation = Quaternion.Euler(0, 0, angle);
        if (lamp != null) lamp.color = On ? onColor : offColor;
    }
}
