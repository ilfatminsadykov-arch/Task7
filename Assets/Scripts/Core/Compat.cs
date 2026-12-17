using UnityEngine;

// Совместимость со старыми версиями Unity и с Unity 6 (velocity -> linearVelocity).
public static class Rb2DCompat
{
    public static Vector2 GetVelocity(this Rigidbody2D rb)
    {
#if UNITY_6000_0_OR_NEWER
        return rb.linearVelocity;
#else
        return rb.velocity;
#endif
    }

    public static void SetVelocity(this Rigidbody2D rb, Vector2 v)
    {
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = v;
#else
        rb.velocity = v;
#endif
    }
}

// Объекты, которые возвращаются в начальное состояние при сбросе уровня.
public interface IResettable
{
    void ResetToStart();
}

// Объекты, которые переключаются кликом мыши во время подготовки (стрелка, паровой клапан).
public interface IClickable
{
    void Click();
}
