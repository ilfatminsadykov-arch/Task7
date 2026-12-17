using UnityEngine;

// Мягкая тень под объектом: копия его спрайта полупрозрачным сиреневым цветом, сдвинутая вниз.
// Тень лежит позади всех объектов уровня (sortingOrder -20), поэтому не перекрывает соседей.
// Следит за объектом каждый кадр: поворот, размер (Sliced), видимость.
[DisallowMultipleComponent]
public class DropShadow : MonoBehaviour
{
    public SpriteRenderer source;               // если пусто — SpriteRenderer на этом объекте
    public Vector2 offset = new Vector2(0.05f, -0.13f);
    public int sortingOrder = -20;

    SpriteRenderer sh;

    void Start()
    {
        if (source == null) source = GetComponent<SpriteRenderer>();
        if (source == null) { enabled = false; return; }
        var go = new GameObject("Shadow");
        go.transform.SetParent(source.transform, false);
        sh = go.AddComponent<SpriteRenderer>();
        sh.sharedMaterial = source.sharedMaterial;
        sh.sortingOrder = sortingOrder;
        sh.color = Palette.Shadow;
        LateUpdate();
    }

    void LateUpdate()
    {
        if (sh == null) return;
        sh.sprite = source.sprite;
        sh.drawMode = source.drawMode;
        if (source.drawMode != SpriteDrawMode.Simple) sh.size = source.size;
        sh.flipX = source.flipX;
        sh.enabled = source.enabled && source.gameObject.activeInHierarchy;
        var t = sh.transform;
        t.position = source.transform.position + (Vector3)offset;
        t.rotation = source.transform.rotation;
    }
}
