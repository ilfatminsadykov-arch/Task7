using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Живая кнопка: чуть увеличивается под курсором, сжимается при нажатии, надпись и значок бледнеют у выключенной.
// Работает на unscaled time, поэтому анимируется и на паузе.
public class UiButtonFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    public Transform scaleTarget;   // что увеличивать (по умолчанию — саму кнопку)

    Selectable sel;
    Graphic[] content;   // надпись и значок (всё, кроме самой подложки)
    bool over, down;
    float scale = 1f;

    void Start()
    {
        sel = GetComponent<Selectable>();
        var list = new System.Collections.Generic.List<Graphic>();
        foreach (var g in GetComponentsInChildren<Graphic>(true))
            if (g.gameObject != gameObject) list.Add(g);
        content = list.ToArray();
    }

    void OnDisable()
    {
        over = down = false;
        scale = 1f;
        (scaleTarget != null ? scaleTarget : transform).localScale = Vector3.one;
    }

    public void OnPointerEnter(PointerEventData e) => over = true;
    public void OnPointerExit(PointerEventData e) { over = false; down = false; }
    public void OnPointerDown(PointerEventData e) => down = true;
    public void OnPointerUp(PointerEventData e) => down = false;

    void Update()
    {
        bool active = sel == null || sel.IsInteractable();
        float target = !active ? 1f : down ? 0.95f : over ? 1.06f : 1f;
        // в покое масштаб не трогаем — его может анимировать UiPop (появление окна или карточки)
        if (!(Mathf.Approximately(target, 1f) && Mathf.Abs(scale - 1f) < 0.001f))
        {
            scale = Mathf.Lerp(scale, target, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
            if (Mathf.Abs(scale - target) < 0.001f) scale = target;
            (scaleTarget != null ? scaleTarget : transform).localScale = new Vector3(scale, scale, 1f);
        }
        if (content == null) return;
        foreach (var g in content)
        {
            if (g == null) continue;
            var c = g.color;
            c.a = active ? 1f : 0.4f;
            g.color = c;
        }
    }
}
