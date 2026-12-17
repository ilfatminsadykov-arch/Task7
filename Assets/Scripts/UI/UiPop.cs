using UnityEngine;

// Появление окна: масштаб 0.6 -> 1 с лёгким перелётом и проявление по прозрачности.
// UiPop.Play(окно, задержка). Работает на unscaled time (на паузе тоже).
[RequireComponent(typeof(RectTransform))]
public class UiPop : MonoBehaviour
{
    public float duration = 0.35f;

    CanvasGroup group;
    float t;

    public static void Play(GameObject go, float delay = 0f)
    {
        var p = go.GetComponent<UiPop>();
        if (p == null) p = go.AddComponent<UiPop>();
        p.Restart(delay);
    }

    void Restart(float delay)
    {
        group = GetComponent<CanvasGroup>();
        if (group == null) group = gameObject.AddComponent<CanvasGroup>();
        t = -delay;
        Apply(0f);
        enabled = true;
    }

    void Update()
    {
        t += Time.unscaledDeltaTime;
        float k = Mathf.Clamp01(t / duration);
        Apply(k);
        if (k >= 1f) enabled = false;
    }

    void Apply(float k)
    {
        float s = Mathf.LerpUnclamped(0.6f, 1f, UiKit.BackOut(k));
        transform.localScale = new Vector3(s, s, 1f);
        if (group != null) group.alpha = Mathf.Clamp01(k * 2.5f);
    }
}
