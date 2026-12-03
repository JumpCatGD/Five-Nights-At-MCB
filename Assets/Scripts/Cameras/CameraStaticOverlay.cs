using UnityEngine;
using UnityEngine.UI;

// Процедурные аналоговые помехи поверх открытого монитора камер.
public class CameraStaticOverlay : MonoBehaviour
{
    const float BurstSeconds = 0.16f;

    Canvas canvas;
    RawImage image;
    RawImage transitionImage;
    Material material;
    Material transitionMaterial;
    float burstStart;
    float burstUntil;
    bool missingLogged;

    public void Burst(float seconds = BurstSeconds)
    {
        float now = Time.unscaledTime;
        if (now + seconds <= burstUntil)
            return;

        burstStart = now;
        burstUntil = now + seconds;
    }

    public void Present(bool visible, float transition = 0f)
    {
        if (!visible)
        {
            if (image != null)
                image.enabled = false;
            if (transitionImage != null)
                transitionImage.enabled = false;
            return;
        }

        EnsureOverlay();
        if (image == null || transitionImage == null)
            return;

        image.enabled = true;
        float remaining = burstUntil - Time.unscaledTime;
        float duration = burstUntil - burstStart;
        float burst = remaining > 0f && duration > 0f
            ? Mathf.Clamp01(remaining / duration)
            : 0f;
        transitionImage.enabled = burst > 0f || transition > 0f;
        if (transitionImage.enabled)
        {
            transitionMaterial.SetFloat("_Burst", burst);
            transitionMaterial.SetFloat("_Transition", transition);
        }
    }

    void EnsureOverlay()
    {
        if (canvas != null && image != null && transitionImage != null)
            return;

        Shader shader = Resources.Load<Shader>("CameraStatic");
        if (shader == null)
        {
            if (!missingLogged)
            {
                missingLogged = true;
                Debug.LogWarning("Не найден шейдер помех CameraStatic");
            }
            return;
        }

        material = new Material(shader);
        transitionMaterial = new Material(shader);
        var canvasObject = new GameObject("CameraNoiseCanvas");
        canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;

        var imageObject = new GameObject("Noise");
        imageObject.transform.SetParent(canvasObject.transform, false);
        image = imageObject.AddComponent<RawImage>();
        image.texture = Texture2D.whiteTexture;
        image.material = material;
        image.raycastTarget = false;
        image.enabled = false;

        RectTransform rect = image.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        var transitionObject = new GameObject("TransitionNoise");
        transitionObject.transform.SetParent(canvasObject.transform, false);
        transitionImage = transitionObject.AddComponent<RawImage>();
        transitionImage.texture = Texture2D.whiteTexture;
        transitionImage.material = transitionMaterial;
        transitionImage.raycastTarget = false;
        transitionImage.enabled = false;

        RectTransform transitionRect = transitionImage.rectTransform;
        transitionRect.anchorMin = Vector2.zero;
        transitionRect.anchorMax = Vector2.one;
        transitionRect.offsetMin = Vector2.zero;
        transitionRect.offsetMax = Vector2.zero;
    }

    void OnDestroy()
    {
        if (canvas != null)
            Destroy(canvas.gameObject);
        if (material != null)
            Destroy(material);
        if (transitionMaterial != null)
            Destroy(transitionMaterial);
    }
}
