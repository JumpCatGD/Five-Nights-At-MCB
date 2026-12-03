using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

public class WinScreenUI : MonoBehaviour
{
    public VideoPlayer videoPlayer;
    public string nextSceneName = "MainMenu";
    public int maxNights = 5;
    [SerializeField] private Sprite happyEnd;
    [SerializeField, Min(0.1f)] private float happyEndFadeSeconds = 2.5f;
    [SerializeField, Min(0f)] private float happyEndHoldSeconds = 8f;

    bool saved;
    bool leaving;
    bool playbackConfirmed;
    bool failed;
    bool showingHappyEnd;
    int finishedNight = 1;
    float fallbackTimer = 20f;
    RenderTexture videoTexture;
    GameObject videoCanvas;
    GameObject happyEndCanvas;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "WinScreen")
            return;

        if (Object.FindAnyObjectByType<WinScreenUI>() != null)
            return;

        var host = new GameObject("WinScreenUI");
        host.AddComponent<WinScreenUI>();
    }

    private void Start()
    {
        SaveNextNightProgress();

        if (videoPlayer == null)
            videoPlayer = FindAnyObjectByType<VideoPlayer>();

        if (videoPlayer == null || videoPlayer.clip == null)
        {
            Debug.LogWarning("В сцене WinScreen не найден видеоролик победы.");
            fallbackTimer = 4f;
            failed = true;
            return;
        }

        videoTexture = new RenderTexture((int)videoPlayer.clip.width, (int)videoPlayer.clip.height, 0);
        videoTexture.Create();
        var canvasObject = new GameObject("WinVideoCanvas");
        videoCanvas = canvasObject;
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var imageObject = new GameObject("WinVideo");
        imageObject.transform.SetParent(canvasObject.transform, false);
        var image = imageObject.AddComponent<RawImage>();
        image.texture = videoTexture;
        image.color = Color.black;
        image.raycastTarget = false;
        RectTransform rect = image.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        videoPlayer.playOnAwake = false;
        videoPlayer.Stop();
        videoPlayer.renderMode = VideoRenderMode.RenderTexture;
        videoPlayer.targetTexture = videoTexture;
        videoPlayer.audioOutputMode = VideoAudioOutputMode.Direct;
        videoPlayer.loopPointReached += OnVideoFinished;
        videoPlayer.prepareCompleted += OnVideoPrepared;
        videoPlayer.errorReceived += OnVideoError;
        videoPlayer.Prepare();
    }

    private void Update()
    {
        if (leaving)
            return;

        if (!failed && videoPlayer != null && videoPlayer.isPlaying)
        {
            playbackConfirmed = true;
            return;
        }

        if (playbackConfirmed && !failed)
            return;

        fallbackTimer -= Time.unscaledDeltaTime;
        if (fallbackTimer <= 0f)
        {
            if (!failed)
                Debug.LogWarning("Видеоролик победы не начал воспроизведение.");
            Leave();
        }
    }

    private void OnVideoPrepared(VideoPlayer vp)
    {
        if (leaving || failed)
            return;

        vp.Play();
        fallbackTimer = 10f;
        var image = videoCanvas.GetComponentInChildren<RawImage>();
        image.color = Color.white;
    }

    private void OnVideoError(VideoPlayer vp, string message)
    {
        Debug.LogWarning($"Ошибка воспроизведения видеоролика победы: {message}");
        vp.Stop();
        failed = true;
        fallbackTimer = 4f;
    }

    private void SaveNextNightProgress()
    {
        if (saved)
            return;

        saved = true;
        int savedNight = PlayerPrefs.GetInt("CurrentNight", 1);
        finishedNight = Mathf.Clamp(savedNight, 1, maxNights);
        int nextNight = Mathf.Min(finishedNight + 1, maxNights);
        if (savedNight != nextNight)
        {
            PlayerPrefs.SetInt("CurrentNight", nextNight);
            PlayerPrefs.Save();
        }
    }

    private void OnVideoFinished(VideoPlayer vp)
    {
        Leave();
    }

    void Leave()
    {
        if (leaving || showingHappyEnd)
            return;

        if (finishedNight >= maxNights && happyEnd != null)
        {
            showingHappyEnd = true;
            StartCoroutine(ShowHappyEnd());
            return;
        }

        leaving = true;
        if (finishedNight < maxNights)
            SceneManager.LoadScene("NightIntro");
        else
            SceneManager.LoadScene(nextSceneName);
    }

    IEnumerator ShowHappyEnd()
    {
        happyEndCanvas = new GameObject("HappyEndCanvas");
        Canvas canvas = happyEndCanvas.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        var backgroundObject = new GameObject("Background");
        backgroundObject.transform.SetParent(happyEndCanvas.transform, false);
        Image background = backgroundObject.AddComponent<Image>();
        background.color = new Color(0f, 0f, 0f, 0f);
        background.raycastTarget = false;
        Stretch(background.rectTransform);

        var imageObject = new GameObject("HappyEnd");
        imageObject.transform.SetParent(happyEndCanvas.transform, false);
        Image image = imageObject.AddComponent<Image>();
        image.sprite = happyEnd;
        image.preserveAspect = true;
        image.color = new Color(1f, 1f, 1f, 0f);
        image.raycastTarget = false;
        Stretch(image.rectTransform);

        float elapsed = 0f;
        while (elapsed < happyEndFadeSeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            float opacity = Mathf.Clamp01(elapsed / happyEndFadeSeconds);
            background.color = new Color(0f, 0f, 0f, opacity);
            image.color = new Color(1f, 1f, 1f, opacity);
            yield return null;
        }

        yield return new WaitForSecondsRealtime(happyEndHoldSeconds);
        leaving = true;
        SceneManager.LoadScene(nextSceneName);
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private void OnDestroy()
    {
        if (videoPlayer != null)
        {
            videoPlayer.loopPointReached -= OnVideoFinished;
            videoPlayer.prepareCompleted -= OnVideoPrepared;
            videoPlayer.errorReceived -= OnVideoError;
            videoPlayer.targetTexture = null;
        }
        if (videoCanvas != null)
            Destroy(videoCanvas);
        if (happyEndCanvas != null)
            Destroy(happyEndCanvas);
        if (videoTexture != null)
        {
            videoTexture.Release();
            Destroy(videoTexture);
        }
    }
}
