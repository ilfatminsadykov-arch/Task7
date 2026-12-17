using UnityEngine;

// Звезда на карте: засчитывается, если шар пролетит через неё во время попытки.
public class StarPickup : MonoBehaviour, IResettable
{
    public float swayAngle = 12f;
    public float bobAmplitude = 0.12f;
    public float bobSpeed = 2f;

    SpriteRenderer sr;
    Collider2D col;
    Vector3 basePos, baseScale;
    bool collected;
    float pop;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        col = GetComponent<Collider2D>();
        basePos = transform.position;
        baseScale = transform.localScale;
    }

    void Update()
    {
        if (collected)
        {
            // Анимация сбора: звезда увеличивается и исчезает.
            if (pop < 1f)
            {
                pop += Time.deltaTime * 3f;
                transform.localScale = baseScale * (1f + pop);
                var c = sr.color; c.a = 1f - pop; sr.color = c;
                if (pop >= 1f) sr.enabled = false;
            }
            return;
        }
        // покачивается, "дышит" и плавает вверх-вниз
        transform.position = basePos + Vector3.up * Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;
        transform.rotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * bobSpeed * 0.7f) * swayAngle);
        transform.localScale = baseScale * (1f + 0.06f * Mathf.Sin(Time.time * 4f));
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (collected) return;
        var gm = GameManager.Instance;
        if (gm == null || gm.State != GameState.Running || other.GetComponent<Ball>() == null) return;
        collected = true;
        col.enabled = false;
        pop = 0;
        gm.OnStarCollected();
        Fx.Burst(transform.position, Palette.Yellow, 26, 6f, 0.6f, 0.8f);
    }

    public void ResetToStart()
    {
        collected = false;
        pop = 0;
        col.enabled = true;
        sr.enabled = true;
        sr.color = Color.white;
        transform.localScale = baseScale;
        transform.SetPositionAndRotation(basePos, Quaternion.identity);
    }
}
