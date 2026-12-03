using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(UnityEngine.UI.Image))]
public class BatteryEnergy : MonoBehaviour
{
    public static BatteryEnergy Instance { get; private set; }

    [SerializeField, Min(0f)] private float cameraDrainPerSecond = 0.55f;
    [SerializeField, Min(0f)] private float flashlightDrainPerSecond = 1.2f;
    [SerializeField, Min(0f)] private float capacityLossPerNight = 5f;
    [SerializeField] private GameObject cameraView;
    [SerializeField] private GameObject laptopScreen;
    [SerializeField] private CameraFlashlightHold cameraFlashlight;
    [SerializeField] private EdgeCameraPan officePan;
    [SerializeField] private ToggleCams cameraToggle;
    [SerializeField] private Image[] segments = new Image[4];

    private float charge = 100f;
    private float capacity = 100f;
    private GameManager subscribedManager;
    private GameManager capacityManager;
    private int capacityNight;
    private RectTransform hudRect;
    private Vector2 officePosition;
    private Vector2 positionVelocity;

    public float Charge => charge;
    public bool HasPower => charge > 0f;

    private void Awake()
    {
        Instance = this;
        hudRect = (RectTransform)transform;
        officePosition = hudRect.anchoredPosition;
        UpdateSegments();
    }

    private void LateUpdate()
    {
        if (hudRect.parent is not RectTransform parent)
            return;

        Vector2 target = officePosition;
        if (laptopScreen != null && laptopScreen.activeInHierarchy)
            target.x = Mathf.Max(officePosition.x,
                parent.rect.width - hudRect.rect.width - 70f);

        hudRect.anchoredPosition = Vector2.SmoothDamp(
            hudRect.anchoredPosition, target, ref positionVelocity, 0.18f,
            Mathf.Infinity, Time.unscaledDeltaTime);
    }

    private void OnEnable()
    {
        SubscribeToNight();
    }

    private void Update()
    {
        SubscribeToNight();
        if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing || !HasPower)
            return;

        bool camerasOpen = cameraView != null && cameraView.activeInHierarchy;
        bool flashlightOn = camerasOpen
            ? cameraFlashlight != null && cameraFlashlight.IsIlluminating
            : officePan != null && officePan.IsDoorLightOn;
        float drain = (camerasOpen ? cameraDrainPerSecond : 0f)
            + (flashlightOn ? flashlightDrainPerSecond : 0f);
        if (drain <= 0f)
            return;

        charge = Mathf.Max(0f, charge - drain * Time.deltaTime);
        UpdateSegments();

        if (!HasPower && camerasOpen && cameraToggle != null)
            cameraToggle.CloseCameras();
    }

    private void SubscribeToNight()
    {
        GameManager manager = GameManager.Instance;
        if (manager == subscribedManager)
            return;

        if (subscribedManager != null)
            subscribedManager.NightStarted -= ResetCharge;
        subscribedManager = manager;
        if (subscribedManager != null)
        {
            subscribedManager.NightStarted += ResetCharge;
            if (subscribedManager.State == GameState.Playing && subscribedManager.NightNumber > 0
                && (capacityManager != subscribedManager || capacityNight != subscribedManager.NightNumber))
                ResetCharge(subscribedManager.NightNumber);
        }
    }

    private void ResetCharge(int night)
    {
        capacityManager = subscribedManager;
        capacityNight = night;
        capacity = Mathf.Max(25f, 100f - (night - 1) * capacityLossPerNight);
        charge = capacity;
        UpdateSegments();
    }

    private void UpdateSegments()
    {
        int litCells = Mathf.CeilToInt(charge / capacity * 4f);
        for (int i = 0; segments != null && i < segments.Length; i++)
        {
            if (segments[i] != null)
                segments[i].enabled = i < litCells;
        }
    }

    private void OnDisable()
    {
        if (subscribedManager != null)
            subscribedManager.NightStarted -= ResetCharge;
        subscribedManager = null;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
