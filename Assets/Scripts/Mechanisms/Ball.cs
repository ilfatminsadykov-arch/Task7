using UnityEngine;

// Шар, который нужно доставить в корзину.
[RequireComponent(typeof(Rigidbody2D))]
public class Ball : MonoBehaviour, IResettable
{
    public float stopSpeed = 0.2f;      // ниже этой скорости шар считается остановившимся
                                        // (0.2, а не меньше: после отскока шар может долго "ползти")
    public float stopTimeToFail = 2f;   // сколько секунд он может стоять, прежде чем попытка проиграна

    Rigidbody2D rb;
    SpriteRenderer sr;
    Vector3 startPos;
    float stillTimer;
    float trailTimer;

    static readonly Color TrailColor = new Color(1f, 1f, 1f, 0.4f);
    static readonly Color HitColor = new Color(1f, 0.95f, 0.85f);

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        startPos = transform.position;
        Freeze();
    }

    public void ResetToStart() => Freeze();

    // Вернуть шар на старт и "заморозить" до нажатия Старт.
    public void Freeze()
    {
        InTube = false;
        rb.simulated = true;
        if (sr != null) sr.enabled = true;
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

    // ---------- пневмотруба ----------

    public bool InTube { get; private set; }

    public void EnterTube()
    {
        InTube = true;
        rb.simulated = false;
        if (sr != null) sr.enabled = false;
    }

    public void ExitTube(Vector2 pos, Vector2 velocity)
    {
        transform.position = pos;
        rb.position = pos;
        rb.simulated = true;
        if (sr != null) sr.enabled = true;
        rb.SetVelocity(velocity);
        rb.angularVelocity = 0;
        stillTimer = 0;
        InTube = false;
    }

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null || gm.State != GameState.Running || gm.Paused || InTube) return;

        Vector3 p = transform.position;
        if (p.y < -9f || Mathf.Abs(p.x) > 14f)
        {
            gm.Fail("шар вылетел за пределы уровня");
            return;
        }

        float speed = rb.GetVelocity().magnitude;

        // мягкий белый след за быстрым шаром
        trailTimer -= Time.deltaTime;
        if (speed > 2f && trailTimer <= 0f)
        {
            trailTimer = 0.025f;
            Fx.Ghost(p, TrailColor, 1.1f);
        }

        if (speed < stopSpeed)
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
        // сильный удар — брызги и лёгкая тряска
        if (v > 4f && c.contactCount > 0)
        {
            Fx.Burst(c.GetContact(0).point, HitColor, 6, 3f, 0.4f, 0.35f);
            CameraShake.Add(Mathf.Clamp01((v - 4f) / 20f) * 0.3f);
        }
    }
}
