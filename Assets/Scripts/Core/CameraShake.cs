using UnityEngine;

// Тряска камеры: CameraShake.Add(0.3f). Сила копится и быстро затухает.
public class CameraShake : MonoBehaviour
{
    public float maxOffset = 0.35f;  // наибольший сдвиг, единиц мира
    public float decay = 1.8f;       // насколько быстро затухает (в секунду)

    Vector3 basePos;
    float trauma;

    public static void Add(float amount)
    {
        var cam = Camera.main;
        if (cam == null) return;
        var s = cam.GetComponent<CameraShake>();
        if (s == null) s = cam.gameObject.AddComponent<CameraShake>();
        s.trauma = Mathf.Clamp01(s.trauma + amount);
    }

    void Awake() => basePos = transform.position;

    void LateUpdate()
    {
        if (trauma <= 0f)
        {
            transform.position = basePos;
            return;
        }
        trauma = Mathf.Max(0f, trauma - decay * Time.unscaledDeltaTime);
        float s = trauma * maxOffset;
        float t = Time.unscaledTime * 28f;
        transform.position = basePos + new Vector3(
            (Mathf.PerlinNoise(t, 0.3f) - 0.5f) * 2f * s,
            (Mathf.PerlinNoise(0.7f, t) - 0.5f) * 2f * s, 0f);
    }
}
