using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuUI : MonoBehaviour
{
    public string gameSceneName = "MainGame";
    public Button continueButton;
    private AudioSource musicSource;
    private GameObject settingsPanel;
    private Slider musicSlider;
    private Slider effectsSlider;
    private TMP_Text musicValue;
    private TMP_Text effectsValue;
    private TMP_FontAsset menuFont;

    private void Awake()
    {
        musicSource = GetComponent<AudioSource>();
        if (musicSource != null)
            musicSource.volume = 0.55f * AudioLevels.Music;
        menuFont = continueButton != null
            ? continueButton.GetComponentInChildren<TextMeshProUGUI>()?.font
            : null;
        BuildSettingsPanel();
    }

    private void Start()
    {
        int savedNight = PlayerPrefs.GetInt("CurrentNight", 1);
        bool canContinue = savedNight > 1;

        if (continueButton != null)
        {
            continueButton.interactable = canContinue;

            TextMeshProUGUI buttonText = continueButton.GetComponentInChildren<TextMeshProUGUI>();
            if (buttonText != null)
            {
                buttonText.color = canContinue ? Color.white : Color.gray;
            }
        }
    }

    public void OpenSettings()
    {
        if (settingsPanel == null)
            return;
        musicSlider.SetValueWithoutNotify(AudioLevels.Music);
        effectsSlider.SetValueWithoutNotify(AudioLevels.Effects);
        musicValue.text = $"{Mathf.RoundToInt(AudioLevels.Music * 100f)}%";
        effectsValue.text = $"{Mathf.RoundToInt(AudioLevels.Effects * 100f)}%";
        settingsPanel.SetActive(true);
    }

    private void BuildSettingsPanel()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null)
            return;

        var backdrop = new GameObject("AudioSettings", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        backdrop.transform.SetParent(canvas.transform, false);
        RectTransform backdropRect = (RectTransform)backdrop.transform;
        backdropRect.anchorMin = Vector2.zero;
        backdropRect.anchorMax = Vector2.one;
        backdropRect.offsetMin = backdropRect.offsetMax = Vector2.zero;
        backdrop.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.85f);
        settingsPanel = backdrop;

        Image card = MakeImage("SettingsCard", backdropRect, Vector2.zero,
            new Vector2(800f, 530f), new Color(0.12f, 0.12f, 0.17f, 1f));
        RectTransform cardRect = card.rectTransform;
        MakeText("Title", cardRect, new Vector2(0f, 200f),
            new Vector2(700f, 65f), "AUDIO SETTINGS", 46f);

        MakeText("Music", cardRect, new Vector2(-275f, 80f),
            new Vector2(200f, 50f), "MUSIC", 35f);
        musicSlider = MakeSlider("MusicVolume", cardRect, new Vector2(30f, 80f));
        musicValue = MakeText("MusicValue", cardRect, new Vector2(330f, 80f),
            new Vector2(95f, 50f), "", 32f);
        musicSlider.onValueChanged.AddListener(value =>
        {
            AudioLevels.SetMusic(value);
            musicValue.text = $"{Mathf.RoundToInt(value * 100f)}%";
            if (musicSource != null)
                musicSource.volume = 0.55f * value;
        });

        MakeText("Effects", cardRect, new Vector2(-275f, -65f),
            new Vector2(200f, 50f), "EFFECTS", 35f);
        effectsSlider = MakeSlider("EffectsVolume", cardRect, new Vector2(30f, -65f));
        effectsValue = MakeText("EffectsValue", cardRect, new Vector2(330f, -65f),
            new Vector2(95f, 50f), "", 32f);
        effectsSlider.onValueChanged.AddListener(value =>
        {
            AudioLevels.SetEffects(value);
            effectsValue.text = $"{Mathf.RoundToInt(value * 100f)}%";
        });

        Image closeImage = MakeImage("CloseSettings", cardRect, new Vector2(0f, -200f),
            new Vector2(230f, 60f), new Color(0.27f, 0.27f, 0.34f));
        Button close = closeImage.gameObject.AddComponent<Button>();
        close.targetGraphic = closeImage;
        close.onClick.AddListener(() => settingsPanel.SetActive(false));
        MakeText("Text", closeImage.rectTransform, Vector2.zero,
            closeImage.rectTransform.sizeDelta, "BACK", 34f);
        settingsPanel.SetActive(false);
    }

    private Slider MakeSlider(string name, RectTransform parent, Vector2 position)
    {
        Image track = MakeImage(name, parent, position, new Vector2(420f, 34f),
            new Color(0.22f, 0.22f, 0.28f));
        var slider = track.gameObject.AddComponent<Slider>();
        slider.targetGraphic = track;
        Image fill = MakeImage("Fill", track.rectTransform, Vector2.zero,
            Vector2.zero, new Color(0.75f, 0.75f, 0.95f));
        fill.raycastTarget = false;
        RectTransform fillRect = fill.rectTransform;
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = fillRect.offsetMax = Vector2.zero;
        slider.fillRect = fillRect;
        return slider;
    }

    private static Image MakeImage(string name, RectTransform parent, Vector2 position,
        Vector2 size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Image image = go.GetComponent<Image>();
        image.color = color;
        return image;
    }

    private TMP_Text MakeText(string name, RectTransform parent, Vector2 position,
        Vector2 size, string text, float fontSize)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        var label = go.GetComponent<TextMeshProUGUI>();
        if (menuFont != null)
            label.font = menuFont;
        label.text = text;
        label.fontSize = fontSize;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        return label;
    }

    public void StartNewGame()
    {
        PlayerPrefs.SetInt("CurrentNight", 1);
        PlayerPrefs.Save();
        SceneManager.LoadScene("NightIntro");
    }

    public void ContinueGame()
    {
        SceneManager.LoadScene("NightIntro");
    }

    public void ExitGame()
    {
        Application.Quit();
        Debug.Log("Выход из игры");
    }
}
