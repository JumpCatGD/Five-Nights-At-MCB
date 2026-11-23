using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public enum GameState
{
    Menu,
    Playing,
    Paused,
    Jumpscare,
    NightComplete,
    GameOver,
    GameWon
}

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [SerializeField] private GameSettings settings;

    [Header("Звук скримера по умолчанию")]
    [SerializeField] private AudioClip defaultJumpscareSound;
    [SerializeField][Range(0f, 1f)] private float jumpscareVolume = 1f;

    // События, на которые подписываются другие системы
    public event Action<GameState> StateChanged;
    public event Action<int> HourChanged;   // 0..6
    public event Action<int> NightStarted;  // номер ночи

    public GameState State { get; private set; } = GameState.Menu;
    public int NightNumber { get; private set; }
    public int CurrentHour { get; private set; }

    // Генератор случайных чисел текущей ночи (NFR-03)
    public System.Random Rng { get; private set; }

    private float timer;   // реальные секунды с начала ночи
    private float TotalNightSeconds => settings.hoursPerNight * settings.secondsPerGameHour;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (settings == null)
        {
            Debug.LogError("GameSettings не назначен в GameManager", this);
            enabled = false;
        }
    }

    private void Start()
    {
        StartNight(settings.startingNight);
    }

    private void Update()
    {
        if (State != GameState.Playing) return;

        timer += Time.deltaTime;

        int hour = Mathf.Min(
            Mathf.FloorToInt(timer / settings.secondsPerGameHour),
            settings.hoursPerNight);

        if (hour != CurrentHour)
        {
            CurrentHour = hour;
            HourChanged?.Invoke(CurrentHour);
        }

        if (timer >= TotalNightSeconds)
        {
            timer = TotalNightSeconds;
            SetState(GameState.NightComplete);
        }
    }

    public void StartNight(int number)
    {
        NightNumber = Mathf.Clamp(number, 1, settings.totalNights);
        timer = 0f;
        CurrentHour = 0;

        // Отдельный генератор на каждую ночь.
        // При одинаковом seed поведение противников повторяется, что нужно для баланса.
        Rng = settings.randomSeed == 0
            ? new System.Random()
            : new System.Random(settings.randomSeed + NightNumber);

        SetState(GameState.Playing);
        NightStarted?.Invoke(NightNumber);
        HourChanged?.Invoke(CurrentHour);
    }

    public void NextNight()
    {
        if (NightNumber >= settings.totalNights)
        {
            SetState(GameState.GameWon);
            return;
        }

        StartNight(NightNumber + 1);
    }

    public void RetryNight()
    {
        // Повтор той же ночи с тем же номером (FR-04)
        StartNight(NightNumber);
    }

    public Sprite JumpscareSprite { get; private set; }

    Coroutine scareRoutine;
    GameObject scareRoot;
    Image scareFace;
    Image scareFlash;
    Text scareText;
    bool scareLogged;

    public void TriggerJumpscare(Sprite face = null, AudioClip customSound = null)
    {
        if (State != GameState.Playing)
            return;

        JumpscareSprite = face;
        SetState(GameState.Jumpscare);
        if (scareRoutine != null)
            StopCoroutine(scareRoutine);
        scareRoutine = StartCoroutine(PlayScare(customSound));
    }

    public void OnJumpscareFinished()
    {
        SetState(GameState.GameOver);
    }

    IEnumerator PlayScare(AudioClip customSound = null)
    {
        try
        {
            ReturnFromCameras();
            BuildScareScreen();
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }

        // Резкий громкий звук скримера (индивидуальный звук учителя или запасной общий)
        AudioClip clipToPlay = customSound != null ? customSound : defaultJumpscareSound;
        if (clipToPlay != null)
        {
            Vector3 listenerPos = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
            AudioSource.PlayClipAtPoint(clipToPlay, listenerPos, jumpscareVolume);
        }

        if (JumpscareSprite != null && !scareLogged)
        {
            scareLogged = true;
            Debug.Log($"Ночь {NightNumber}, {GetClockText()}: игрока поймали. Скример.");
        }

        float faceTime = 2.4f;
        float elapsed = 0f;

        while (elapsed < faceTime)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / faceTime);

            // 1. Резкое приближение лица прямо в экран
            float zoomT = Mathf.Clamp01(elapsed / 0.22f);
            float easeOut = 1f - Mathf.Pow(1f - zoomT, 3f);
            float slam = Mathf.Lerp(0.45f, 1.38f, easeOut) + progress * 0.14f;

            if (scareFace != null)
            {
                scareFace.rectTransform.localScale = new Vector3(slam, slam, 1f);

                // 2. Постоянная бешеная тряска
                float shake = Mathf.Lerp(45f, 16f, progress);
                scareFace.rectTransform.anchoredPosition = UnityEngine.Random.insideUnitCircle * shake;

                // Резкое дёрганье наклона головы
                float tilt = Mathf.Sin(elapsed * 55f) * 4.5f;
                scareFace.rectTransform.localRotation = Quaternion.Euler(0f, 0f, tilt);
            }

            // 3. Стробоскопическое мигание экрана (красно-белые вспышки)
            if (scareFlash != null)
            {
                float flashStrength = elapsed < 0.95f
                    ? (Mathf.Sin(elapsed * 65f) > 0f ? 0.55f : 0f)
                    : 0f;

                Color flashColor = (Mathf.Sin(elapsed * 30f) > 0f)
                    ? new Color(1f, 0.12f, 0.12f, flashStrength)
                    : new Color(1f, 1f, 1f, flashStrength * 0.8f);

                scareFlash.color = flashColor;
            }

            yield return null;
        }

        if (scareFlash != null)
            scareFlash.color = Color.clear;
        if (scareFace != null)
            scareFace.enabled = false;
        if (scareText != null)
            scareText.enabled = true;

        float verdictTime = 3.5f;
        float shown = 0f;
        while (shown < verdictTime)
        {
            shown += Time.unscaledDeltaTime;
            yield return null;
        }

        SceneManager.LoadScene("MainMenu");
    }

    void ReturnFromCameras()
    {
        ToggleCams cams = FindAnyObjectByType<ToggleCams>();
        if (cams != null)
            cams.CloseCameras();

        GameObject officeObject = GameObject.Find("main_office");
        if (officeObject != null)
        {
            officeObject.SetActive(true);
            SpriteRenderer office = officeObject.GetComponent<SpriteRenderer>();
            if (office != null)
                office.enabled = true;
        }

        GameObject view = GameObject.Find("CameraView");
        if (view != null && view.activeSelf)
            view.SetActive(false);
    }

    void BuildScareScreen()
    {
        if (scareRoot != null)
            Destroy(scareRoot);

        scareRoot = new GameObject("ScareScreen");
        var canvas = scareRoot.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        var scaler = scareRoot.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scareRoot.AddComponent<GraphicRaycaster>();

        var blackObject = new GameObject("Black");
        blackObject.transform.SetParent(scareRoot.transform, false);
        var black = blackObject.AddComponent<Image>();
        black.sprite = WhiteSprite();
        black.color = Color.black;
        black.raycastTarget = true;
        Stretch(black.rectTransform);

        var faceObject = new GameObject("Face");
        faceObject.transform.SetParent(scareRoot.transform, false);
        scareFace = faceObject.AddComponent<Image>();
        scareFace.sprite = JumpscareSprite;
        scareFace.preserveAspect = true;
        scareFace.color = Color.white;
        scareFace.enabled = JumpscareSprite != null;
        RectTransform faceRect = scareFace.rectTransform;
        faceRect.anchorMin = new Vector2(0.5f, 0.5f);
        faceRect.anchorMax = new Vector2(0.5f, 0.5f);
        faceRect.pivot = new Vector2(0.5f, 0.5f);
        faceRect.sizeDelta = new Vector2(1680f, 980f);
        faceRect.anchoredPosition = Vector2.zero;

        var flashObject = new GameObject("Flash");
        flashObject.transform.SetParent(scareRoot.transform, false);
        scareFlash = flashObject.AddComponent<Image>();
        scareFlash.sprite = WhiteSprite();
        scareFlash.color = Color.clear;
        scareFlash.raycastTarget = false;
        Stretch(scareFlash.rectTransform);

        var textObject = new GameObject("Verdict");
        textObject.transform.SetParent(scareRoot.transform, false);
        scareText = textObject.AddComponent<Text>();
        scareText.text = "вас отчислили";
        scareText.alignment = TextAnchor.MiddleCenter;
        scareText.fontSize = 86;
        scareText.color = new Color(0.62f, 0.02f, 0.04f, 1f);
        scareText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (scareText.font == null)
            scareText.font = Resources.Load<Font>("Fonts & Materials/LiberationSans");
        if (scareText.font == null)
            scareText.font = Font.CreateDynamicFontFromOSFont("Arial", 86);
        scareText.horizontalOverflow = HorizontalWrapMode.Overflow;
        scareText.verticalOverflow = VerticalWrapMode.Overflow;
        scareText.enabled = false;
        var outline = textObject.AddComponent(typeof(Outline)) as Outline;
        outline.effectColor = new Color(0.2f, 0f, 0f, 1f);
        outline.effectDistance = new Vector2(4f, -3f);
        Stretch(scareText.rectTransform);
    }
    static Sprite WhiteSprite()
    {
        var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f));
    }
    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
    public void TogglePause()
    {
        if (State == GameState.Playing) SetState(GameState.Paused);
        else if (State == GameState.Paused) SetState(GameState.Playing);
    }
    //Текст часов в формате 00:00 … 06:00.
    public string GetClockText()
    {
        float hourFloat = timer / settings.secondsPerGameHour;
        int hour = Mathf.Min(Mathf.FloorToInt(hourFloat), settings.hoursPerNight);
        int minute = hour >= settings.hoursPerNight
        ? 0
        : Mathf.FloorToInt((hourFloat - hour) * 60f);
        return $"{hour:00}:{minute:00}";
    }
    private void SetState(GameState newState)
    {
        if (State == newState) return;
        State = newState;
        StateChanged?.Invoke(newState);
    }
}