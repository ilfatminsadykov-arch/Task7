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

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        closedPos = transform.position;
    }

    void FixedUpdate()
    {
        Vector2 target = Open ? closedPos + openOffset : closedPos;
        rb.MovePosition(Vector2.MoveTowards(rb.position, target, speed * Time.fixedDeltaTime));
    }
}
