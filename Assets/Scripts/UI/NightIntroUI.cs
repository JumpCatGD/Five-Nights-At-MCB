using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class NightIntroUI : MonoBehaviour
{
    public float duration = 4f;
    public string gameSceneName = "MainGame";
    public TMP_FontAsset menuFont;

    string label = "";
    bool leaving;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "NightIntro")
            return;

        if (Object.FindAnyObjectByType<NightIntroUI>() != null)
            return;

        var host = new GameObject("NightIntroUI");
        host.AddComponent<NightIntroUI>();
    }

    void Awake()
    {
        int night = Mathf.Max(1, PlayerPrefs.GetInt("CurrentNight", 1));
        label = "Night " + night + "\n12 AM";
        BuildTitle();
    }

    void Start()
    {
        StartCoroutine(WaitThenPlay());
    }

    IEnumerator WaitThenPlay()
    {
        yield return new WaitForSecondsRealtime(duration);
        if (leaving)
            yield break;

        leaving = true;
        SceneManager.LoadScene(gameSceneName);
    }

    void BuildTitle()
    {
        TMP_FontAsset font = menuFont;
        if (font == null)
            font = Resources.Load<TMP_FontAsset>("Fonts & Materials/HomeVideo-Regular SDF");
        if (font == null)
            font = Resources.Load<TMP_FontAsset>("HomeVideo-Regular SDF");

        var canvasObject = new GameObject("NightCard");
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        var scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var textObject = new GameObject("Title");
        textObject.transform.SetParent(canvasObject.transform, false);
        var text = textObject.AddComponent<TextMeshProUGUI>();
        text.text = label;
        text.fontSize = 100f;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.Center;
        text.lineSpacing = 20f;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        text.raycastTarget = false;
        if (font != null)
            text.font = font;

        RectTransform rect = text.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
