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
    Text scareText;
    bool scareLogged;

    public void TriggerJumpscare(Sprite face = null)
    {
        if (State != GameState.Playing)
            return;

        JumpscareSprite = face;
        SetState(GameState.Jumpscare);
        if (scareRoutine != null)
            StopCoroutine(scareRoutine);
        scareRoutine = StartCoroutine(PlayScare());
    }

    public void OnJumpscareFinished()
    {
        SetState(GameState.GameOver);
    }

    IEnumerator PlayScare()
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

        if (JumpscareSprite != null && !scareLogged)
        {
            scareLogged = true;
            Debug.Log($"Ночь {NightNumber}, {GetClockText()}: игрока поймали. Скример.");
        }

        float faceTime = UnityEngine.Random.Range(4f, 5f);
        float elapsed = 0f;
        while (elapsed < faceTime)
        {
            elapsed += Time.unscaledDeltaTime;
            float kick = Mathf.Clamp01(1f - elapsed / 0.18f);
            if (scareFace != null)
            {
                float slam = 1f + 0.18f * kick;
                scareFace.rectTransform.localScale = new Vector3(slam, slam, 1f);
                scareFace.color = Color.Lerp(Color.white, new Color(1f, 0.92f, 0.92f), 1f - kick);
                float shake = 18f * kick;
                scareFace.rectTransform.anchoredPosition = UnityEngine.Random.insideUnitCircle * shake;
            }
            yield return null;
        }

        if (scareFace != null)
            scareFace.enabled = false;
        if (scareText != null)
            scareText.enabled = true;

        float verdictTime = UnityEngine.Random.Range(5f, 6f);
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
        var outline = textObject.AddComponent<Outline>();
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
