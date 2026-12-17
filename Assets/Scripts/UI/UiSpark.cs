using UnityEngine;
using UnityEngine.UI;

// Одна искра интерфейса: летит, падает, уменьшается и гаснет, потом удаляется. Создаётся UiKit.Sparks.
public class UiSpark : MonoBehaviour
{
    public Vector2 velocity;
    public float life = 0.6f;
    public float gravity = -520f;

    RectTransform rt;
    Image img;
    float age;
    Vector2 size0;

    void Awake()
    {
        rt = (RectTransform)transform;
        img = GetComponent<Image>();
    }

    void Start() => size0 = rt.sizeDelta;

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        age += dt;
        float k = age / life;
        if (k >= 1f)
        {
            Destroy(gameObject);
            return;
        }
        velocity.y += gravity * dt;
        velocity *= 1f - 1.5f * dt;
        rt.anchoredPosition += velocity * dt;
        rt.sizeDelta = size0 * (1f - 0.6f * k);
        var c = img.color;
        c.a = 1f - k * k;
        img.color = c;
    }
}
