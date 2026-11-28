using System.Collections;
using UnityEngine;

public class ToggleCams : MonoBehaviour
{
    [SerializeField] private GameObject cameraPlaceholder;
    [SerializeField] private GameObject mainOffice;
    [SerializeField] private GameObject laptop;
    private Coroutine pendingOpen;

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

        NightCameraFeed feed = NightCameraFeed.Ensure();
        if (cameraPlaceholder.name == "CameraView" && !feed.IsReady)
        {
            if (pendingOpen == null)
                pendingOpen = StartCoroutine(OpenWhenReady(feed));
            return;
        }

        cameraPlaceholder.SetActive(true);
        officeRenderer.enabled = false;
        laptop.SetActive(false);
        if (cameraPlaceholder.name == "CameraView")
            feed.Open();

    }

    private IEnumerator OpenWhenReady(NightCameraFeed feed)
    {
        while (feed != null && !feed.IsReady)
            yield return null;
        pendingOpen = null;
        if (feed != null)
            OpenCameras();
    }

    private void OnDisable()
    {
        if (pendingOpen != null)
            StopCoroutine(pendingOpen);
        pendingOpen = null;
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
