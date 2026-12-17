using UnityEngine;
using UnityEngine.UI;

// Ряд из трёх звёзд. Set — сразу (новые звёзды "впрыгивают"), Reveal — по одной с паузой,
// звуком и искрами (экран победы).
public class UiStars : MonoBehaviour
{
    const int N = 3;

    readonly Image[] full = new Image[N];
    readonly bool[] state = new bool[N];
    readonly float[] anim = { 1f, 1f, 1f };
    readonly float[] delay = new float[N];
    readonly bool[] fanfare = new bool[N];

    public static UiStars Create(Transform parent, float size, float gap)
    {
        var rt = UiKit.Node(parent, "Stars");
        rt.sizeDelta = new Vector2(size * N + gap * (N - 1), size);
        var s = rt.gameObject.AddComponent<UiStars>();
        for (int i = 0; i < N; i++)
        {
            var e = UiKit.Img(rt, "star_empty");
            UiKit.Place(e.rectTransform, new Vector2(0, 0.5f), new Vector2(i * (size + gap), 0), new Vector2(size, size),
                new Vector2(0, 0.5f));
            var f = UiKit.Img(e.transform, "star_full");
            UiKit.Fill(f.rectTransform);
            f.enabled = false;
            s.full[i] = f;
        }
        return s;
    }

    public void Set(bool[] earned, bool animateNew = true)
    {
        for (int i = 0; i < N; i++)
        {
            bool e = i < earned.Length && earned[i];
            if (e == state[i]) continue;
            state[i] = e;
            full[i].enabled = e;
            anim[i] = e && animateNew ? 0f : 1f;
            delay[i] = 0f;
            fanfare[i] = false;
            full[i].rectTransform.localScale = Vector3.one;
        }
    }

    public void Reveal(bool[] earned, float startDelay = 0.4f, float step = 0.38f)
    {
        int k = 0;
        for (int i = 0; i < N; i++)
        {
            state[i] = i < earned.Length && earned[i];
            full[i].enabled = false;
            anim[i] = 1f;
            if (!state[i]) continue;
            anim[i] = 0f;
            delay[i] = startDelay + step * k++;
            fanfare[i] = true;
        }
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        for (int i = 0; i < N; i++)
        {
            if (anim[i] >= 1f) continue;
            if (delay[i] > 0f)
            {
                delay[i] -= dt;
                if (delay[i] > 0f) continue;
                full[i].enabled = true;
                if (fanfare[i])
                {
                    Sfx.Play("star", 0.8f);
                    UiKit.Sparks(full[i].rectTransform, UiKit.Gold, 14);
                }
            }
            anim[i] = Mathf.Min(1f, anim[i] + dt / 0.4f);
            // звезда влетает крупной и садится на место с отскоком
            float s = Mathf.LerpUnclamped(1.9f, 1f, UiKit.BackOut(anim[i]));
            full[i].rectTransform.localScale = new Vector3(s, s, 1f);
            full[i].rectTransform.localEulerAngles = new Vector3(0, 0, (1f - anim[i]) * 40f);
        }
    }
}
