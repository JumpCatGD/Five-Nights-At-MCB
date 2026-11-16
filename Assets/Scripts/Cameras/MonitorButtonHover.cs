using UnityEngine;
using UnityEngine.EventSystems;

public class MonitorButtonHover : MonoBehaviour, IPointerEnterHandler
{
    [SerializeField] private ToggleCams toggleCams;

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (toggleCams != null)
            toggleCams.CloseCameras();
    }
}
