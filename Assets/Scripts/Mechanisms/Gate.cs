using UnityEngine;

// Ворота: плавно поднимаются, когда открыты, и опускаются, когда закрыты.
[RequireComponent(typeof(Rigidbody2D))]
public class Gate : MonoBehaviour
{
    public Vector2 openOffset = new Vector2(0, 5.5f);
    public float speed = 4f;
    public bool Open { get; set; }

    Rigidbody2D rb;
    Vector2 closedPos;
    bool wasOpen;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        closedPos = transform.position;
    }

    void FixedUpdate()
    {
        if (Open != wasOpen)
        {
            // ворота сдвинулись — клуб пара у основания и лёгкий толчок
            wasOpen = Open;
            var size = GetComponent<ResizableBlock>();
            float half = size != null ? size.size.y / 2f : 2.5f;
            Fx.Puff(closedPos + Vector2.down * (half - 0.2f), 8);
            CameraShake.Add(0.08f);
        }

        Vector2 target = Open ? closedPos + openOffset : closedPos;
        rb.MovePosition(Vector2.MoveTowards(rb.position, target, speed * Time.fixedDeltaTime));
    }
}
