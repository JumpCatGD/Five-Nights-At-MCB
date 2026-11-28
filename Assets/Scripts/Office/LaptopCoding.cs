using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LaptopCoding : MonoBehaviour
{
    public static LaptopCoding Instance { get; private set; }

    [SerializeField] private GameObject laptopScreen;
    [SerializeField, Min(0f)] private float idleGraceSeconds = 12f;
    [SerializeField, Min(0f)] private float idleSuspicionPerSecond = 2f;
    [SerializeField, Min(0f)] private float manualRecoveryPerSecond = 1.5f;
    [SerializeField, Min(0f)] private float aiSuspicionPerSecond = 4f;
    [SerializeField, Min(0f)] private float manualCharactersPerSecond = 8f;
    [SerializeField, Min(0f)] private float aiCharactersPerSecond = 32f;

    private const string SampleCode =
        "using UnityEngine;\n\n" +
        "public class NightProgram : MonoBehaviour\n" +
        "{\n" +
        "    private float progress;\n\n" +
        "    void Update()\n" +
        "    {\n" +
        "        progress += Time.deltaTime;\n" +
        "        if (progress > 10f)\n" +
        "            Debug.Log(\"Almost done\");\n" +
        "    }\n" +
        "}\n\n";

    private TextMeshProUGUI codeLabel;
    private TextMeshProUGUI warningLabel;
    private TextMeshProUGUI aiLabel;
    private TextMeshProUGUI suspicionLabel;
    private TMP_FontAsset uiFont;
    private Image suspicionFill;
    private bool writingHeld;
    private bool aiEnabled;
    private float characterProgress;
    private int visibleCharacters;
    private int blockNumber;
    private string writtenCode = "";
    private float inactiveSeconds;
    private float aiPhaseRemaining;
    private bool aiBurst;
    private float helpProgress;
    private int helpRequested;
    private int helpRepetitions;

    public float Suspicion { get; private set; }
    public bool IsFullySuspicious => Suspicion >= 100f;
    public bool IsWriting => writingHeld && laptopScreen != null && laptopScreen.activeInHierarchy;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            enabled = false;
            return;
        }
        Instance = this;
        uiFont = TMP_FontAsset.CreateFontAsset("Arial", "Regular");
        if (laptopScreen != null)
            BuildInterface();
        NextAiPhase();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void SetWriting(bool held)
    {
        writingHeld = held && laptopScreen != null && laptopScreen.activeInHierarchy;
        if (writingHeld)
            inactiveSeconds = 0f;
    }

    private void ToggleAi()
    {
        aiEnabled = !aiEnabled;
        aiLabel.text = aiEnabled ? "ИИ: ВКЛ" : "ИИ: ВЫКЛ";
    }

    private void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing)
            return;

        if (laptopScreen == null || !laptopScreen.activeInHierarchy)
            writingHeld = false;

        float dt = Time.deltaTime;
        if (IsFullySuspicious)
        {
            if (writingHeld)
                DrawHelp(dt);
            UpdateSuspicionDisplay();
            return;
        }

        if (writingHeld)
        {
            inactiveSeconds = 0f;
            characterProgress += (aiEnabled ? aiCharactersPerSecond : manualCharactersPerSecond) * dt;
            int toDraw = Mathf.FloorToInt(characterProgress);
            characterProgress -= toDraw;
            DrawCharacters(toDraw);

            if (aiEnabled)
            {
                aiPhaseRemaining -= dt;
                if (aiPhaseRemaining <= 0f)
                    NextAiPhase();
                if (aiBurst)
                    Suspicion = Mathf.Min(100f, Suspicion + aiSuspicionPerSecond * dt);
            }
            else
            {
                Suspicion = Mathf.Max(0f, Suspicion - manualRecoveryPerSecond * dt);
            }
        }
        else
        {
            inactiveSeconds += dt;
            if (inactiveSeconds > idleGraceSeconds)
                Suspicion = Mathf.Min(100f, Suspicion + idleSuspicionPerSecond * dt);
        }

        if (IsFullySuspicious)
        {
            warningLabel.gameObject.SetActive(true);
            codeLabel.text = "";
            if (writingHeld)
                DrawHelp(dt);
        }
        UpdateSuspicionDisplay();
    }

    private void UpdateSuspicionDisplay()
    {
        if (suspicionFill != null)
        {
            ((RectTransform)suspicionFill.transform).anchorMax = new Vector2(Suspicion / 100f, 1f);
            suspicionFill.color = Color.Lerp(new Color(0.25f, 0.8f, 0.35f), Color.red, Suspicion / 100f);
            suspicionLabel.text = $"ПОДОЗРЕНИЕ: {Mathf.CeilToInt(Suspicion)}%";
        }
    }

    private void DrawHelp(float dt)
    {
        helpProgress += dt * 3f;
        int repetitions = Mathf.Min(12, 1 + Mathf.FloorToInt(helpProgress));
        if (repetitions == helpRequested)
            return;
        helpRequested = repetitions;

        var line = new StringBuilder();
        int fittingRepetitions = 0;
        float availableWidth = codeLabel.rectTransform.rect.width - 20f;
        for (int i = 0; i < repetitions; i++)
        {
            line.Append("ПОМОГИТЕ");
            if (codeLabel.GetPreferredValues(line.ToString()).x > availableWidth)
            {
                line.Length -= "ПОМОГИТЕ".Length;
                break;
            }
            fittingRepetitions++;
        }
        repetitions = fittingRepetitions;
        if (repetitions == helpRepetitions)
            return;

        helpRepetitions = repetitions;
        var screen = new StringBuilder();
        for (int i = 0; i < 15; i++)
        {
            if (i > 0)
                screen.Append('\n');
            screen.Append(line);
        }
        codeLabel.text = screen.ToString();
    }

    private void NextAiPhase()
    {
        aiBurst = !aiBurst;
        aiPhaseRemaining = aiBurst ? Random.Range(2f, 4f) : Random.Range(4f, 8f);
    }

    private void DrawCharacters(int count)
    {
        if (count <= 0 || codeLabel == null)
            return;

        while (count > 0)
        {
            int available = SampleCode.Length - visibleCharacters;
            int take = Mathf.Min(count, available);
            writtenCode += SampleCode.Substring(visibleCharacters, take);
            visibleCharacters += take;
            count -= take;
            if (visibleCharacters == SampleCode.Length)
            {
                visibleCharacters = 0;
                blockNumber++;
                writtenCode += $"// task {blockNumber + 1}\n";
            }
        }

        int lineCount = 0;
        for (int i = writtenCode.Length - 1; i >= 0; i--)
        {
            if (writtenCode[i] != '\n' || ++lineCount <= 17)
                continue;
            writtenCode = writtenCode.Substring(i + 1);
            break;
        }
        codeLabel.text = writtenCode;
    }

    private void BuildInterface()
    {
        RectTransform root = laptopScreen.transform as RectTransform;
        warningLabel = Label("TooLate", root, new Vector2(90f, -155f),
            new Vector2(1600f, 50f), 40f, "СЛИШКОМ ПОЗДНО...");
        warningLabel.color = Color.red;
        warningLabel.gameObject.SetActive(false);

        codeLabel = Label("WrittenCode", root, new Vector2(90f, -225f),
            new Vector2(1700f, 550f), 28f, "");
        codeLabel.alignment = TextAlignmentOptions.TopLeft;
        codeLabel.textWrappingMode = TextWrappingModes.NoWrap;
        codeLabel.overflowMode = TextOverflowModes.Truncate;
        codeLabel.color = new Color(0.75f, 0.9f, 1f);

        var aiButton = Button("AiSwitch", root, new Vector2(100f, 225f), new Vector2(230f, 58f));
        aiLabel = Label("Text", aiButton.transform, Vector2.zero, Vector2.zero, 30f, "ИИ: ВЫКЛ", true);
        aiButton.onClick.AddListener(ToggleAi);

        var writeButton = Button("WriteCode", root, new Vector2(350f, 225f), new Vector2(420f, 58f));
        Label("Text", writeButton.transform, Vector2.zero, Vector2.zero, 30f, "УДЕРЖИВАЙ: ПИСАТЬ", true);
        writeButton.gameObject.AddComponent<LaptopWriteHold>().Bind(this);

        suspicionLabel = Label("SuspicionText", root, new Vector2(850f, 262f),
            new Vector2(550f, 42f), 30f, "ПОДОЗРЕНИЕ: 0%");
        var track = Panel("SuspicionTrack", root, new Vector2(850f, 205f),
            new Vector2(600f, 26f), new Color(0.1f, 0.1f, 0.1f, 1f));
        suspicionFill = Panel("SuspicionFill", track.transform, Vector2.zero,
            Vector2.zero, Color.green);
        var fillRect = (RectTransform)suspicionFill.transform;
        Stretch(fillRect);
        fillRect.anchorMax = new Vector2(0f, 1f);
    }

    private static Image Panel(string name, Transform parent, Vector2 position, Vector2 size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = rect.anchorMax = Vector2.zero;
        rect.pivot = Vector2.zero;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        var image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static Button Button(string name, Transform parent, Vector2 position, Vector2 size)
    {
        var image = Panel(name, parent, position, size, new Color(0.15f, 0.17f, 0.28f));
        image.raycastTarget = true;
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        return button;
    }

    private static TextMeshProUGUI Label(string name, Transform parent, Vector2 position,
        Vector2 size, float fontSize, string text, bool stretch = false)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var rect = (RectTransform)go.transform;
        if (stretch)
            Stretch(rect);
        else
        {
            bool topAligned = name == "WrittenCode" || name == "TooLate";
            rect.anchorMin = rect.anchorMax = topAligned ? new Vector2(0f, 1f) : Vector2.zero;
            rect.pivot = topAligned ? new Vector2(0f, 1f) : Vector2.zero;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
        var label = go.GetComponent<TextMeshProUGUI>();
        var coding = parent.GetComponentInParent<LaptopCoding>();
        if (coding != null && coding.uiFont != null)
            label.font = coding.uiFont;
        label.text = text;
        label.fontSize = fontSize;
        label.color = Color.white;
        label.alignment = stretch ? TextAlignmentOptions.Center : TextAlignmentOptions.Left;
        label.raycastTarget = false;
        return label;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}
