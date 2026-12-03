using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

// Видео помех поверх картинки камеры. Обычно почти прозрачное.
// На переключении камеры на несколько миллисекунд показывается целиком.
public class CameraStaticOverlay : MonoBehaviour
{
    const float BurstSeconds = 0.08f;
    const float VeilAlpha = 0.015f;

    VideoClip clip;
    VideoPlayer player;
    RenderTexture texture;
    Canvas canvas;
    RawImage image;
    float burstUntil;
    bool missingLogged;

    public void Burst(float seconds = BurstSeconds)
    {
        EnsurePlayer();
        float until = Time.unscaledTime + seconds;
        if (until > burstUntil)
            burstUntil = until;
    }

    public void Present(bool visible)
    {
        EnsurePlayer();
        bool alive = visible && player != null && image != null;
        if (canvas != null)
            canvas.enabled = alive;
        if (!alive)
        {
            if (player != null && player.isPlaying)
                player.Pause();
            return;
        }

        if (!player.isPlaying)
            player.Play();

        bool hard = Time.unscaledTime < burstUntil;
        Color color = Color.white;
        color.a = hard ? 1f : VeilAlpha;
        image.color = color;
        image.texture = texture;
    }

    void EnsurePlayer()
    {
        if (player != null)
            return;

        if (clip == null)
            clip = Resources.Load<VideoClip>("CameraNoise");
        if (clip == null)
        {
            if (!missingLogged)
            {
                missingLogged = true;
                Debug.LogWarning("Не найдено видео помех CameraNoise");
            }
            return;
        }

        texture = new RenderTexture(1280, 720, 0);
        texture.Create();

        var host = new GameObject("CameraNoisePlayer");
        player = host.AddComponent<VideoPlayer>();
        player.playOnAwake = false;
        player.isLooping = true;
        player.waitForFirstFrame = false;
        player.skipOnDrop = true;
        player.audioOutputMode = VideoAudioOutputMode.None;
        player.renderMode = VideoRenderMode.RenderTexture;
        player.aspectRatio = VideoAspectRatio.Stretch;
        player.targetTexture = texture;
        player.clip = clip;
        player.Play();

        var canvasObject = new GameObject("CameraNoiseCanvas");
        canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        var scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        var imageObject = new GameObject("Noise");
        imageObject.transform.SetParent(canvasObject.transform, false);
        image = imageObject.AddComponent<RawImage>();
        image.texture = texture;
        image.raycastTarget = false;
        image.color = new Color(1f, 1f, 1f, VeilAlpha);

        RectTransform rect = image.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        canvas.enabled = false;
    }

    void OnDestroy()
    {
        if (player != null)
            Destroy(player.gameObject);
        if (canvas != null)
            Destroy(canvas.gameObject);
        if (texture != null)
        {
            texture.Release();
            Destroy(texture);
        }
    }
}
