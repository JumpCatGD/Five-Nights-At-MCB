using UnityEngine;
using UnityEngine.InputSystem;

public class CameraUiSelection : MonoBehaviour
{
    // Button rectangles in the 1920x1080 CamUI artwork, ordered Cam 1 through Cam 11.
    private static readonly Rect[] CameraButtons =
    {
        Button(1642, 648, 76, 52),
        Button(1610, 730, 76, 52),
        Button(1500, 605, 76, 52),
        Button(1750, 652, 76, 52),
        Button(1325, 650, 76, 52),
        Button(1569, 785, 76, 52),
        Button(1744, 785, 76, 52),
        Button(1391, 786, 76, 52),
        Button(1573, 962, 76, 52),
        Button(1749, 908, 76, 52),
        Button(1429, 904, 76, 52)
    };

    [SerializeField] private SpriteRenderer camUi;
    [SerializeField] private SpriteRenderer camIndicator;
    [SerializeField] private CameraViewSwitcher cameraSwitcher;

    private static Rect Button(int left, int top, int width, int height)
    {
        // The imported sprite is cropped to x=44..1868, y=36..1040 in the texture.
        return new Rect((left - 44) / 1824f, (1080 - top - height - 36) / 1004f,
            width / 1824f, height / 1004f);
    }

    private void OnEnable()
    {
        if (camIndicator != null)
            camIndicator.enabled = false;
    }

    private void OnDisable()
    {
        if (camIndicator != null)
            camIndicator.enabled = false;
    }

    private void Update()
    {
        if (camUi == null || camUi.sprite == null || camIndicator == null || camIndicator.sprite == null)
            return;

        Mouse mouse = Mouse.current;
        Camera camera = Camera.main;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame && camera != null)
        {
            Vector2 position = mouse.position.ReadValue();
            Vector3 world = camera.ScreenToWorldPoint(new Vector3(
                position.x, position.y,
                Mathf.Abs(camUi.transform.position.z - camera.transform.position.z)));
            Vector3 local = camUi.transform.InverseTransformPoint(world);
            Bounds bounds = camUi.sprite.bounds;
            Vector2 uv = new Vector2(
                Mathf.InverseLerp(bounds.min.x, bounds.max.x, local.x),
                Mathf.InverseLerp(bounds.min.y, bounds.max.y, local.y));

            for (int i = 0; i < CameraButtons.Length; i++)
            {
                if (!CameraButtons[i].Contains(uv))
                    continue;

                NightCameraFeed feed = NightCameraFeed.Instance;
                if (feed != null && feed.IsReady)
                    feed.Select(i);
                else if (cameraSwitcher != null)
                    cameraSwitcher.ShowCamera(i);
                break;
            }
        }
    }

    private void LateUpdate()
    {
        if (camUi == null || camUi.sprite == null || camIndicator == null || camIndicator.sprite == null)
            return;

        NightCameraFeed activeFeed = NightCameraFeed.Instance;
        int index = activeFeed != null && activeFeed.IsReady
            ? activeFeed.CurrentIndex
            : cameraSwitcher != null ? cameraSwitcher.CurrentIndex : -1;
        camIndicator.enabled = index >= 0 && index < CameraButtons.Length;
        if (camIndicator.enabled)
            PlaceIndicator(CameraButtons[index]);
    }

    private void PlaceIndicator(Rect buttonArea)
    {
        Bounds bounds = camUi.sprite.bounds;
        Vector3 bottomLeft = camUi.transform.TransformPoint(new Vector3(
            bounds.min.x + buttonArea.xMin * bounds.size.x,
            bounds.min.y + buttonArea.yMin * bounds.size.y, 0f));
        Vector3 topRight = camUi.transform.TransformPoint(new Vector3(
            bounds.min.x + buttonArea.xMax * bounds.size.x,
            bounds.min.y + buttonArea.yMax * bounds.size.y, 0f));
        Transform parent = camIndicator.transform.parent;
        Vector3 min = parent.InverseTransformPoint(bottomLeft);
        Vector3 max = parent.InverseTransformPoint(topRight);
        camIndicator.transform.localScale = new Vector3(
            Mathf.Abs(max.x - min.x) / camIndicator.sprite.bounds.size.x,
            Mathf.Abs(max.y - min.y) / camIndicator.sprite.bounds.size.y,
            1f);
        Vector3 position = (min + max) * 0.5f;
        position -= Vector3.Scale(camIndicator.sprite.bounds.center, camIndicator.transform.localScale);
        position.z = camIndicator.transform.localPosition.z;
        camIndicator.transform.localPosition = position;
    }
}
