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
    [SerializeField, Range(0f, 1f)] private float emptyBatteryOpacity = 0.15f;

    private float charge = 100f;
    private TextMeshProUGUI chargeLabel;
    private GameManager subscribedManager;
    private Image batteryImage;
    private RectTransform segmentRoot;
    private readonly Image[] segments = new Image[4];
    private readonly RectTransform[] segmentMasks = new RectTransform[4];
    private readonly RectTransform[] segmentArt = new RectTransform[4];

    // Horizontal positions of the four cells in the original BatteryHud.png.
    private static readonly float[] CellLeft = { 24f, 236f, 446f, 654f };
    private static readonly float[] CellRight = { 228f, 437f, 647f, 863f };

    public float Charge => charge;
    public bool HasPower => charge > 0f;

    private void Awake()
    {
        Instance = this;
        CreateSegments();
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

    private void CreateSegments()
    {
        batteryImage = GetComponent<Image>();
        if (batteryImage.sprite == null)
            return;

        var root = new GameObject("BatterySegments", typeof(RectTransform));
        root.transform.SetParent(transform, false);
        segmentRoot = (RectTransform)root.transform;
        segmentRoot.anchorMin = segmentRoot.anchorMax = new Vector2(0.5f, 0.5f);

        for (int i = 0; i < segments.Length; i++)
        {
            var maskObject = new GameObject($"CellMask{i + 1}", typeof(RectTransform), typeof(RectMask2D));
            maskObject.transform.SetParent(segmentRoot, false);
            segmentMasks[i] = (RectTransform)maskObject.transform;

            var art = new GameObject("BatteryArt", typeof(RectTransform));
            art.transform.SetParent(maskObject.transform, false);
            segmentArt[i] = (RectTransform)art.transform;
            Image image = art.AddComponent<Image>();
            image.sprite = batteryImage.sprite;
            image.preserveAspect = false;
            image.raycastTarget = false;
            segments[i] = image;
        }

        Color color = batteryImage.color;
        color.a *= emptyBatteryOpacity;
        batteryImage.color = color;
        FitSegments();
    }

    private void OnRectTransformDimensionsChange()
    {
        if (segmentRoot != null && segmentMasks[segments.Length - 1] != null)
            FitSegments();
    }

    private void FitSegments()
    {
        Sprite sprite = batteryImage.sprite;
        RectTransform batteryRect = (RectTransform)transform;
        Rect rect = batteryRect.rect;
        float scale = Mathf.Min(rect.width / sprite.rect.width, rect.height / sprite.rect.height);
        Vector2 size = sprite.rect.size * scale;
        segmentRoot.sizeDelta = size;
        segmentRoot.anchoredPosition = Vector2.zero;

        for (int i = 0; i < segments.Length; i++)
        {
            float left = (CellLeft[i] - sprite.rect.xMin) / sprite.rect.width;
            float right = (CellRight[i] - sprite.rect.xMin) / sprite.rect.width;
            RectTransform mask = segmentMasks[i];
            mask.anchorMin = new Vector2(left, 0f);
            mask.anchorMax = new Vector2(right, 1f);
            mask.offsetMin = mask.offsetMax = Vector2.zero;

            RectTransform art = segmentArt[i];
            art.anchorMin = art.anchorMax = new Vector2(0.5f, 0.5f);
            art.sizeDelta = size;
            art.anchoredPosition = new Vector2((0.5f - (left + right) * 0.5f) * size.x, 0f);
        }
    }

    private void CreateLabel()
    {
        var labelObject = new GameObject("ChargePercent", typeof(RectTransform));
        labelObject.transform.SetParent(transform, false);
        chargeLabel = labelObject.AddComponent<TextMeshProUGUI>();
        chargeLabel.alignment = TextAlignmentOptions.Center;
        chargeLabel.color = Color.black;
        chargeLabel.fontSize = 30f;
        chargeLabel.raycastTarget = false;

        Canvas canvas = GetComponentInParent<Canvas>();
        TMP_Text existingText = canvas != null ? canvas.GetComponentInChildren<TMP_Text>() : null;
        if (existingText != null)
            chargeLabel.font = existingText.font;

        RectTransform rect = chargeLabel.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private void UpdateLabel()
    {
        if (chargeLabel != null)
            chargeLabel.text = $"{charge:0.0}%";

        int litCells = Mathf.CeilToInt(charge / 25f);
        for (int i = 0; i < segments.Length; i++)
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
