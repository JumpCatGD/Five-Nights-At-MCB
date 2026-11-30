using UnityEngine;
using UnityEngine.InputSystem;

public class DoorCoverSprite : MonoBehaviour
{
    private SpriteRenderer spriteRenderer;
    private SpriteRenderer officeRenderer;
    private Collider2D doorCollider;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        doorCollider = GetComponent<Collider2D>();

        GameObject office = GameObject.Find("main_office");
        if (office != null)
            officeRenderer = office.GetComponent<SpriteRenderer>();
    }

    private void LateUpdate()
    {
        bool isOfficeVisible = officeRenderer != null && officeRenderer.enabled;
        bool isMouseHeldOnDoor = false;

        if (isOfficeVisible && Mouse.current != null && Mouse.current.leftButton.isPressed && doorCollider != null && Camera.main != null)
        {
            Vector2 screenPos = Mouse.current.position.ReadValue();
            Vector2 mouseWorldPos = Camera.main.ScreenToWorldPoint(screenPos);
            if (doorCollider.OverlapPoint(mouseWorldPos))
            {
                isMouseHeldOnDoor = true;
            }
        }

        if (spriteRenderer != null)
        {
            spriteRenderer.enabled = isOfficeVisible && !isMouseHeldOnDoor;
        }
    }
}