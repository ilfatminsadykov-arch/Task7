using System.Collections;
using UnityEngine;

// Пневмотруба (пневмопочта): шар, попавший в раструб-вход, исчезает и через delay секунд
// вылетает из выхода со скоростью exitVelocity. Вход — триггер-коллайдер на этом объекте.
public class PneumaticTube : MonoBehaviour, IResettable
{
    public Transform exit;
    public Vector2 exitVelocity = new Vector2(-3.5f, 0.5f);
    public float delay = 0.6f;

    bool busy;

    void OnTriggerEnter2D(Collider2D other) => TryTake(other);
    void OnTriggerStay2D(Collider2D other) => TryTake(other);

    void TryTake(Collider2D other)
    {
        var gm = GameManager.Instance;
        if (busy || exit == null || gm == null || gm.State != GameState.Running) return;
        var ball = other.GetComponent<Ball>();
        if (ball == null || ball.InTube) return;
        StartCoroutine(Transport(ball));
    }

    IEnumerator Transport(Ball ball)
    {
        busy = true;
        ball.EnterTube();
        Sfx.Play("start", 0.6f);
        Fx.Puff(transform.position, 8);
        yield return new WaitForSeconds(delay);   // на паузе время стоит
        var gm = GameManager.Instance;
        if (gm != null && gm.State == GameState.Running)
        {
            ball.ExitTube(exit.position, exitVelocity);
            Fx.Puff(exit.position, 10);
            Fx.Burst(exit.position, Palette.Lavender, 8, 3f, 0.4f, 0.4f);
            Sfx.Play("hit", 0.6f);
        }
        busy = false;
    }

    public void ResetToStart()
    {
        StopAllCoroutines();
        busy = false;
    }
}
