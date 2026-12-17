using UnityEngine;

// Балка, которую игрок поворачивает перед запуском шара.
public class RotatablePlatform : MonoBehaviour, IResettable
{
    public float minAngle = -45f, maxAngle = 45f;
    public Color normalColor = Color.white;
    public Color selectedColor = new Color(1f, 0.86f, 0.6f);   // коралл -> тёплый оранжевый

    SpriteRenderer sr;
    float angle, startAngle;
    bool selected;

    public float Angle => angle;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        angle = startAngle = Normalize(transform.eulerAngles.z);
        sr.color = normalColor;
    }

    static float Normalize(float a) => a > 180f ? a - 360f : a;

    public void RotateBy(float delta)
    {
        angle = Mathf.Clamp(angle + delta, minAngle, maxAngle);
        transform.rotation = Quaternion.Euler(0, 0, angle);
    }

    public void SetSelected(bool value)
    {
        selected = value;
        sr.color = selected ? selectedColor : normalColor;
    }

    // Выбранная балка мягко пульсирует подсветкой.
    void Update()
    {
        if (!selected) return;
        float k = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f);
        sr.color = Color.Lerp(normalColor, selectedColor, 0.45f + 0.55f * k);
    }

    public void ResetToStart()
    {
        angle = startAngle;
        transform.rotation = Quaternion.Euler(0, 0, angle);
        SetSelected(false);
    }
}
