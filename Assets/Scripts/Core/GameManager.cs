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
    [SerializeField] private int[] tasksByNight = { 5, 6, 7, 8, 9, 10 };
    [SerializeField, Range(0f, 1f)] private float earliestTaskCompletionFraction = 0.5f;

    public event Action<GameState> StateChanged;
    public event Action<int> HourChanged;
    public event Action<int> NightStarted;

    public GameState State { get; private set; } = GameState.Menu;
    public int NightNumber { get; private set; }
    public int CurrentHour { get; private set; }
    public int TaskTarget => tasksByNight == null || tasksByNight.Length == 0
        ? 5 : Mathf.Max(1, tasksByNight[Mathf.Clamp(NightNumber - 1, 0, tasksByNight.Length - 1)]);

    public System.Random Rng { get; private set; }

    private float timer;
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
            Debug.LogError("GameSettings �� �������� � GameManager", this);
            enabled = false;
        }
    }

    private void Start()
    {
        int savedNight = PlayerPrefs.GetInt("CurrentNight", settings.startingNight);
        StartNight(savedNight);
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
            CurrentHour = settings.hoursPerNight;
            CompleteNight();
            return;
        }

        LaptopCoding coding = LaptopCoding.Instance;
        if (coding != null && coding.TaskNight == NightNumber
            && coding.CompletedTasks >= TaskTarget
            && timer >= TotalNightSeconds * earliestTaskCompletionFraction)
            CompleteNight();
    }

    private void CompleteNight()
    {
        SetState(GameState.NightComplete);
        SceneManager.LoadScene("WinScreen");
    }

    public void StartNight(int number)
    {
        NightNumber = Mathf.Clamp(number, 1, settings.totalNights);
        timer = 0f;
        CurrentHour = 0;

        Rng = settings.randomSeed == 0
            ? new System.Random()
            : new System.Random(settings.randomSeed + NightNumber);

        if (LaptopCoding.Instance != null)
            LaptopCoding.Instance.ResetForNight(this);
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
        StartNight(NightNumber);
    }

    [Header("��������� ��������")]
    [SerializeField] private AudioClip jumpscareSound;
    [SerializeField, Range(0f, 1f)] private float jumpscareVolume = 1f;

    public Sprite JumpscareSprite { get; private set; }

    Coroutine scareRoutine;
    GameObject scareRoot;
    Image scareBg;
    Image scareFace;
    Image scareOverlay;
    Text scareText;
    AudioSource scareAudio;
    AudioClip currentScareClip;
    bool scareLogged;

    public void TriggerJumpscare(Sprite face = null, AudioClip customSound = null)
    {
        if (State != GameState.Playing)
            return;

        JumpscareSprite = face;
        currentScareClip = customSound != null ? customSound : jumpscareSound;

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
            PlayJumpscareAudio();
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }

        if (JumpscareSprite != null && !scareLogged)
        {
            scareLogged = true;
            Debug.Log($"���� {NightNumber}, {GetClockText()}: ������ �������. �������.");
        }

        Camera cam = Camera.main;
        Vector3 originalCamPos = cam != null ? cam.transform.position : Vector3.zero;

        float faceTime = UnityEngine.Random.Range(1.2f, 1.6f);
        float elapsed = 0f;

        while (elapsed < faceTime)
        {
            elapsed += Time.unscaledDeltaTime;

            // 1. ������ ����� �� ������� + ���������
            float popIn = Mathf.Clamp01(elapsed / 0.12f);
            float baseScale = Mathf.Lerp(0.15f, 1.25f, popIn * popIn);
            float pulse = Mathf.Sin(elapsed * 45f) * 0.08f * popIn;
            float finalScale = baseScale + pulse;

            // 2. ������ ���� � ������
            float shakeIntensity = Mathf.Lerp(55f, 22f, elapsed / faceTime);
            Vector2 faceOffset = UnityEngine.Random.insideUnitCircle * shakeIntensity;

            if (cam != null)
            {
                Vector2 camOffset = UnityEngine.Random.insideUnitCircle * (shakeIntensity * 0.08f);
                cam.transform.position = new Vector3(
                    originalCamPos.x + camOffset.x,
                    originalCamPos.y + camOffset.y,
                    originalCamPos.z);
                cam.transform.rotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(-4f, 4f));
            }


            // 3. ���������� �� ����
            float strobe = Mathf.PingPong(elapsed * 28f, 1f);
            if (scareBg != null)
            {
                if (strobe > 0.82f)
                    scareBg.color = new Color(0.75f, 0.05f, 0.05f, 1f);
                else if (strobe > 0.65f)
                    scareBg.color = new Color(0.25f, 0.25f, 0.25f, 1f);
                else
                    scareBg.color = Color.black;
            }

            // 4. �������� � �������� ������ ����
            if (scareFace != null)
            {
                scareFace.rectTransform.localScale = new Vector3(finalScale, finalScale, 1f);
                scareFace.rectTransform.anchoredPosition = faceOffset;
                scareFace.rectTransform.localRotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(-6f, 6f));
                scareFace.enabled = JumpscareSprite != null;
                scareFace.color = strobe > 0.75f
                    ? new Color(1f, 0.4f, 0.4f, 1f)
                    : Color.white;
            }

            // 5. ׸���� ������� ������ ���� �������� (������ ������ ����� / �����)
            if (scareOverlay != null)
            {
                float topFlicker = Mathf.Sin(elapsed * 65f) + Mathf.Cos(elapsed * 37f);
                if (topFlicker > 1.15f)
                {
                    // ������ ���������� ������ ������� ������ ��������
                    scareOverlay.color = new Color(0f, 0f, 0f, 0.96f);
                }
                else if (topFlicker > 0.55f)
                {
                    // �������������� ���������� ������ ����
                    scareOverlay.color = new Color(0f, 0f, 0f, 0.55f);
                }
                else if (strobe > 0.92f)
                {
                    // ������ ����� ������� ������� ������ ����� ������
                    scareOverlay.color = new Color(0.85f, 0.02f, 0.02f, 0.45f);
                }
                else
                {
                    // ��������� � ������� ����� ���������
                    scareOverlay.color = new Color(0f, 0f, 0f, 0f);
                }
            }

            yield return null;
        }

        if (cam != null) { cam.transform.position = originalCamPos; cam.transform.rotation = Quaternion.identity; }
        if (scareBg != null)
            scareBg.color = Color.black;
        if (scareOverlay != null)
            scareOverlay.color = new Color(0f, 0f, 0f, 0f);
        if (scareFace != null)
            scareFace.enabled = false;
        if (scareText != null)
            scareText.enabled = true;

        float verdictTime = UnityEngine.Random.Range(1.4f, 1.8f);
        float shown = 0f;
        while (shown < verdictTime)
        {
            shown += Time.unscaledDeltaTime;
            yield return null;
        }

        SceneManager.LoadScene("MainMenu");
    }

    void PlayJumpscareAudio()
    {
        AudioClip clipToPlay = currentScareClip != null ? currentScareClip : jumpscareSound;
        if (clipToPlay == null)
            return;

        if (scareAudio == null)
        {
            scareAudio = (AudioSource)gameObject.GetComponent(typeof(AudioSource));
            if (scareAudio == null)
                scareAudio = (AudioSource)gameObject.AddComponent(typeof(AudioSource));
        }

        scareAudio.playOnAwake = false;
        scareAudio.loop = false;
        scareAudio.volume = 1f;
        scareAudio.PlayOneShot(clipToPlay, jumpscareVolume * AudioLevels.Effects);
    }

    void ReturnFromCameras()
    {
        ToggleCams cams = (ToggleCams)FindAnyObjectByType(typeof(ToggleCams));
        if (cams != null)
            cams.CloseCameras();

        GameObject officeObject = GameObject.Find("main_office");
        if (officeObject != null)
        {
            officeObject.SetActive(true);
            SpriteRenderer office = (SpriteRenderer)officeObject.GetComponent(typeof(SpriteRenderer));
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
        var canvas = (Canvas)scareRoot.AddComponent(typeof(Canvas));
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        var scaler = (CanvasScaler)scareRoot.AddComponent(typeof(CanvasScaler));
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scareRoot.AddComponent(typeof(GraphicRaycaster));

        // 1. ������ ���
        var blackObject = new GameObject("Black");
        blackObject.transform.SetParent(scareRoot.transform, false);
        scareBg = (Image)blackObject.AddComponent(typeof(Image));
        scareBg.sprite = WhiteSprite();
        scareBg.color = Color.black;
        scareBg.raycastTarget = true;
        Stretch(scareBg.rectTransform);

        // 2. ���� ��������
        var faceObject = new GameObject("Face");
        faceObject.transform.SetParent(scareRoot.transform, false);
        scareFace = (Image)faceObject.AddComponent(typeof(Image));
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

        // 3. ������� �������� ���� ������ ��������
        var overlayObject = new GameObject("TopBlackOverlay");
        overlayObject.transform.SetParent(scareRoot.transform, false);
        scareOverlay = (Image)overlayObject.AddComponent(typeof(Image));
        scareOverlay.sprite = WhiteSprite();
        scareOverlay.color = new Color(0f, 0f, 0f, 0f);
        scareOverlay.raycastTarget = false;
        Stretch(scareOverlay.rectTransform);

        // 4. ��������� �������
        var textObject = new GameObject("Verdict");
        textObject.transform.SetParent(scareRoot.transform, false);
        scareText = (Text)textObject.AddComponent(typeof(Text));
        scareText.text = "��� ���������";
        scareText.alignment = TextAnchor.MiddleCenter;
        scareText.fontSize = 86;
        scareText.color = new Color(0.62f, 0.02f, 0.04f, 1f);
        scareText.font = (Font)Resources.GetBuiltinResource(typeof(Font), "LegacyRuntime.ttf");
        if (scareText.font == null)
            scareText.font = (Font)Resources.Load("Fonts & Materials/LiberationSans", typeof(Font));
        if (scareText.font == null)
            scareText.font = Font.CreateDynamicFontFromOSFont("Arial", 86);
        scareText.horizontalOverflow = HorizontalWrapMode.Overflow;
        scareText.verticalOverflow = VerticalWrapMode.Overflow;
        scareText.enabled = false;
        var outline = (Outline)textObject.AddComponent(typeof(Outline));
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
    //����� ����� � ������� 00:00 � 06:00.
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
