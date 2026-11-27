using UnityEngine;

public class DoorCoverSprite : MonoBehaviour
{
    private SpriteRenderer spriteRenderer;
    private EdgeCameraPan cameraPan;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        cameraPan = FindAnyObjectByType<EdgeCameraPan>();
    }

    private void Update()
    {
        if (spriteRenderer == null || cameraPan == null)
            return;

      
        spriteRenderer.enabled = !cameraPan.IsDoorLightOn;
    }
}
