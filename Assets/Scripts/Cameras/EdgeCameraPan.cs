using UnityEngine;
using UnityEngine.InputSystem;

public class EdgeCameraPan : MonoBehaviour
{
    [SerializeField, Min(0f)] private float edgeWidth = 80f;
    [SerializeField, Min(0f)] private float moveSpeed = 3f;
    [SerializeField, Min(0f)] private float maxOffset = 2f;
    [SerializeField] private GameObject cameraView;

    private float startingX;
    private SpriteRenderer doorLight;
    private PlayerStatusStub player;

    private void Awake()
    {
        startingX = transform.position.x;
    }

    private void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing)
        {
            if (doorLight != null)
                doorLight.enabled = false;
            return;
        }

        bool camerasOpen = cameraView != null && cameraView.activeInHierarchy;
        bool lookingAtDoor = transform.position.x >= startingX + maxOffset * 0.6f;
        bool held = !camerasOpen
            && lookingAtDoor
            && Mouse.current != null
            && Mouse.current.leftButton.isPressed;
        ShowDoorLight(held);

        if (camerasOpen)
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

    // Лица в двери выставляются в LateUpdate. Свет поднимается после них.
    private void LateUpdate()
    {
        if (doorLight == null || !doorLight.enabled)
            return;

        doorLight.sortingLayerName = "Overlay";
        doorLight.sortingOrder = 30;
        doorLight.transform.SetAsLastSibling();
    }

    // Фонарик офиса — дочерний спрайт кабинета. Круг на камерах в этот момент выключен вместе с ними.
    private void ShowDoorLight(bool on)
    {
        if (player == null)
            player = FindAnyObjectByType<PlayerStatusStub>();
        if (player != null)
            player.SetDoorLight(on);

        GameObject officeObject = GameObject.Find("main_office");
        SpriteRenderer office = officeObject != null ? officeObject.GetComponent<SpriteRenderer>() : null;
        if (office == null || !office.enabled)
        {
            if (doorLight != null)
                doorLight.enabled = false;
            return;
        }

        if (doorLight == null)
            doorLight = CreateDoorLight(office);

        // Лица в двери стоят на слое кабинета. Свет всегда выше них.
        doorLight.sortingLayerName = "Overlay";
        doorLight.sortingOrder = 30;
        doorLight.enabled = on;
    }

    private static SpriteRenderer CreateDoorLight(SpriteRenderer office)
    {
        var view = new GameObject("OfficeDoorLight");
        view.transform.SetParent(office.transform, false);

        SpriteRenderer light = view.AddComponent<SpriteRenderer>();
        light.sprite = FlashlightSprite() ?? WhiteCircle();
        light.sharedMaterial = office.sharedMaterial;
        light.sortingLayerName = "Overlay";
        light.sortingOrder = 30;
        light.color = new Color(1f, 1f, 1f, 0.75f);
        light.maskInteraction = SpriteMaskInteraction.None;

        float scale = 4.2f / Mathf.Max(light.sprite.bounds.size.y, 0.01f);
        view.transform.localScale = new Vector3(scale, scale, 1f);
        Vector3 center = light.sprite.bounds.center * scale;
        view.transform.localPosition = new Vector3(5.1f, -0.2f, -0.1f) - center;
        light.enabled = false;
        return light;
    }

    private static Sprite FlashlightSprite()
    {
        foreach (SpriteRenderer renderer in FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (renderer != null && renderer.gameObject.name == "FlashlightOverlay" && renderer.sprite != null)
                return renderer.sprite;
        }

        return null;
    }

    private static Sprite WhiteCircle()
    {
        const int size = 64;
        var tex = new Texture2D(size, size);
        var pixels = new Color[size * size];
        var middle = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
        float radius = size * 0.48f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), middle);
                pixels[y * size + x] = dist <= radius ? Color.white : new Color(1f, 1f, 1f, 0f);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }
}
