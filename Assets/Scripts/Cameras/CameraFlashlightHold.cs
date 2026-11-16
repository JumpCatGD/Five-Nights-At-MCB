using UnityEngine;
using UnityEngine.InputSystem;

public class CameraFlashlightHold : MonoBehaviour
{
    [SerializeField] private SpriteRenderer flashlightOverlay;

    private void OnEnable()
    {
        if (flashlightOverlay != null)
            flashlightOverlay.enabled = false;
    }

    private void Update()
    {
        if (flashlightOverlay != null)
            flashlightOverlay.enabled = Mouse.current != null && Mouse.current.leftButton.isPressed;
    }

    private void OnDisable()
    {
        if (flashlightOverlay != null)
            flashlightOverlay.enabled = false;
    }
}
