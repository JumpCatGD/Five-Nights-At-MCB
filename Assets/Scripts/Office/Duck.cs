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

    private SpriteRenderer spriteRenderer;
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
        originalSprite = spriteRenderer.sprite;
        originalPosition = transform.position;
    }

    void Update()
    {
        if (isClicked || Mouse.current == null) return;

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
