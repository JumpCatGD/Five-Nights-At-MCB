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
    [SerializeField, Min(0f)] private float aiCharactersPerSecond = 24f;
    [SerializeField] private Sprite warningSprite;
    [SerializeField] private TMP_FontAsset uiFont;

    private static readonly string[] Programs =
    {
        "using System.Collections.Generic;\n\n" +
        "public static class BracketCheck\n" +
        "{\n" +
        "    public static bool IsBalanced(string text)\n" +
        "    {\n" +
        "        var opened = new Stack<char>();\n" +
        "        foreach (char symbol in text)\n" +
        "        {\n" +
        "            if (symbol == '(' || symbol == '[')\n" +
        "            {\n" +
        "                opened.Push(symbol);\n" +
        "                continue;\n" +
        "            }\n" +
        "            if (symbol != ')' && symbol != ']')\n" +
        "                continue;\n" +
        "            if (opened.Count == 0)\n" +
        "                return false;\n" +
        "            char left = opened.Pop();\n" +
        "            if (symbol == ')' && left != '(')\n" +
        "                return false;\n" +
        "            if (symbol == ']' && left != '[')\n" +
        "                return false;\n" +
        "        }\n" +
        "        return opened.Count == 0;\n" +
        "    }\n" +
        "}\n\n",

        "using System.Collections.Generic;\n\n" +
        "public static class PrimeNumbers\n" +
        "{\n" +
        "    public static List<int> UpTo(int limit)\n" +
        "    {\n" +
        "        var primes = new List<int>();\n" +
        "        if (limit < 2) return primes;\n" +
        "        var composite = new bool[limit + 1];\n" +
        "        for (int number = 2; number <= limit; number++)\n" +
        "        {\n" +
        "            if (composite[number]) continue;\n" +
        "            primes.Add(number);\n" +
        "            if (number > limit / number) continue;\n" +
        "            for (int multiple = number * number;\n" +
        "                 multiple <= limit;\n" +
        "                 multiple += number)\n" +
        "            {\n" +
        "                composite[multiple] = true;\n" +
        "            }\n" +
        "        }\n" +
        "        return primes;\n" +
        "    }\n" +
        "}\n\n",

        "using System;\n\n" +
        "public static class PalindromeTask\n" +
        "{\n" +
        "    public static bool Check(string input)\n" +
        "    {\n" +
        "        if (input == null)\n" +
        "            throw new ArgumentNullException(nameof(input));\n" +
        "        int left = 0;\n" +
        "        int right = input.Length - 1;\n" +
        "        while (left < right)\n" +
        "        {\n" +
        "            if (!char.IsLetterOrDigit(input[left]))\n" +
        "            {\n" +
        "                left++;\n" +
        "                continue;\n" +
        "            }\n" +
        "            if (!char.IsLetterOrDigit(input[right]))\n" +
        "            {\n" +
        "                right--;\n" +
        "                continue;\n" +
        "            }\n" +
        "            if (char.ToLowerInvariant(input[left]) !=\n" +
        "                char.ToLowerInvariant(input[right]))\n" +
        "                return false;\n" +
        "            left++;\n" +
        "            right--;\n" +
        "        }\n" +
        "        return true;\n" +
        "    }\n" +
        "}\n\n",

        "using System.Collections.Generic;\n\n" +
        "public static class ShortestRoute\n" +
        "{\n" +
        "    public static int Distance(\n" +
        "        List<int>[] roads, int start, int finish)\n" +
        "    {\n" +
        "        var distance = new int[roads.Length];\n" +
        "        for (int i = 0; i < distance.Length; i++)\n" +
        "            distance[i] = -1;\n" +
        "        var queue = new Queue<int>();\n" +
        "        queue.Enqueue(start);\n" +
        "        distance[start] = 0;\n" +
        "        while (queue.Count > 0)\n" +
        "        {\n" +
        "            int node = queue.Dequeue();\n" +
        "            if (node == finish)\n" +
        "                return distance[node];\n" +
        "            foreach (int next in roads[node])\n" +
        "            {\n" +
        "                if (distance[next] >= 0) continue;\n" +
        "                distance[next] = distance[node] + 1;\n" +
        "                queue.Enqueue(next);\n" +
        "            }\n" +
        "        }\n" +
        "        return -1;\n" +
        "    }\n" +
        "}\n\n",

        "using System;\n" +
        "using System.Collections.Generic;\n\n" +
        "public static class WordFrequency\n" +
        "{\n" +
        "    public static Dictionary<string, int> Count(\n" +
        "        string text)\n" +
        "    {\n" +
        "        var result = new Dictionary<string, int>(\n" +
        "            StringComparer.OrdinalIgnoreCase);\n" +
        "        var word = new System.Text.StringBuilder();\n" +
        "        foreach (char symbol in text)\n" +
        "        {\n" +
        "            if (char.IsLetter(symbol))\n" +
        "            {\n" +
        "                word.Append(symbol);\n" +
        "                continue;\n" +
        "            }\n" +
        "            AddWord(word, result);\n" +
        "        }\n" +
        "        AddWord(word, result);\n" +
        "        return result;\n" +
        "    }\n\n" +
        "    private static void AddWord(\n" +
        "        System.Text.StringBuilder word,\n" +
        "        Dictionary<string, int> result)\n" +
        "    {\n" +
        "        if (word.Length == 0) return;\n" +
        "        string key = word.ToString();\n" +
        "        result.TryGetValue(key, out int count);\n" +
        "        result[key] = count + 1;\n" +
        "        word.Clear();\n" +
        "    }\n" +
        "}\n\n"
    };

    private TextMeshProUGUI codeLabel;
    private TextMeshProUGUI taskLabel;
    private TextMeshProUGUI warningLabel;
    private TextMeshProUGUI aiLabel;
    private TextMeshProUGUI suspicionLabel;
    private Image suspicionFill;
    private Image warningIcon;
    private float warningPhase;
    private bool writingHeld;
    private bool aiEnabled;
    private float characterProgress;
    private int visibleCharacters;
    private int blockNumber;
    private int programIndex = -1;
    private string currentProgram;
    private GameManager taskManager;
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
    public int CompletedTasks => blockNumber;
    public int TaskNight { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            enabled = false;
            return;
        }
        Instance = this;
        SelectNextProgram();
        if (uiFont == null)
            uiFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/HomeVideo-Regular SDF");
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
        GameManager manager = GameManager.Instance;
        if (manager != null && manager.State == GameState.Playing
            && (taskManager != manager || TaskNight != manager.NightNumber))
            ResetForNight(manager);

        if (manager != null && manager.State != GameState.Playing)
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

    public void ResetForNight(GameManager manager)
    {
        taskManager = manager;
        TaskNight = manager.NightNumber;
        blockNumber = 0;
        visibleCharacters = 0;
        programIndex = -1;
        SelectNextProgram();
        characterProgress = 0f;
        writtenCode = "";
        writingHeld = false;
        aiEnabled = false;
        inactiveSeconds = 0f;
        Suspicion = 0f;
        warningPhase = 0f;
        helpProgress = 0f;
        helpRequested = 0;
        helpRepetitions = 0;
        if (codeLabel != null)
            codeLabel.text = "";
        if (warningLabel != null)
            warningLabel.gameObject.SetActive(false);
        if (aiLabel != null)
            aiLabel.text = "ИИ: ВЫКЛ";
        UpdateTaskDisplay();
        UpdateSuspicionDisplay();
    }

    private void UpdateTaskDisplay()
    {
        if (taskLabel == null)
            return;

        int target = taskManager != null ? taskManager.TaskTarget : 5;
        taskLabel.text = blockNumber >= target
            ? $"ЗАДАНИЯ: {blockNumber}/{target}  |  ДОСРОЧНОЕ ЗАВЕРШЕНИЕ ПОСЛЕ 3 AM"
            : $"ЗАДАНИЯ: {blockNumber}/{target}  |  ПРОГРАММА: {visibleCharacters * 100 / currentProgram.Length}%";
    }

    private void UpdateSuspicionDisplay()
    {
        if (suspicionFill != null)
        {
            ((RectTransform)suspicionFill.transform).anchorMax = new Vector2(Suspicion / 100f, 1f);
            suspicionFill.color = Color.Lerp(new Color(0.25f, 0.8f, 0.35f), Color.red, Suspicion / 100f);
            suspicionLabel.text = $"ПОДОЗРЕНИЕ: {Mathf.CeilToInt(Suspicion)}%";
        }

        if (warningIcon == null)
            return;

        bool laptopOpen = laptopScreen != null && laptopScreen.activeInHierarchy;
        if (Suspicion <= 70f)
        {
            warningPhase = 0f;
            warningIcon.enabled = false;
            return;
        }

        if (IsFullySuspicious)
        {
            warningIcon.enabled = !laptopOpen;
            return;
        }

        float progress = Mathf.InverseLerp(70f, 100f, Suspicion);
        float period = Mathf.Lerp(1.2f, 0.16f, progress);
        warningPhase = (warningPhase + Time.deltaTime / period) % 1f;
        warningIcon.enabled = !laptopOpen
            && warningPhase < Mathf.Lerp(0.45f, 0.9f, progress);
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

    private void SelectNextProgram()
    {
        int next = Random.Range(0, Programs.Length);
        if (next == programIndex)
            next = (next + Random.Range(1, Programs.Length)) % Programs.Length;
        programIndex = next;
        currentProgram = Programs[next];
    }

    private void DrawCharacters(int count)
    {
        if (count <= 0 || codeLabel == null)
            return;

        int target = taskManager != null ? taskManager.TaskTarget : 5;
        while (count > 0 && blockNumber < target)
        {
            int available = currentProgram.Length - visibleCharacters;
            int take = Mathf.Min(count, available);
            writtenCode += currentProgram.Substring(visibleCharacters, take);
            visibleCharacters += take;
            count -= take;
            if (visibleCharacters == currentProgram.Length)
            {
                visibleCharacters = 0;
                blockNumber++;
                if (blockNumber < target)
                {
                    writtenCode += $"// task {blockNumber + 1}\n";
                    SelectNextProgram();
                }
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
        UpdateTaskDisplay();
    }

    private void BuildInterface()
    {
        RectTransform root = laptopScreen.transform as RectTransform;
        warningLabel = Label("TooLate", root, new Vector2(90f, -120f),
            new Vector2(1600f, 50f), 40f, "СЛИШКОМ ПОЗДНО...");
        warningLabel.color = Color.red;
        warningLabel.gameObject.SetActive(false);

        taskLabel = Label("TaskProgress", root, new Vector2(90f, -195f),
            new Vector2(1700f, 50f), 30f, "");
        UpdateTaskDisplay();

        codeLabel = Label("WrittenCode", root, new Vector2(90f, -270f),
            new Vector2(1700f, 500f), 28f, "");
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

        if (warningSprite != null)
        {
            warningIcon = Panel("SuspicionWarning", transform, new Vector2(40f, 40f),
                new Vector2(96f, 96f), Color.white);
            warningIcon.sprite = warningSprite;
            warningIcon.preserveAspect = true;
            warningIcon.enabled = false;
        }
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
            bool topAligned = name == "WrittenCode" || name == "TooLate" || name == "TaskProgress";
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
