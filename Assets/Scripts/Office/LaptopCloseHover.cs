using UnityEngine;
using UnityEngine.EventSystems;

public class LaptopCloseHover : MonoBehaviour, IPointerEnterHandler
{
    [SerializeField] private GameObject laptopScreen;

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (laptopScreen != null && laptopScreen.activeInHierarchy)
            laptopScreen.SetActive(false);
    }
}
