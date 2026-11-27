using UnityEngine;
using UnityEngine.InputSystem;

public static class FlashlightInput
{
    public static Rect CenterArea => new Rect(0.3f, 0.25f, 0.4f, 0.5f);
    public static Rect DoorArea => new Rect(0.65f, 0.2f, 0.3f, 0.6f);

    public static Rect ResolveArea(Rect screenArea, Rect fallback)
    {
        return screenArea.width > 0f && screenArea.height > 0f ? screenArea : fallback;
    }

    public static bool IsHeldIn(Rect screenArea, Rect fallback)
    {
        Mouse mouse = Mouse.current;
        if (mouse == null || !mouse.leftButton.isPressed || Screen.width <= 0 || Screen.height <= 0)
            return false;

        screenArea = ResolveArea(screenArea, fallback);
        Vector2 position = mouse.position.ReadValue();
        Vector2 normalizedPosition = new Vector2(
            position.x / Screen.width,
            position.y / Screen.height);

        return screenArea.Contains(normalizedPosition);
    }
}
