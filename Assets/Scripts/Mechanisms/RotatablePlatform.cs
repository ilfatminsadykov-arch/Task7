using UnityEngine;

// Балка, которую игрок поворачивает перед запуском шара.
public class RotatablePlatform : MonoBehaviour, IResettable
{
    public float minAngle = -45f, maxAngle = 45f;
    public Color normalColor = Color.white;
    public Color selectedColor = new Color(1f, 0.9f, 0.45f);

    SpriteRenderer sr;
    float angle, startAngle;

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

    public void SetSelected(bool selected) => sr.color = selected ? selectedColor : normalColor;

    public void ResetToStart()
    {
        angle = startAngle;
        transform.rotation = Quaternion.Euler(0, 0, angle);
        SetSelected(false);
    }
}
