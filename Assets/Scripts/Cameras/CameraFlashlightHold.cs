using UnityEngine;

public class CameraFlashlightHold : MonoBehaviour
{
    [SerializeField] private SpriteRenderer flashlightOverlay;
    [SerializeField] private Rect activationArea = new Rect(0.3f, 0.25f, 0.4f, 0.5f);
    [SerializeField] private Shader spotlightShader;
    [SerializeField, Range(0f, 1f)] private float darkness = 0.55f;
    [SerializeField, Range(0.01f, 1f)] private float beamRadius = 0.25f;
    [SerializeField, Range(0.01f, 1f)] private float beamSoftness = 0.2f;
    [SerializeField] private EdgeCameraPan officePan;
    [SerializeField] private Vector2 doorBeamSize = new Vector2(0.12f, 0.26f);

    private PlayerStatusStub player;
    private SpriteRenderer darknessRenderer;
    private Material spotlightMaterial;
    private Sprite darknessSprite;
    private Texture2D darknessTexture;
    private SpriteRenderer officeRenderer;
    public bool IsIlluminating { get; private set; }

    private void Awake()
    {
        if (flashlightOverlay != null)
            flashlightOverlay.enabled = false;
    }

    private void OnEnable()
    {
        if (flashlightOverlay != null)
            flashlightOverlay.enabled = false;

        if (darknessRenderer == null)
            CreateDarkness();
        if (darknessRenderer != null)
            darknessRenderer.gameObject.SetActive(true);
    }

    private void LateUpdate()
    {
        bool officeMode = officePan != null;
        if (officeMode && officeRenderer == null)
        {
            GameObject office = GameObject.Find("main_office");
            if (office != null)
                officeRenderer = office.GetComponent<SpriteRenderer>();
        }

        bool visible = !officeMode || (officeRenderer != null && officeRenderer.enabled
            && (GameManager.Instance == null || GameManager.Instance.State == GameState.Playing));
        bool on = visible && (officeMode
            ? officePan.IsDoorLightOn
            : (GameManager.Instance == null || GameManager.Instance.State == GameState.Playing)
                && FlashlightInput.IsHeldIn(activationArea, FlashlightInput.CenterArea));
        on = on && (BatteryEnergy.Instance == null || BatteryEnergy.Instance.HasPower);
        IsIlluminating = on;

        if (darknessRenderer != null)
        {
            darknessRenderer.enabled = visible;
            Camera camera = Camera.main;
            if (camera != null && camera.orthographic)
            {
                FitToCamera(camera);
                if (officeMode && officeRenderer != null)
                {
                    // DoorX/DoorY match the teacher's position in the office sprite.
                    Vector3 door = officeRenderer.transform.TransformPoint(new Vector3(5.1f, -0.55f, 0f));
                    Vector3 local = darknessRenderer.transform.InverseTransformPoint(door);
                    Vector2 spriteSize = darknessSprite.bounds.size;
                    spotlightMaterial.SetVector("_BeamCenter", new Vector4(
                        local.x / spriteSize.x + 0.5f,
                        local.y / spriteSize.y + 0.5f, 0f, 0f));
                }
            }

            spotlightMaterial.SetFloat("_BeamOn", on ? 1f : 0f);
            spotlightMaterial.SetFloat("_OfficeBeam", officeMode ? 1f : 0f);
            if (officeMode)
                spotlightMaterial.SetVector("_OfficeBeamSize", new Vector4(
                    Mathf.Max(doorBeamSize.x, 0.001f), Mathf.Max(doorBeamSize.y, 0.001f), 0f, 0f));
            spotlightMaterial.SetFloat("_Darkness", darkness);
            spotlightMaterial.SetFloat("_BeamRadius", beamRadius);
            spotlightMaterial.SetFloat("_BeamSoftness", beamSoftness);
        }
        else if (!officeMode && flashlightOverlay != null)
        {
            flashlightOverlay.enabled = on;
        }

        if (!officeMode)
        {
            if (player == null)
                player = FindAnyObjectByType<PlayerStatusStub>();
            if (player != null)
                player.SetFlashlight(on);
        }
    }

    private void OnDisable()
    {
        IsIlluminating = false;
        if (darknessRenderer != null)
            darknessRenderer.gameObject.SetActive(false);
        if (flashlightOverlay != null)
            flashlightOverlay.enabled = false;

        if (player != null)
            player.SetFlashlight(false);
    }

    private void OnDestroy()
    {
        if (spotlightMaterial != null)
            Destroy(spotlightMaterial);
        if (darknessSprite != null)
            Destroy(darknessSprite);
        if (darknessTexture != null)
            Destroy(darknessTexture);
    }

    private void CreateDarkness()
    {
        Shader shader = spotlightShader != null
            ? spotlightShader
            : Shader.Find("Hidden/FNAM/CameraSpotlight");
        if (shader == null || !shader.isSupported)
        {
            Debug.LogWarning("Camera spotlight shader is unavailable; using the original overlay.", this);
            return;
        }

        darknessTexture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        darknessTexture.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
        darknessTexture.Apply();
        darknessSprite = Sprite.Create(darknessTexture, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 1f);
        spotlightMaterial = new Material(shader);

        var overlay = new GameObject(officePan != null ? "OfficeDarkness" : "CameraDarkness");
        overlay.transform.SetParent(transform, false);
        darknessRenderer = overlay.AddComponent<SpriteRenderer>();
        darknessRenderer.sprite = darknessSprite;
        darknessRenderer.sharedMaterial = spotlightMaterial;
        darknessRenderer.sortingLayerName = "Overlay";
        darknessRenderer.sortingOrder = 19;
    }

    private void FitToCamera(Camera camera)
    {
        Transform overlay = darknessRenderer.transform;
        Vector3 cameraPosition = camera.transform.position;
        overlay.position = new Vector3(cameraPosition.x, cameraPosition.y, 0f);

        Vector3 parentScale = transform.lossyScale;
        float width = camera.orthographicSize * camera.aspect * 2.1f;
        float height = camera.orthographicSize * 2.1f;
        overlay.localScale = new Vector3(
            width / (darknessSprite.bounds.size.x * Mathf.Max(Mathf.Abs(parentScale.x), 0.001f)),
            height / (darknessSprite.bounds.size.y * Mathf.Max(Mathf.Abs(parentScale.y), 0.001f)),
            1f);
    }
}
