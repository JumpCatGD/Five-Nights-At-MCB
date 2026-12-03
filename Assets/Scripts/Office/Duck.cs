using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(AudioSource))]
public class Duck : MonoBehaviour
{
    public Sprite newSprite;
    public AudioClip clickSound;
    public float duration = 1.0f;
    public float offsetX = 3.15f;
    public float offsetY = 0.15f;
    [SerializeField] private GameObject cameraView;
    [SerializeField] private GameObject laptopScreen;

    private SpriteRenderer spriteRenderer;
    private SpriteRenderer officeRenderer;
    private AudioSource audioSource;
    private Collider2D col;
    private Sprite originalSprite;
    private Vector3 originalPosition;
    private bool isClicked = false;

    void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        audioSource = GetComponent<AudioSource>();
        col = GetComponent<Collider2D>();
        officeRenderer = transform.parent != null ? transform.parent.GetComponent<SpriteRenderer>() : null;
        originalSprite = spriteRenderer.sprite;
        originalPosition = transform.position;
    }

    void Update()
    {
        bool inOffice = officeRenderer != null && officeRenderer.enabled
            && (cameraView == null || !cameraView.activeInHierarchy)
            && (laptopScreen == null || !laptopScreen.activeInHierarchy)
            && GameManager.Instance != null && GameManager.Instance.State == GameState.Playing;
        spriteRenderer.enabled = inOffice;
        col.enabled = inOffice;
        if (!inOffice || isClicked || Mouse.current == null || Camera.main == null)
            return;

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            Vector2 mousePos = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
            if (col.OverlapPoint(mousePos))
            {
                StartCoroutine(ShowTemporarySprite());
            }
        }
    }

    IEnumerator ShowTemporarySprite()
    {
        isClicked = true;

        if (newSprite != null)
        {
            spriteRenderer.sprite = newSprite;
        }
        transform.position = originalPosition + new Vector3(offsetX, offsetY, 0f);

        if (clickSound != null)
        {
            audioSource.PlayOneShot(clickSound);
        }

        yield return new WaitForSeconds(duration);

        spriteRenderer.sprite = originalSprite;
        transform.position = originalPosition;
        isClicked = false;
    }
}
