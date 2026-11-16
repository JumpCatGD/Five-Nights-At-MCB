using UnityEngine;
using UnityEngine.InputSystem;

public class EdgeCameraPan : MonoBehaviour
{
    [SerializeField, Min(0f)] private float edgeWidth = 80f;
    [SerializeField, Min(0f)] private float moveSpeed = 3f;
    [SerializeField, Min(0f)] private float maxOffset = 2f;
    [SerializeField] private GameObject cameraView;

    private float startingX;

    private void Awake()
    {
        startingX = transform.position.x;
    }

    private void Update()
    {
        if (cameraView != null && cameraView.activeInHierarchy)
            return;

        if (Mouse.current == null)
            return;

        Vector2 mousePosition = Mouse.current.position.ReadValue();
        if (mousePosition.x < 0f || mousePosition.x > Screen.width ||
            mousePosition.y < 0f || mousePosition.y > Screen.height)
            return;

        float direction = 0f;
        if (mousePosition.x <= edgeWidth)
            direction = -5f;
        else if (mousePosition.x >= Screen.width - edgeWidth)
            direction = 5f;

        Vector3 position = transform.position;
        position.x = Mathf.Clamp(
            position.x + direction * moveSpeed * Time.deltaTime,
            startingX - maxOffset,
            startingX + maxOffset);
        transform.position = position;
    }
}
