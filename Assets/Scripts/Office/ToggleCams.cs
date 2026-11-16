using UnityEngine;
using UnityEngine.EventSystems;

public class ToggleCams : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private GameObject cameraPlaceholder;
    [SerializeField] private GameObject mainOffice;
    [SerializeField] private GameObject laptop;

    public void OnPointerClick(PointerEventData eventData)
    {
        OpenCameras();
    }

    private void OpenCameras()
    {
        if (cameraPlaceholder == null || mainOffice == null || laptop == null)
            return;

        SpriteRenderer officeRenderer = mainOffice.GetComponent<SpriteRenderer>();
        if (officeRenderer == null || cameraPlaceholder.activeSelf)
            return;

        cameraPlaceholder.SetActive(true);
        officeRenderer.enabled = false;
        laptop.SetActive(false);
    }

    public void CloseCameras()
    {
        if (cameraPlaceholder == null || mainOffice == null || laptop == null ||
            !cameraPlaceholder.activeSelf)
            return;

        SpriteRenderer officeRenderer = mainOffice.GetComponent<SpriteRenderer>();
        if (officeRenderer == null)
            return;

        officeRenderer.enabled = true;
        laptop.SetActive(true);
        cameraPlaceholder.SetActive(false);
    }
}
