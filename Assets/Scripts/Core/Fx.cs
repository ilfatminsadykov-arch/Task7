using System.Collections.Generic;
using UnityEngine;

// Лёгкие эффекты частиц на обычных спрайтах (без настройки ParticleSystem и материалов):
// искры, мягкие облачка, конфетти, след шара. Картинки — Resources/Fx/spark, smoke, confetti.
// Fx.Burst(позиция, цвет, количество) — разлёт искр; Fx.Puff — облачко; Fx.Confetti — праздничный разлёт;
// Fx.Ghost — точка следа.
// Время обычное (Time.deltaTime), поэтому на паузе частицы замирают вместе с игрой.
public class Fx : MonoBehaviour
{
    class Particle
    {
        public Transform t;
        public SpriteRenderer sr;
        public Vector2 v;
        public float age, life, gravity, drag, spin, size0, size1;
        public Color color;
        public bool alive;
    }

    const int MaxParticles = 400;
    const int SparkOrder = 30, SmokeOrder = 25, TrailOrder = 9;

    static Fx instance;
    readonly List<Particle> particles = new List<Particle>();
    Sprite spark, smoke, confetti;
    Material material;

    static Fx Get()
    {
        if (instance == null) instance = new GameObject("Fx").AddComponent<Fx>();
        return instance;
    }

    void Awake()
    {
        spark = LoadSprite("Fx/spark", 128f);
        smoke = LoadSprite("Fx/smoke", 100f);
        confetti = LoadSprite("Fx/confetti", 100f);
        // Тот же материал, что у спрайтов уровня (неосвещаемый) — иначе в URP 2D частицы были бы тёмными.
        var gm = GameManager.Instance;
        if (gm != null && gm.ball != null)
        {
            var sr = gm.ball.GetComponent<SpriteRenderer>();
            if (sr != null) material = sr.sharedMaterial;
        }
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    static Sprite LoadSprite(string path, float ppu)
    {
        var tex = Resources.Load<Texture2D>(path);
        if (tex == null)
        {
            Debug.LogWarning("Нет текстуры Resources/" + path);
            return null;
        }
        return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), ppu);
    }

    Particle Take()
    {
        foreach (var p in particles)
            if (!p.alive) return p;
        if (particles.Count >= MaxParticles) return null;

        var go = new GameObject("p");
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        if (material != null) sr.sharedMaterial = material;
        var np = new Particle { t = go.transform, sr = sr };
        particles.Add(np);
        return np;
    }

    static void Emit(Vector2 pos, Vector2 vel, Color color, float life, float size0, float size1,
        float gravity, float drag, bool isSmoke, int order, Sprite sprite = null)
    {
        var fx = Get();
        var p = fx.Take();
        if (p == null) return;
        p.alive = true;
        p.age = 0;
        p.life = Mathf.Max(0.05f, life);
        p.v = vel;
        p.color = color;
        p.size0 = size0;
        p.size1 = size1;
        p.gravity = gravity;
        p.drag = drag;
        p.spin = Random.Range(-160f, 160f);
        p.sr.sprite = sprite != null ? sprite : isSmoke ? fx.smoke : fx.spark;
        p.sr.sortingOrder = order;
        p.sr.color = color;
        p.sr.enabled = true;
        p.t.SetPositionAndRotation(new Vector3(pos.x, pos.y, 0), Quaternion.Euler(0, 0, Random.Range(0f, 360f)));
        p.t.localScale = Vector3.one * size0;
    }

    // Разлёт искр во все стороны.
    public static void Burst(Vector2 pos, Color color, int count, float speed = 5f, float size = 0.6f,
        float life = 0.7f, float gravity = -7f)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 v = Random.insideUnitCircle.normalized * speed * Random.Range(0.3f, 1f);
            Emit(pos, v, Color.Lerp(color, Color.white, Random.Range(0f, 0.45f)), life * Random.Range(0.6f, 1.2f),
                size * Random.Range(0.6f, 1.2f), 0f, gravity, 1.5f, false, SparkOrder);
        }
    }

    // Разноцветные конфетти: вылетают вверх веером и падают, кувыркаясь.
    public static void Confetti(Vector2 pos, int count, float speed = 9f)
    {
        var fx = Get();
        for (int i = 0; i < count; i++)
        {
            float a = Random.Range(25f, 155f) * Mathf.Deg2Rad;
            Vector2 v = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * speed * Random.Range(0.45f, 1f);
            var c = Palette.Confetti[Random.Range(0, Palette.Confetti.Length)];
            float s = Random.Range(1.0f, 1.5f);   // картинка 32 px = 0.32 ед.
            Emit(pos, v, c, Random.Range(1.2f, 1.9f), s, s * 0.7f, -9f, 1.6f, false, SparkOrder, fx.confetti);
        }
    }

    // Мягкое облачко (или дымка, если передать тёмный цвет): поднимается и расплывается.
    public static void Puff(Vector2 pos, int count, Color? color = null, float size = 0.55f)
    {
        Color c = color ?? new Color(1f, 1f, 1f, 0.6f);
        for (int i = 0; i < count; i++)
        {
            Vector2 v = new Vector2(Random.Range(-1.3f, 1.3f), Random.Range(0.3f, 1.6f));
            Emit(pos + Random.insideUnitCircle * 0.25f, v, c, Random.Range(0.8f, 1.4f),
                size * Random.Range(0.6f, 1f), size * Random.Range(1.7f, 2.5f), 0.8f, 1.2f, true, SmokeOrder);
        }
    }

    // Неподвижная гаснущая точка — из таких складывается след за шаром.
    public static void Ghost(Vector2 pos, Color color, float size)
        => Emit(pos, Vector2.zero, color, 0.35f, size, size * 0.3f, 0f, 0f, false, TrailOrder);

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0) return;
        foreach (var p in particles)
        {
            if (!p.alive) continue;
            p.age += dt;
            float k = p.age / p.life;
            if (k >= 1f)
            {
                p.alive = false;
                p.sr.enabled = false;
                continue;
            }
            p.v += Vector2.up * (p.gravity * dt);
            p.v *= Mathf.Max(0f, 1f - p.drag * dt);
            p.t.position += (Vector3)(p.v * dt);
            p.t.Rotate(0, 0, p.spin * dt);
            p.t.localScale = Vector3.one * Mathf.Lerp(p.size0, p.size1, k);
            var c = p.color;
            c.a = p.color.a * (1f - k * k);
            p.sr.color = c;
        }
    }
}
