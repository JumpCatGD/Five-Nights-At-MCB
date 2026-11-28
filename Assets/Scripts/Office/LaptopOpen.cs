using UnityEngine;
using UnityEngine.EventSystems;

public class LaptopOpen : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    [SerializeField] private GameObject _laptopClosed;
    [SerializeField] private GameObject _laptopOpen;
    [SerializeField] private GameObject _laptopScreen;
    [SerializeField] private GameObject _closeButton; 
    AudioSource laptopOpenSound;
    Collider2D laptopCollider;

    private void Awake()
    {
        laptopOpenSound = GetComponent<AudioSource>();
        if (laptopOpenSound != null)
            laptopOpenSound.volume *= AudioLevels.Effects;
        laptopCollider = GetComponent<Collider2D>();
        SetHovered(false);
    }
    private void OnDisable() => SetHovered(false);

    private void Update()
    {
        if (_laptopScreen == null || laptopCollider == null)
            return;

        bool screenClosed = !_laptopScreen.activeInHierarchy;
        if (laptopCollider.enabled == screenClosed)
            return;

        laptopCollider.enabled = screenClosed;
        if (!screenClosed)
            SetHovered(false);
    }

    public void OnPointerEnter(PointerEventData eventData) => SetHovered(true);
    public void OnPointerExit(PointerEventData eventData) => SetHovered(false);

    public void OnPointerClick(PointerEventData eventData)
    {
        if (_laptopScreen != null && _laptopScreen.activeInHierarchy)
            return;

        if (_laptopScreen != null)
            _laptopScreen.SetActive(true);

        GameObject exit = _closeButton;
        if (exit == null && _laptopScreen != null && _laptopScreen.transform.childCount > 0)
            exit = _laptopScreen.transform.GetChild(0).gameObject;

        if (exit != null)
            exit.SetActive(true);
    }

    private void SetHovered(bool hovered)
    {
        if (hovered && laptopOpenSound != null)
            laptopOpenSound.Play();

        _laptopClosed.SetActive(!hovered);
        _laptopOpen.SetActive(hovered);
    }
}
