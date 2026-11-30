using UnityEngine;
using UnityEngine.EventSystems;

public class TVClickTrigger : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private ToggleCams toggleCams;
    [SerializeField] private GameObject closeButton;
    [SerializeField] private GameObject laptopScreen;

    private Collider2D clickCollider;

    private void Awake()
    {
        clickCollider = GetComponent<Collider2D>();
    }

    private void Update()
    {
        if (clickCollider != null && laptopScreen != null)
            clickCollider.enabled = !laptopScreen.activeInHierarchy;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (laptopScreen != null && laptopScreen.activeInHierarchy)
            return;

        if (toggleCams != null)
        {
            toggleCams.OpenCameras();
            if (closeButton != null) closeButton.SetActive(true); 
        }
    }
}
