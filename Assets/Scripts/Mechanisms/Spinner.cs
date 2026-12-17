using UnityEngine;

// Вращение декоративных шестерёнок на фоне. speed — градусов в секунду (минус — по часовой).
// На паузе (timeScale = 0) шестерёнки останавливаются.
public class Spinner : MonoBehaviour
{
    public float speed = 10f;

    void Update() => transform.Rotate(0, 0, speed * Time.deltaTime);
}
