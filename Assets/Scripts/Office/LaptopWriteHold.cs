using UnityEngine;
using UnityEngine.EventSystems;

public class LaptopWriteHold : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    private LaptopCoding coding;

    public void Bind(LaptopCoding owner) => coding = owner;
    public void OnPointerDown(PointerEventData eventData) => coding?.SetWriting(true);
    public void OnPointerUp(PointerEventData eventData) => coding?.SetWriting(false);
    public void OnPointerExit(PointerEventData eventData) => coding?.SetWriting(false);
    private void OnDisable() => coding?.SetWriting(false);
}
