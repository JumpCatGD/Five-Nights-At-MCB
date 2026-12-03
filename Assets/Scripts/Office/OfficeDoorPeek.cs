using UnityEngine;
using UnityEngine.SceneManagement;

// Преподаватель в проёме кабинета рисуется в правой двери офиса.
// Левая кнопка мыши, пока виден офис, светит в эту дверь.
public class OfficeDoorPeek : MonoBehaviour
{
    const float PersonScale = 1.05f;
    const float DoorX = 5.1f;
    const float DoorY = -0.55f;

    SpriteRenderer[] slots;
    SpriteRenderer beam;
    SpriteRenderer screamer;
    SpriteRenderer officeFlash;
    Transform flashlightHome;
    Vector3 flashlightHomeScale;
    Color flashlightColor;
    bool flashlightPoseSaved;
    PlayerStatusStub player;
    EdgeCameraPan officePan;

    private SpriteRenderer doorDarknessOverlay;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartInOffice()
    {
        if (SceneManager.GetActiveScene().name != "MainGame")
            return;

        var host = new GameObject("OfficeDoorPeek");
        host.AddComponent<OfficeDoorPeek>();
    }

    void Awake()
    {
        slots = new SpriteRenderer[2];
        for (int i = 0; i < slots.Length; i++)
        {
            var view = new GameObject("DoorPeek" + i);
            view.transform.SetParent(transform, false);
            SpriteRenderer renderer = view.AddComponent<SpriteRenderer>();
            renderer.enabled = false;
            slots[i] = renderer;
        }

        var light = new GameObject("DoorLight");
        light.transform.SetParent(transform, false);
        beam = light.AddComponent<SpriteRenderer>();
        beam.sprite = OfficeFlashlightSprite();
        beam.color = new Color(1f, 1f, 1f, 0.55f);
        beam.sortingLayerName = "Overlay";
        beam.sortingOrder = 20;
        beam.enabled = false;

        var face = new GameObject("Screamer");
        face.transform.SetParent(transform, false);
        screamer = face.AddComponent<SpriteRenderer>();
        screamer.enabled = false;

        GameObject overlayObj = GameObject.Find("12"); 
        if (overlayObj != null)
            doorDarknessOverlay = overlayObj.GetComponent<SpriteRenderer>();
    }

    void LateUpdate()
    {

      
        if (player == null)
            player = FindAnyObjectByType<PlayerStatusStub>();

        if (GameManager.Instance != null && GameManager.Instance.State == GameState.Jumpscare)
        {
            HidePeeks();
            if (screamer != null)
                screamer.enabled = false;
            return;
        }

        if (screamer != null)
            screamer.enabled = false;

        GameObject officeObject = GameObject.Find("main_office");
        SpriteRenderer office = officeObject != null ? officeObject.GetComponent<SpriteRenderer>() : null;
        bool show = office != null && office.enabled && office.sprite != null;

        if (officePan == null)
            officePan = FindAnyObjectByType<EdgeCameraPan>();
        bool doorLight = show && officePan != null && officePan.IsDoorLightOn;
        if (player != null && !doorLight)
            player.SetDoorLight(false);

        if (slots != null)
        {
            foreach (SpriteRenderer slot in slots)
            {
                if (slot != null)
                    slot.enabled = false;
            }
        }

        if (beam != null)
            beam.enabled = false;

        if (doorDarknessOverlay != null)
        {
            // Спрайт висит, пока виден офис (show) И кнопка мыши на двери НЕ зажата (!doorLight)
            doorDarknessOverlay.enabled = show && !doorLight;
        }
    }

    // На камерах фонарик — это FlashlightOverlay. В офисе свет рисует EdgeCameraPan.
    void ShowOfficeFlashlight(bool on, SpriteRenderer office)
    {
        if (officeFlash == null)
            officeFlash = FindOverlay();

        GameObject cams = GameObject.Find("CameraView");
        bool camerasOpen = cams != null && cams.activeInHierarchy;

        if (officeFlash != null && !flashlightPoseSaved)
        {
            flashlightHome = officeFlash.transform.parent;
            flashlightHomeScale = officeFlash.transform.localScale;
            flashlightColor = officeFlash.color;
            flashlightPoseSaved = true;
        }

        if (camerasOpen)
        {
            if (officeFlash != null && flashlightHome != null && officeFlash.transform.parent != flashlightHome)
            {
                officeFlash.transform.SetParent(flashlightHome, false);
                officeFlash.transform.localPosition = Vector3.zero;
                officeFlash.transform.localRotation = Quaternion.identity;
                officeFlash.transform.localScale = flashlightHomeScale;
                officeFlash.color = flashlightColor;
            }

            if (beam != null)
                beam.enabled = false;
            return;
        }

        if (officeFlash != null)
        {
            if (!on || office == null)
            {
                officeFlash.enabled = false;
                return;
            }

            officeFlash.gameObject.SetActive(true);
            officeFlash.transform.SetParent(null, false);
            officeFlash.enabled = true;
            officeFlash.color = new Color(flashlightColor.r, flashlightColor.g, flashlightColor.b, 0.55f);
            officeFlash.sortingLayerName = "Overlay";
            officeFlash.sortingOrder = 20;
            PlaceCircleOnDoor(officeFlash, office);
            if (beam != null)
                beam.enabled = false;
            return;
        }

        if (beam == null)
            return;

        beam.enabled = on && office != null;
        if (!beam.enabled)
            return;

        if (beam.sprite == null)
            beam.sprite = FallbackCircle();
        beam.sharedMaterial = office.sharedMaterial;
        beam.color = new Color(1f, 1f, 1f, 0.55f);
        beam.sortingLayerName = "Overlay";
        beam.sortingOrder = 20;
        PlaceCircleOnDoor(beam, office);
    }

    static void PlaceCircleOnDoor(SpriteRenderer light, SpriteRenderer office)
    {
        Camera cam = Camera.main;
        float targetHeight = cam != null ? cam.orthographicSize * 2.05f : office.bounds.size.y;
        float scale = targetHeight / Mathf.Max(light.sprite.bounds.size.y, 0.01f);
        light.transform.localScale = new Vector3(scale, scale, 1f);

        float doorX = office.bounds.min.x + office.bounds.size.x * 0.8f;
        float camX = cam != null ? cam.transform.position.x : office.bounds.center.x;
        Vector3 point = new Vector3(Mathf.Lerp(camX, doorX, 0.75f), office.bounds.center.y, 0f);
        light.transform.position = point;

        Vector3 center = light.transform.TransformPoint(light.sprite.bounds.center);
        center.z = 0f;
        light.transform.position += point - center;
    }

    static SpriteRenderer FindOverlay()
    {
        foreach (SpriteRenderer renderer in FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (renderer != null && renderer.gameObject.name == "FlashlightOverlay")
                return renderer;
        }

        return null;
    }


    void HidePeeks()
    {
        if (player != null)
            player.SetDoorLight(false);
        if (beam != null)
            beam.enabled = false;
        if (slots == null)
            return;
        foreach (SpriteRenderer slot in slots)
        {
            if (slot != null)
                slot.enabled = false;
        }
    }

    static void FitDoorFrame(Transform peek, SpriteRenderer office)
    {
        peek.SetParent(office.transform, false);
        peek.localRotation = Quaternion.identity;
        peek.localPosition = Vector3.zero;

        Sprite sprite = peek.GetComponent<SpriteRenderer>().sprite;
        Vector2 officeSize = office.sprite.bounds.size;
        Vector2 own = sprite.bounds.size;
        peek.localScale = new Vector3(
            officeSize.x / Mathf.Max(own.x, 0.0001f),
            officeSize.y / Mathf.Max(own.y, 0.0001f),
            1f);
    }

    static void PlaceInDoor(Transform peek, SpriteRenderer office, Teacher teacher, int index)
    {
        peek.SetParent(office.transform, false);
        peek.localRotation = Quaternion.identity;
        peek.localScale = new Vector3(PersonScale, PersonScale, 1f);

        Vector2 size = peek.GetComponent<SpriteRenderer>().sprite.bounds.size;
        Vector2 anchor = teacher.DoorAnchor;
        float side = index == 0 ? 0f : -0.55f;
        peek.localPosition = new Vector3(
            DoorX + side - anchor.x * size.x * PersonScale,
            DoorY - anchor.y * size.y * PersonScale,
            0f);
    }

    static void PlaceBeamOnDoor(SpriteRenderer beam, SpriteRenderer office)
    {
        if (beam.sprite == null)
            CopyFlashlightLook(beam);
        if (beam.sprite == null)
            beam.sprite = FallbackCircle();

        beam.color = new Color(1f, 1f, 1f, 0.62f);
        beam.sortingLayerName = "Overlay";
        beam.sortingOrder = 30;
        beam.transform.SetParent(null, false);

        Bounds room = office.bounds;
        Vector3 door = room.center;
        door.x = room.min.x + room.size.x * 0.84f;
        door.y = room.center.y - room.size.y * 0.02f;
        door.z = 0f;

        float height = room.size.y * 0.62f;
        float scale = height / Mathf.Max(beam.sprite.bounds.size.y, 0.01f);
        beam.transform.localScale = new Vector3(scale, scale, 1f);
        beam.transform.position = door;

        Vector3 center = beam.transform.TransformPoint(beam.sprite.bounds.center);
        center.z = door.z;
        beam.transform.position += door - center;
    }

    static void CopyFlashlightLook(SpriteRenderer beam)
    {
        foreach (SpriteRenderer renderer in FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (renderer == null || renderer.gameObject.name != "FlashlightOverlay" || renderer.sprite == null)
                continue;

            beam.sprite = renderer.sprite;
            beam.sharedMaterial = renderer.sharedMaterial;
            return;
        }
    }

    static Sprite OfficeFlashlightSprite()
    {
        foreach (SpriteRenderer renderer in FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (renderer != null && renderer.gameObject.name == "FlashlightOverlay" && renderer.sprite != null)
                return renderer.sprite;
        }

        return FallbackCircle();
    }

    static Sprite FallbackCircle()
    {
        const int size = 64;
        var tex = new Texture2D(size, size);
        var pixels = new Color[size * size];
        float radius = size * 0.48f;
        var middle = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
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
