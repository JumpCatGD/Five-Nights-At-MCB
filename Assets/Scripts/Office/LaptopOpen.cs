using UnityEngine;
using UnityEngine.EventSystems;

public class LaptopOpen : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
	[SerializeField] private GameObject _laptopClosed;
	[SerializeField] private GameObject _laptopOpen;
	AudioSource laptopOpenSound;

	private void Awake()
	{
		laptopOpenSound = GetComponent<AudioSource>();
		SetHovered(false);
	}
	private void OnDisable() => SetHovered(false);

	public void OnPointerEnter(PointerEventData eventData) => SetHovered(true);
	public void OnPointerExit(PointerEventData eventData) => SetHovered(false);

	private void SetHovered(bool hovered)
	{
		if (hovered && laptopOpenSound != null)
			laptopOpenSound.Play();

		_laptopClosed.SetActive(!hovered);
		_laptopOpen.SetActive(hovered);
	}
}