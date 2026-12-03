using UnityEngine;
using UnityEngine.InputSystem;

public class EdgeCameraPan : MonoBehaviour
{
    [SerializeField, Min(0f)] private float edgeWidth = 80f;
    [SerializeField, Min(0f)] private float moveSpeed = 3f;
    [SerializeField, Min(0f)] private float maxOffset = 2f;
    [SerializeField] private GameObject cameraView;
    [SerializeField] private GameObject laptopScreen;
    [SerializeField] private Rect doorLightArea = new Rect(0.65f, 0.2f, 0.3f, 0.6f);

    private float startingX;
    private PlayerStatusStub player;
    public bool IsDoorLightOn { get; private set; }

    private void Awake()
    {
        startingX = transform.position.x;
    }

    private void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing)
        {
            ShowDoorLight(false);
            return;
        }

        bool camerasOpen = cameraView != null && cameraView.activeInHierarchy;
        bool laptopOpen = laptopScreen != null && laptopScreen.activeInHierarchy;
        bool held = !camerasOpen
            && !laptopOpen
            && FlashlightInput.IsHeldIn(doorLightArea, FlashlightInput.DoorArea);
        ShowDoorLight(held);

        if (camerasOpen || laptopOpen)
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

    private void ShowDoorLight(bool on)
    {
        GameObject officeObject = GameObject.Find("main_office");
        SpriteRenderer office = officeObject != null ? officeObject.GetComponent<SpriteRenderer>() : null;
        IsDoorLightOn = on && office != null && office.enabled
            && (BatteryEnergy.Instance == null || BatteryEnergy.Instance.HasPower);

        if (player == null)
            player = FindAnyObjectByType<PlayerStatusStub>();
        if (player != null)
            player.SetDoorLight(IsDoorLightOn);
    }

    private void OnDisable()
    {
        IsDoorLightOn = false;
        if (player != null)
            player.SetDoorLight(false);
    }
}
