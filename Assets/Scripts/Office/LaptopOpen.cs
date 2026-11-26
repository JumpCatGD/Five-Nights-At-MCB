using UnityEngine;
using UnityEngine.EventSystems;

public class LaptopOpen : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    [SerializeField] private GameObject _laptopClosed;
    [SerializeField] private GameObject _laptopOpen;
    [SerializeField] private GameObject _laptopScreen; 
    AudioSource laptopOpenSound;

    private void Awake()
    {
        laptopOpenSound = GetComponent<AudioSource>();
        SetHovered(false);
    }
    private void OnDisable() => SetHovered(false);

    public void OnPointerEnter(PointerEventData eventData) => SetHovered(true);
    public void OnPointerExit(PointerEventData eventData) => SetHovered(false);

    public void OnPointerClick(PointerEventData eventData)
    {
        if (_laptopScreen != null)
            _laptopScreen.SetActive(true);
    }

    private void SetHovered(bool hovered)
    {
        if (hovered && laptopOpenSound != null)
            laptopOpenSound.Play();

        _laptopClosed.SetActive(!hovered);
        _laptopOpen.SetActive(hovered);
    }
}
