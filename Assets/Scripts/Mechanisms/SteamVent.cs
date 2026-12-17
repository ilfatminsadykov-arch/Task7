using UnityEngine;

// Паровой клапан: включается кликом во время подготовки. Когда шар во время запуска
// находится в столбе пара (прямоугольник над клапаном), пар разгоняет его до targetVelocity:
// вес шара компенсируется, а скорость плавно подтягивается к заданной (responsiveness).
// Так подъём предсказуем и не зависит от того, с какой скоростью шар влетел в шахту.
public class SteamVent : MonoBehaviour, IResettable, IClickable
{
    public Vector2 zoneOffset = new Vector2(0, 5f);   // центр столба пара относительно клапана
    public Vector2 zoneSize = new Vector2(3f, 10f);
    public Vector2 targetVelocity = new Vector2(0, 4f);
    public float responsiveness = 5f;
    public SpriteRenderer lamp;
    public Color offColor = Palette.Off;
    public Color onColor = Palette.Mint;

    public bool On { get; private set; }
    float puffTimer;

    Vector2 ZoneCenter => (Vector2)transform.position + zoneOffset;

    void Awake() => Apply();

    public void Click()
    {
        On = !On;
        Apply();
        Sfx.Play(On ? "gate_open" : "gate_close", 0.6f);
        Fx.Puff((Vector2)transform.position + Vector2.up * 0.3f, On ? 10 : 4);
    }

    public void ResetToStart()
    {
        On = false;
        Apply();
    }

    void Apply()
    {
        if (lamp != null) lamp.color = On ? onColor : offColor;
    }

    bool Contains(Vector2 p)
    {
        Vector2 d = p - ZoneCenter;
        return Mathf.Abs(d.x) <= zoneSize.x / 2 && Mathf.Abs(d.y) <= zoneSize.y / 2;
    }

    void FixedUpdate()
    {
        var gm = GameManager.Instance;
        if (!On || gm == null || gm.State != GameState.Running) return;
        foreach (var col in Physics2D.OverlapBoxAll(ZoneCenter, zoneSize, 0))
        {
            var ball = col.GetComponent<Ball>();
            var rb = col.attachedRigidbody;
            if (ball == null || rb == null || !rb.simulated || !Contains(rb.position)) continue;
            Vector2 antiGravity = -Physics2D.gravity * rb.gravityScale * rb.mass;
            rb.AddForce(antiGravity + rb.mass * responsiveness * (targetVelocity - rb.GetVelocity()));
        }
    }

    // Пар виден и во время подготовки — сразу понятно, что клапан включён.
    void Update()
    {
        if (!On || Time.deltaTime <= 0) return;
        puffTimer -= Time.deltaTime;
        if (puffTimer > 0) return;
        puffTimer = 0.07f;
        Vector2 c = ZoneCenter;
        float x = c.x + Random.Range(-0.4f, 0.4f) * zoneSize.x;
        float y = transform.position.y + Random.Range(0.1f, 0.6f) * zoneSize.y;
        Fx.Puff(new Vector2(x, y), 1, new Color(1f, 1f, 1f, 0.32f), 0.5f);
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.6f, 0.9f, 1f, 0.6f);
        Gizmos.DrawWireCube(ZoneCenter, zoneSize);
    }
}
