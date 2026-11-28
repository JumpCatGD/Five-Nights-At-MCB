using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class MenuButtunStyle : MonoBehaviour, IPointerEnterHandler, ISelectHandler, IDeselectHandler, ISubmitHandler, IPointerClickHandler
{
    public Image backgroundImage;
    public TextMeshProUGUI buttonText;

    [Range(0f, 1f)]
    public float selectedAlpha = 0.4f;

    public AudioSource audioSource;
    public AudioClip clickSound;

    private Button button;

    private void Awake()
    {
        button = GetComponent<Button>();
        if (audioSource == null || audioSource.clip != null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
        }
        SetSelectedVisual(false);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (button != null && button.interactable)
        {
            EventSystem.current.SetSelectedGameObject(gameObject);
        }
    }

    public void OnSelect(BaseEventData eventData)
    {
        SetSelectedVisual(true);
    }

    public void OnDeselect(BaseEventData eventData)
    {
        SetSelectedVisual(false);
    }

    public void OnSubmit(BaseEventData eventData)
    {
        PlayClickSound();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        PlayClickSound();
    }

    private void PlayClickSound()
    {
        if (button != null && button.interactable && audioSource != null && clickSound != null)
        {
            audioSource.PlayOneShot(clickSound, AudioLevels.Effects);
        }
    }

    private void SetSelectedVisual(bool isSelected)
    {
        if (backgroundImage != null)
        {
            Color bg = backgroundImage.color;
            bg.a = isSelected ? selectedAlpha : 0f;
            backgroundImage.color = bg;
        }

        if (buttonText != null)
        {
            buttonText.color = isSelected ? Color.black : Color.white;
        }
    }
}
