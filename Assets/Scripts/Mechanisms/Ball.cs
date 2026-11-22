using UnityEngine;

// Шар, который нужно доставить в корзину.
[RequireComponent(typeof(Rigidbody2D))]
public class Ball : MonoBehaviour, IResettable
{
    public float stopSpeed = 0.05f;     // ниже этой скорости шар считается остановившимся
    public float stopTimeToFail = 2f;   // сколько секунд он может стоять, прежде чем попытка проиграна

    Rigidbody2D rb;
    Vector3 startPos;
    float stillTimer;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        startPos = transform.position;
        Freeze();
    }

    public void ResetToStart() => Freeze();

    // Вернуть шар на старт и "заморозить" до нажатия Старт.
    public void Freeze()
    {
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.SetVelocity(Vector2.zero);
        rb.angularVelocity = 0;
        transform.SetPositionAndRotation(startPos, Quaternion.identity);
        rb.position = startPos;
        rb.rotation = 0;
        stillTimer = 0;
    }

    public void Launch()
    {
        stillTimer = 0;
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.WakeUp();
    }

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null || gm.State != GameState.Running || gm.Paused) return;

        Vector3 p = transform.position;
        if (p.y < -9f || Mathf.Abs(p.x) > 14f)
        {
            gm.Fail("шар вылетел за пределы уровня");
            return;
        }

        if (rb.GetVelocity().magnitude < stopSpeed)
        {
            stillTimer += Time.deltaTime;
            if (stillTimer > stopTimeToFail) gm.Fail("шар остановился, не дойдя до корзины");
        }
        else stillTimer = 0;
    }

    void OnCollisionEnter2D(Collision2D c)
    {
        float v = c.relativeVelocity.magnitude;
        if (v > 1.5f) Sfx.Play("hit", Mathf.Clamp01(v / 8f) * 0.7f);
    }
}
