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

    public void OpenCameras()
    {
        if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing)
            return;
        if (BatteryEnergy.Instance != null && !BatteryEnergy.Instance.HasPower)
            return;

        if (cameraPlaceholder == null || mainOffice == null || laptop == null)
            return;

        SpriteRenderer officeRenderer = mainOffice.GetComponent<SpriteRenderer>();
        if (officeRenderer == null || cameraPlaceholder.activeSelf)
            return;

        NightCameraFeed.Ensure();
        cameraPlaceholder.SetActive(true);
        officeRenderer.enabled = false;
        laptop.SetActive(false);
        if (cameraPlaceholder.name == "CameraView")
            NightCameraFeed.Instance.Open();

    }

    public void CloseCameras()
    {
        if (cameraPlaceholder == null || mainOffice == null || laptop == null ||
            !cameraPlaceholder.activeSelf)
            return;

        SpriteRenderer officeRenderer = mainOffice.GetComponent<SpriteRenderer>();
        if (officeRenderer == null)
            return;

        if (cameraPlaceholder.name == "CameraView" && NightCameraFeed.Instance != null)
            NightCameraFeed.Instance.Close();


        officeRenderer.enabled = true;
        laptop.SetActive(true);
        cameraPlaceholder.SetActive(false);
    }
}
