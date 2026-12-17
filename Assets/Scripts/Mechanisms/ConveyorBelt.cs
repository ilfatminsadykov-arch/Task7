using UnityEngine;

// Конвейер: лента везёт всё, что на ней лежит, со скоростью speed влево или вправо.
// Клик во время подготовки меняет направление. Сила подтягивает скорость предмета вдоль ленты
// к скорости ленты (как сцепление), поэтому шар едет ровно, а не разгоняется бесконечно.
// Белые шевроны на ленте бегут в сторону движения. Проверено в Box2D: Tools/sim_levels.py (LEVEL_TC).
[RequireComponent(typeof(ResizableBlock))]
public class ConveyorBelt : MonoBehaviour, IResettable, IClickable
{
    public float speed = 3f;
    public float grip = 8f;                 // насколько быстро предмет подхватывает скорость ленты
    public bool startRight = false;         // направление на старте уровня
    public Sprite chevronSprite;
    public float chevronStep = 0.6f;

    public bool Right { get; private set; }

    Transform[] chevrons;
    SpriteRenderer[] chevronSr;
    float scroll, length;

    void Awake()
    {
        Right = startRight;
        BuildChevrons();
    }

    void BuildChevrons()
    {
        length = GetComponent<ResizableBlock>().size.x;
        var sr = GetComponent<SpriteRenderer>();
        int n = Mathf.Max(1, Mathf.FloorToInt((length - 0.4f) / chevronStep));
        chevrons = new Transform[n];
        chevronSr = new SpriteRenderer[n];
        for (int i = 0; i < n; i++)
        {
            var go = new GameObject("Chevron");
            go.transform.SetParent(transform, false);
            var csr = go.AddComponent<SpriteRenderer>();
            csr.sprite = chevronSprite;
            csr.sortingOrder = (sr != null ? sr.sortingOrder : 0) + 1;
            if (sr != null) csr.sharedMaterial = sr.sharedMaterial;
            chevrons[i] = go.transform;
            chevronSr[i] = csr;
        }
    }

    public void Click()
    {
        Right = !Right;
        Fx.Burst(transform.position, Palette.Coral, 8, 2.5f, 0.35f, 0.4f, -2f);
    }

    public void ResetToStart() => Right = startRight;

    void Update()
    {
        if (chevrons == null) return;
        scroll += (Right ? 1f : -1f) * speed * 0.35f * Time.deltaTime;
        float usable = length - 0.4f;
        int n = chevrons.Length;
        float step = usable / n;
        for (int i = 0; i < n; i++)
        {
            float u = Mathf.Repeat(i * step + scroll, usable);       // 0..usable
            chevrons[i].localPosition = new Vector3(-usable / 2 + u, 0, 0);
            chevrons[i].localScale = new Vector3(Right ? 1f : -1f, 1f, 1f);
            // у краёв шеврон тает — бегущая лента без резких появлений
            float edge = Mathf.Clamp01(Mathf.Min(u, usable - u) / 0.3f);
            chevronSr[i].color = new Color(1, 1, 1, 0.9f * edge);
        }
    }

    void OnCollisionStay2D(Collision2D c)
    {
        var gm = GameManager.Instance;
        if (gm != null && gm.State != GameState.Running) return;
        var rb = c.rigidbody;
        if (rb == null || !rb.simulated || rb.bodyType != RigidbodyType2D.Dynamic) return;
        Vector2 t = transform.right;
        float along = Vector2.Dot(rb.GetVelocity(), t);
        float target = (Right ? 1f : -1f) * speed;
        rb.AddForce(t * (rb.mass * grip * (target - along)));
    }
}
