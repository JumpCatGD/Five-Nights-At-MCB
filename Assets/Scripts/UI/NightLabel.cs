using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// Надпись NIGHT на экране офиса. Берёт номер текущей ночи, а не зашитую единицу.
public class NightLabel : MonoBehaviour
{
    TMP_Text label;
    TMP_Text clock;
    GameObject laptopScreen;
    bool clockInLaptop;
    float clockOfficeX;
    GameManager subscribed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "MainGame")
            return;

        if (Object.FindAnyObjectByType<NightLabel>() != null)
            return;

        var host = new GameObject("NightLabel");
        host.AddComponent<NightLabel>();
    }

    void Update()
    {
        if (label == null)
            FindLabel();

        Subscribe();
        Refresh();
        RefreshClock();
    }

    void FindLabel()
    {
        TMP_Text[] texts = FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < texts.Length; i++)
        {
            TMP_Text text = texts[i];
            if (text != null && text.text != null && text.text.StartsWith("NIGHT"))
            {
                label = text;
                CreateClock();
                return;
            }
        }
    }

    void CreateClock()
    {
        var clockObject = new GameObject("NightClock",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        clockObject.transform.SetParent(label.transform.parent, false);
        clock = clockObject.GetComponent<TextMeshProUGUI>();
        clock.font = label.font;
        clock.fontSize = label.fontSize;
        clock.color = Color.white;
        clock.alignment = TextAlignmentOptions.TopLeft;
        clock.raycastTarget = false;
        clock.text = "12 AM";

        clockOfficeX = label.rectTransform.anchoredPosition.x
            + label.GetPreferredValues("NIGHT 6").x + 16f;
        RectTransform rect = clock.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(clockOfficeX, label.rectTransform.anchoredPosition.y);
        rect.sizeDelta = new Vector2(220f, 60f);

        Transform laptop = label.transform.parent.Find("LaptopScreen");
        laptopScreen = laptop != null ? laptop.gameObject : null;
    }

    void RefreshClock()
    {
        if (clock == null)
            return;

        bool laptopOpen = laptopScreen != null && laptopScreen.activeInHierarchy;
        if (label.gameObject.activeSelf != !laptopOpen)
            label.gameObject.SetActive(!laptopOpen);
        if (clockInLaptop != laptopOpen)
        {
            clockInLaptop = laptopOpen;
            RectTransform rect = clock.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(laptopOpen ? 1f : 0f, 1f);
            rect.pivot = new Vector2(laptopOpen ? 1f : 0f, 1f);
            rect.anchoredPosition = laptopOpen
                ? new Vector2(-205f, -13f)
                : new Vector2(clockOfficeX, label.rectTransform.anchoredPosition.y);
            rect.sizeDelta = laptopOpen
                ? new Vector2(250f, 40f)
                : new Vector2(220f, 60f);
            clock.fontSize = laptopOpen ? 32f : label.fontSize;
            clock.alignment = laptopOpen
                ? TextAlignmentOptions.TopRight
                : TextAlignmentOptions.TopLeft;
        }

        GameManager manager = GameManager.Instance;
        int hour = manager != null ? manager.CurrentHour : 0;
        string time = $"{(hour == 0 ? 12 : hour)} AM";
        if (clock.text != time)
            clock.text = time;
    }

    void Subscribe()
    {
        GameManager manager = GameManager.Instance;
        if (manager == subscribed)
            return;

        if (subscribed != null)
            subscribed.NightStarted -= OnNight;
        subscribed = manager;
        if (subscribed != null)
            subscribed.NightStarted += OnNight;
    }

    void OnNight(int night)
    {
        Refresh();
    }

    void Refresh()
    {
        if (label == null)
            return;

        int night = PlayerPrefs.GetInt("CurrentNight", 1);
        if (GameManager.Instance != null && GameManager.Instance.NightNumber > 0)
            night = GameManager.Instance.NightNumber;

        string next = "NIGHT " + Mathf.Max(1, night);
        if (label.text != next)
            label.text = next;
    }

    void OnDestroy()
    {
        if (subscribed != null)
            subscribed.NightStarted -= OnNight;
    }
}
