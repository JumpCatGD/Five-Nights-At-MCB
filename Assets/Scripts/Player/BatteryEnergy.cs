using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(UnityEngine.UI.Image))]
public class BatteryEnergy : MonoBehaviour
{
    public static BatteryEnergy Instance { get; private set; }

    [SerializeField, Min(0f)] private float cameraDrainPerSecond = 0.10f;
    [SerializeField, Min(0f)] private float flashlightDrainPerSecond = 0.40f;
    [SerializeField] private GameObject cameraView;
    [SerializeField] private CameraFlashlightHold cameraFlashlight;
    [SerializeField] private EdgeCameraPan officePan;
    [SerializeField] private ToggleCams cameraToggle;
    [SerializeField] private Image[] segments = new Image[4];

    private float charge = 100f;
    private TextMeshProUGUI chargeLabel;
    private GameManager subscribedManager;

    public float Charge => charge;
    public bool HasPower => charge > 0f;

    private void Awake()
    {
        Instance = this;
        CreateLabel();
        UpdateLabel();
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
        UpdateLabel();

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
            subscribedManager.NightStarted += ResetCharge;
    }

    private void ResetCharge(int night)
    {
        charge = 100f;
        UpdateLabel();
    }

    private void CreateLabel()
    {
        var labelObject = new GameObject("ChargePercent", typeof(RectTransform));
        labelObject.transform.SetParent(transform, false);
        chargeLabel = labelObject.AddComponent<TextMeshProUGUI>();
        chargeLabel.alignment = TextAlignmentOptions.Center;
        chargeLabel.color = Color.white;
        chargeLabel.fontSize = 30f;
        chargeLabel.raycastTarget = false;

        Canvas canvas = GetComponentInParent<Canvas>();
        TMP_Text existingText = canvas != null ? canvas.GetComponentInChildren<TMP_Text>() : null;
        if (existingText != null)
            chargeLabel.font = existingText.font;

        RectTransform rect = chargeLabel.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(1f, 0.5f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.sizeDelta = new Vector2(120f, 50f);
        rect.anchoredPosition = new Vector2(12f, 0f);
    }

    private void UpdateLabel()
    {
        if (chargeLabel != null)
            chargeLabel.text = $"{charge:0.0}%";

        int litCells = Mathf.CeilToInt(charge / 25f);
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
