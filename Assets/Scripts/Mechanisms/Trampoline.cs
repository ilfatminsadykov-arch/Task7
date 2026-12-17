using UnityEngine;

// Батут: клик во время подготовки меняет его наклон (по кругу из списка angles).
// Шар, коснувшись батута, улетает перпендикулярно его поверхности всегда с одной и той же скоростью
// launchSpeed — поэтому полёт предсказуем и не зависит от того, как шар упал.
// Коралловая пунктирная стрелка над батутом во время подготовки показывает, куда он подбросит шар.
// Проверено в Box2D: Tools/sim_levels.py (LEVEL_TC).
public class Trampoline : MonoBehaviour, IResettable, IClickable
{
    public float[] angles = { 25f, -20f, -45f };
    public float launchSpeed = 9f;
    public float turnSpeed = 360f;          // градусов в секунду при повороте
    public Transform visual;                // картинка (сжимается при отскоке, коллайдер — нет)
    public SpriteRenderer arrow;            // подсказка направления

    int index;
    float angle, squash;

    void Awake()
    {
        index = 0;
        angle = angles.Length > 0 ? angles[0] : 0f;
        transform.rotation = Quaternion.Euler(0, 0, angle);
    }

    public void Click()
    {
        if (angles.Length == 0) return;
        index = (index + 1) % angles.Length;
        squash = 0.5f;
        Fx.Burst(transform.position, Palette.Coral, 8, 2.5f, 0.35f, 0.4f, -2f);
    }

    public void ResetToStart()
    {
        index = 0;
        angle = angles.Length > 0 ? angles[0] : 0f;
        transform.rotation = Quaternion.Euler(0, 0, angle);
        squash = 0;
    }

    void Update()
    {
        float target = angles.Length > 0 ? angles[index] : 0f;
        if (!Mathf.Approximately(angle, target))
        {
            angle = Mathf.MoveTowards(angle, target, turnSpeed * Time.deltaTime);
            transform.rotation = Quaternion.Euler(0, 0, angle);
        }

        // отскок: подушка сплющивается и пружинит обратно
        squash = Mathf.MoveTowards(squash, 0f, Time.deltaTime * 3f);
        if (visual != null)
        {
            float k = Mathf.Sin(squash * Mathf.PI * 3f) * squash;
            visual.localScale = new Vector3(1f + 0.12f * k, 1f - 0.35f * k, 1f);
        }

        if (arrow != null)
        {
            var gm = GameManager.Instance;
            bool show = gm == null || gm.State == GameState.Setup;
            var c = arrow.color;
            c.a = Mathf.MoveTowards(c.a, show ? 0.9f : 0f, Time.deltaTime * 4f);
            arrow.color = c;
        }
    }

    void OnCollisionEnter2D(Collision2D c)
    {
        var rb = c.rigidbody;
        if (rb == null || rb.bodyType != RigidbodyType2D.Dynamic || c.collider.GetComponent<Ball>() == null) return;
        rb.SetVelocity((Vector2)transform.up * launchSpeed);
        rb.angularVelocity = 0;
        squash = 1f;
        Sfx.Play("hit", 0.8f);
        Fx.Puff(c.contactCount > 0 ? c.GetContact(0).point : (Vector2)transform.position, 5);
        CameraShake.Add(0.08f);
    }

    void OnDrawGizmos()
    {
        if (angles == null) return;
        Gizmos.color = new Color(1f, 0.5f, 0.4f, 0.8f);
        foreach (float a in angles)
        {
            Vector3 dir = Quaternion.Euler(0, 0, a) * Vector3.up;
            Gizmos.DrawLine(transform.position, transform.position + dir * 1.5f);
        }
    }
}
