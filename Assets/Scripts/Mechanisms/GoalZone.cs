using UnityEngine;

// Корзина-цель: шар внутри = победа.
public class GoalZone : MonoBehaviour
{
    void OnTriggerEnter2D(Collider2D other) => Check(other);
    void OnTriggerStay2D(Collider2D other) => Check(other);

    void Check(Collider2D other)
    {
        var gm = GameManager.Instance;
        if (gm != null && gm.State == GameState.Running && other.GetComponent<Ball>() != null) gm.Win();
    }
}
