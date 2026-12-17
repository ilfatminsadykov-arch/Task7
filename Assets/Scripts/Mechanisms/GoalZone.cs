using UnityEngine;

// Корзина-цель: шар внутри = победа.
public class GoalZone : MonoBehaviour
{
    SpriteRenderer sr;

    void Awake() => sr = GetComponent<SpriteRenderer>();

    // Стекло корзины слегка "дышит", чтобы цель была заметна.
    void Update()
    {
        if (sr != null) sr.color = new Color(1f, 1f, 1f, 0.8f + 0.2f * Mathf.Sin(Time.time * 2.5f));
    }

    void OnTriggerEnter2D(Collider2D other) => Check(other);
    void OnTriggerStay2D(Collider2D other) => Check(other);

    void Check(Collider2D other)
    {
        var gm = GameManager.Instance;
        if (gm != null && gm.State == GameState.Running && other.GetComponent<Ball>() != null) gm.Win();
    }
}
