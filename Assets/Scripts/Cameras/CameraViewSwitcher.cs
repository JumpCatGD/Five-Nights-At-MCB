using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(SpriteRenderer))]
public class CameraViewSwitcher : MonoBehaviour
{
    [SerializeField] private Sprite[] cameraSprites;

    private SpriteRenderer spriteRenderer;
    private Camera mainCamera;
    private Vector3 officeCameraPosition;
    private float officeCameraSize;
    private bool hasOfficeCameraPosition;
    private int currentIndex;
    public int CurrentIndex => currentIndex;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void OnEnable()
    {
        mainCamera = Camera.main;
        if (mainCamera != null)
        {
            officeCameraPosition = mainCamera.transform.position;
            officeCameraSize = mainCamera.orthographicSize;
            hasOfficeCameraPosition = true;
        }

        if (NightCameraFeed.Instance != null)
        {
            spriteRenderer.enabled = false;
            return;
        }

        currentIndex = 0;
        ShowCurrentCamera();
    }

    private void OnDisable()
    {
        if (!hasOfficeCameraPosition || mainCamera == null)
            return;

        mainCamera.transform.position = officeCameraPosition;
        mainCamera.orthographicSize = officeCameraSize;
        hasOfficeCameraPosition = false;
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        if (NightCameraFeed.Instance != null && NightCameraFeed.Instance.IsReady)
        {
            if (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.aKey.wasPressedThisFrame)
                NightCameraFeed.Instance.Step(-1);
            else if (keyboard.rightArrowKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame)
                NightCameraFeed.Instance.Step(1);
            return;
        }

        if (cameraSprites == null || cameraSprites.Length == 0)
            return;

        if (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.aKey.wasPressedThisFrame)
            ShowCamera(currentIndex - 1);
        else if (keyboard.rightArrowKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame)
            ShowCamera(currentIndex + 1);
    }

    public void ShowCamera(int index)
    {
        if (cameraSprites == null || cameraSprites.Length == 0)
            return;

        currentIndex = (index % cameraSprites.Length + cameraSprites.Length) % cameraSprites.Length;
        ShowCurrentCamera();
    }

    private void ShowCurrentCamera()
    {
        if (cameraSprites == null || cameraSprites.Length == 0 || cameraSprites[currentIndex] == null)
            return;

        spriteRenderer.sprite = cameraSprites[currentIndex];
        if (mainCamera == null || !mainCamera.orthographic)
            return;

        Bounds imageBounds = spriteRenderer.bounds;
        Vector3 position = mainCamera.transform.position;
        position.x = imageBounds.center.x;
        position.y = imageBounds.center.y;
        mainCamera.transform.position = position;

        mainCamera.orthographicSize = Mathf.Min(
            imageBounds.extents.y,
            imageBounds.extents.x / mainCamera.aspect) * 0.99f;
    }
}
