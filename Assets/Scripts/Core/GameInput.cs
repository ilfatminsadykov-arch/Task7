using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

// Ввод работает и со старым Input Manager, и с новым Input System (Unity 6 по умолчанию).
public static class GameInput
{
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
    static Keyboard K => Keyboard.current;
    static Mouse M => Mouse.current;
    public static bool StartPressed => K != null && K.spaceKey.wasPressedThisFrame;
    public static bool RetryPressed => K != null && K.rKey.wasPressedThisFrame;
    public static bool PausePressed => K != null && (K.escapeKey.wasPressedThisFrame || K.pKey.wasPressedThisFrame);
    public static bool RotateLeftHeld => K != null && K.qKey.isPressed;
    public static bool RotateRightHeld => K != null && K.eKey.isPressed;
    public static float ScrollSign => M != null ? Mathf.Sign(M.scroll.ReadValue().y) * (Mathf.Abs(M.scroll.ReadValue().y) > 0.01f ? 1f : 0f) : 0f;
    public static bool MouseDown => M != null && M.leftButton.wasPressedThisFrame;
    public static bool MouseHeld => M != null && M.leftButton.isPressed;
    public static Vector2 MouseScreen => M != null ? M.position.ReadValue() : Vector2.zero;
#else
    public static bool StartPressed => Input.GetKeyDown(KeyCode.Space);
    public static bool RetryPressed => Input.GetKeyDown(KeyCode.R);
    public static bool PausePressed => Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P);
    public static bool RotateLeftHeld => Input.GetKey(KeyCode.Q);
    public static bool RotateRightHeld => Input.GetKey(KeyCode.E);
    public static float ScrollSign => Mathf.Abs(Input.mouseScrollDelta.y) > 0.01f ? Mathf.Sign(Input.mouseScrollDelta.y) : 0f;
    public static bool MouseDown => Input.GetMouseButtonDown(0);
    public static bool MouseHeld => Input.GetMouseButton(0);
    public static Vector2 MouseScreen => Input.mousePosition;
#endif
}
