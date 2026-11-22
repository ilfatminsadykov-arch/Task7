using UnityEngine;

// Тяжёлый груз, который игрок перетаскивает мышью. Остаётся физическим телом: не проходит сквозь стены.
[RequireComponent(typeof(Rigidbody2D))]
public class DraggableWeight : MonoBehaviour, IResettable
{
    public float follow = 0.3f;     // доля расстояния до курсора, проходимая за шаг физики
    public float maxSpeed = 20f;

    Rigidbody2D rb;
    Vector3 startPos;
    Vector2 target;
    bool dragging;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        startPos = transform.position;
    }

    public void BeginDrag(Vector2 p)
    {
        dragging = true;
        target = p;
        rb.gravityScale = 0;
        rb.freezeRotation = true;
        rb.angularVelocity = 0;
    }

    public void DragTo(Vector2 p) => target = p;

    public void EndDrag()
    {
        dragging = false;
        rb.gravityScale = 1;
        rb.freezeRotation = false;
        rb.SetVelocity(Vector2.zero);
    }

    void FixedUpdate()
    {
        if (!dragging) return;
        Vector2 v = (target - rb.position) * follow / Time.fixedDeltaTime;
        rb.SetVelocity(Vector2.ClampMagnitude(v, maxSpeed));
    }

    public void ResetToStart()
    {
        if (dragging) EndDrag();
        rb.SetVelocity(Vector2.zero);
        rb.angularVelocity = 0;
        transform.SetPositionAndRotation(startPos, Quaternion.identity);
        rb.position = startPos;
        rb.rotation = 0;
    }
}
