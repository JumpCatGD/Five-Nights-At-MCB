using UnityEngine;
using UnityEngine.InputSystem;

public class CameraFlashlightHold : MonoBehaviour
{
    [SerializeField] private SpriteRenderer flashlightOverlay;

    private PlayerStatusStub player;

    private void Awake()
    {
        if (flashlightOverlay == null)
            return;

        flashlightOverlay.sortingLayerName = "Overlay";
        flashlightOverlay.sortingOrder = 20;
    }

    private void OnEnable()
    {
        if (flashlightOverlay != null)
            flashlightOverlay.enabled = false;
    }

    private void Update()
    {
        bool on = Mouse.current != null && Mouse.current.leftButton.isPressed;
        if (flashlightOverlay != null)
            flashlightOverlay.enabled = on;

        if (player == null)
            player = FindAnyObjectByType<PlayerStatusStub>();

        if (player != null)
            player.SetFlashlight(on);
    }

    private void OnDisable()
    {
        if (flashlightOverlay != null)
            flashlightOverlay.enabled = false;

        if (player != null)
            player.SetFlashlight(false);
    }
}
