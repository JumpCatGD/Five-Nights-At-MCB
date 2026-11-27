using UnityEngine;
using UnityEngine.EventSystems;

public class MonitorButtonHover : MonoBehaviour, IPointerEnterHandler
{
    [SerializeField] private ToggleCams toggleCams;

    // Одна и та же точка экрана на каждой камере. Цикловая сдвинута вниз,
    // поэтому позиция в мире ставила кнопку на ней выше, чем в других комнатах.
    [SerializeField] private Vector2 screenPoint = new Vector2(0.26f, 0.055f);

    private void Awake()
    {
        if (toggleCams == null)
            toggleCams = FindFirstObjectByType<ToggleCams>();

        SpriteRenderer button = GetComponent<SpriteRenderer>();
        if (button == null)
            return;

        button.sortingLayerName = "UI";
        button.sortingOrder = 10;
    }

    private void LateUpdate()
    {
        Camera camera = Camera.main;
        if (camera == null)
            return;

        float distance = Mathf.Abs(camera.transform.position.z - transform.position.z);
        Vector3 world = camera.ViewportToWorldPoint(new Vector3(screenPoint.x, screenPoint.y, distance));
        world.z = transform.position.z;
        transform.position = world;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (toggleCams != null)
            toggleCams.CloseCameras();
    }
}
