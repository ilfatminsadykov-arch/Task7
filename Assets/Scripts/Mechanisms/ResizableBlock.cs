using UnityEngine;

// Размер объекта задаётся одним полем: подгоняет и картинку (Sliced/Tiled), и коллайдер.
// Удобно для балок, стен, ворот: меняете Size в инспекторе — всё растягивается само.
[ExecuteAlways]
public class ResizableBlock : MonoBehaviour
{
    public Vector2 size = Vector2.one;

    void Awake() => Apply();

#if UNITY_EDITOR
    void OnValidate()
    {
        UnityEditor.EditorApplication.delayCall += () => { if (this != null) Apply(); };
    }
#endif

    public void Apply()
    {
        var sr = GetComponent<SpriteRenderer>();
        if (sr != null && sr.drawMode != SpriteDrawMode.Simple) sr.size = size;
        var bc = GetComponent<BoxCollider2D>();
        if (bc != null) bc.size = size;
    }
}
