using UnityEngine;
using UnityEngine.EventSystems;

public class TVClickTrigger : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private ToggleCams toggleCams;
    [SerializeField] private GameObject closeButton;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (toggleCams != null)
        {
            toggleCams.OpenCameras();
            if (closeButton != null) closeButton.SetActive(true); 
        }
    }
}
