using UnityEngine;

// Нажимная плита: если на ней лежит достаточно тяжёлый предмет, открывает ворота.
public class PressurePlate : MonoBehaviour
{
    public Gate gate;
    public Vector2 sensorSize = new Vector2(1.4f, 0.6f);
    public Vector2 sensorOffset = new Vector2(0, 0.45f);
    public float minMass = 3f;   // шар (масса 1) плиту не нажимает, груз (масса 5) нажимает
    public Color offColor = Palette.CoralLight;
    public Color onColor = Palette.Mint;

    SpriteRenderer sr;
    bool pressed;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        sr.color = offColor;
    }

    void Update()
    {
        bool now = false;
        Vector2 center = (Vector2)transform.position + sensorOffset;
        foreach (var col in Physics2D.OverlapBoxAll(center, sensorSize, 0))
        {
            var body = col.attachedRigidbody;
            if (body != null && body.bodyType == RigidbodyType2D.Dynamic && body.mass >= minMass) { now = true; break; }
        }

        if (now != pressed)
        {
            pressed = now;
            sr.color = pressed ? onColor : offColor;
            if (gate != null) gate.Open = pressed;
            Sfx.Play(pressed ? "gate_open" : "gate_close", 0.7f);
            if (pressed) Fx.Burst((Vector2)transform.position + Vector2.up * 0.1f, onColor, 10, 2.5f, 0.35f, 0.5f, -2f);
        }
    }

    void OnDrawGizmos()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube((Vector2)transform.position + sensorOffset, sensorSize);
    }
}
