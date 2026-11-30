using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class Night1Tutorial : MonoBehaviour
{
    private Canvas tutorialCanvas;
    private TMP_FontAsset uiFont;

    private GameObject panHint;
    private GameObject rightDoorHint;
    private GameObject laptopHint;
    private GameObject monitorsHint;
    private GameObject codingHint;
    private GameObject camerasHint;

    private Transform rightDoorTarget;
    private Transform laptopTarget;
    private Transform monitorsTarget;

    private GameObject officeObj;
    private GameObject laptopOpenObj;
    private GameObject cameraViewObj;
    private TMP_Text suspicionTextRef;

    private bool learnedPan;
    private bool learnedDoors;
    private bool learnedLaptop;
    private bool learnedMonitors;
    private bool learnedCoding;
    private bool learnedCameras;

    private float panTimer;
    private float doorTimer;
    private float laptopTimer;
    private float monitorsTimer;
    private float codingTimer;
    private float camerasTimer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void RegisterSceneHook()
    {
        SceneManager.sceneLoaded += (scene, mode) =>
        {
            if (scene.name != "MainGame")
                return;

            if (PlayerPrefs.GetInt("CurrentNight", 1) != 1)
                return;

            if (FindAnyObjectByType<Night1Tutorial>() == null)
            {
                var go = new GameObject("Night1Tutorial");
                go.AddComponent<Night1Tutorial>();
            }
        };
    }

    private void Start()
    {
        TMP_Text existingText = FindAnyObjectByType<TMP_Text>();
        if (existingText != null)
            uiFont = existingText.font;

        officeObj = GameObject.Find("main_office");
        GameObject laptopRoot = GameObject.Find("Laptop");
        if (laptopRoot != null)
        {
            Transform openTr = laptopRoot.transform.Find("laptop_open");
            if (openTr != null) laptopOpenObj = openTr.gameObject;
            laptopTarget = laptopRoot.transform;
        }

        GameObject tvClick = GameObject.Find("TVClick");
        if (tvClick != null) monitorsTarget = tvClick.transform;

        if (officeObj != null)
        {
            foreach (Transform child in officeObj.GetComponentsInChildren<Transform>(true))
            {
                if (child.GetComponent<DoorCoverSprite>() != null || child.name.ToLower().Contains("door"))
                {
                    rightDoorTarget = child;
                    break;
                }
            }
        }

        CreateCanvas();

        panHint = CreateBox("PanHint",
            "Двигай курсор к правому краю экрана, чтобы посмотреть на дверь",
            new Vector2(0f, -465f), new Vector2(680f, 65f));

        rightDoorHint = CreateBox("RightDoorHint",
            "Зажимай ЛКМ на двери, чтобы светить фонариком",
            Vector2.zero, new Vector2(320f, 75f));

        laptopHint = CreateBox("LaptopHint",
            "Нажми на ноутбук, чтобы писать код",
            Vector2.zero, new Vector2(340f, 65f));

        monitorsHint = CreateBox("MonitorsHint",
            "Нажми на мониторы, чтобы открыть камеры наблюдения",
            Vector2.zero, new Vector2(340f, 75f));

        codingHint = CreateBox("CodingHint",
            "«Удерживать: писать» — медленно и безопасно.\n«ИИ: ВЫКЛ / ВКЛ» — очень быстро, но шкала подозрения растёт быстрее. Если она заполнится — придёт преподаватель Г",
            new Vector2(-120f, 160f), new Vector2(820f, 115f));

        camerasHint = CreateBox("CamerasHint",
            "Переключай камеры на карте. Если преподаватель подошёл к двери — закрой камеры и отпугни его фонариком",
            new Vector2(-430f, -380f), new Vector2(620f, 95f));
    }

    private void Update()
    {
        if (cameraViewObj == null)
            cameraViewObj = GameObject.Find("CameraView");

        if (suspicionTextRef == null)
        {
            foreach (TMP_Text t in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t != null && t.text != null && t.text.Contains("ПОДОЗРЕНИЕ"))
                {
                    suspicionTextRef = t;
                    break;
                }
            }
        }

        bool inCameras = cameraViewObj != null && cameraViewObj.activeInHierarchy;
        bool inLaptop = (laptopOpenObj != null && laptopOpenObj.activeInHierarchy) ||
                        (suspicionTextRef != null && suspicionTextRef.gameObject.activeInHierarchy);

        SpriteRenderer officeSr = officeObj != null ? officeObj.GetComponent<SpriteRenderer>() : null;
        bool inOffice = officeSr != null && officeSr.enabled && !inCameras && !inLaptop;

        // 1. Обзор офиса (внизу экрана)
        if (inOffice && !learnedPan)
        {
            panTimer += Time.deltaTime;
            if ((Camera.main != null && Camera.main.transform.position.x > 0.8f) || panTimer > 10f)
                learnedPan = true;
        }
        panHint.SetActive(inOffice && !learnedPan);

        // 2. Правая дверь (двигается вместе с дверью)
        if (inOffice && !learnedDoors && rightDoorHint != null && rightDoorHint.activeSelf)
        {
            doorTimer += Time.deltaTime;
            if (doorTimer > 10f || (Mouse.current != null && Mouse.current.leftButton.isPressed))
                learnedDoors = true;
        }
        UpdateWorldHint(rightDoorHint, rightDoorTarget, new Vector3(-1.3f, 0.8f, 0f), inOffice && !learnedDoors);

        // 3. Ноутбук в офисе (двигается вместе с ноутбуком)
        if (inLaptop) learnedLaptop = true;
        if (inOffice && !learnedLaptop && laptopHint != null && laptopHint.activeSelf)
        {
            laptopTimer += Time.deltaTime;
            if (laptopTimer > 10f) learnedLaptop = true;
        }
        UpdateWorldHint(laptopHint, laptopTarget, new Vector3(0f, 1.1f, 0f), inOffice && !learnedLaptop);

        // 4. Мониторы камер в офисе (двигаются вместе с мониторами)
        if (inCameras) learnedMonitors = true;
        if (inOffice && !learnedMonitors && monitorsHint != null && monitorsHint.activeSelf)
        {
            monitorsTimer += Time.deltaTime;
            if (monitorsTimer > 10f) learnedMonitors = true;
        }
        UpdateWorldHint(monitorsHint, monitorsTarget, new Vector3(0f, 1.5f, 0f), inOffice && !learnedMonitors);

        // 5. Подсказка внутри ноутбука
        if (inLaptop && !learnedCoding)
        {
            codingTimer += Time.deltaTime;
            if (codingTimer > 15f) learnedCoding = true;
        }
        codingHint.SetActive(inLaptop && !learnedCoding);

        // 6. Подсказка внутри камер
        if (inCameras && !learnedCameras)
        {
            camerasTimer += Time.deltaTime;
            if (camerasTimer > 15f) learnedCameras = true;
        }
        camerasHint.SetActive(inCameras && !learnedCameras);
    }

    private void UpdateWorldHint(GameObject hint, Transform target, Vector3 offset, bool visible)
    {
        if (hint == null) return;
        if (!visible || target == null || Camera.main == null)
        {
            hint.SetActive(false);
            return;
        }

        Vector3 screenPos = Camera.main.WorldToScreenPoint(target.position + offset);
        bool onScreen = screenPos.z > 0 && screenPos.x > -150f && screenPos.x < Screen.width + 150f;
        hint.SetActive(onScreen);
        if (onScreen)
            hint.transform.position = screenPos;
    }

    private void CreateCanvas()
    {
        var canvasGo = new GameObject("TutorialCanvas", typeof(Canvas), typeof(CanvasScaler));
        canvasGo.transform.SetParent(transform, false);
        tutorialCanvas = canvasGo.GetComponent<Canvas>();
        tutorialCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        tutorialCanvas.sortingOrder = 150;

        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
    }

    private GameObject CreateBox(string name, string message, Vector2 anchoredPos, Vector2 size)
    {
        var box = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        box.transform.SetParent(tutorialCanvas.transform, false);

        RectTransform rect = box.GetComponent<RectTransform>();
        rect.sizeDelta = size;
        rect.anchoredPosition = anchoredPos;

        Image bg = box.GetComponent<Image>();
        bg.color = new Color(0.06f, 0.06f, 0.1f, 0.88f);
        bg.raycastTarget = false;

        var textGo = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textGo.transform.SetParent(box.transform, false);

        RectTransform textRect = textGo.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(14f, 8f);
        textRect.offsetMax = new Vector2(-14f, -8f);

        TextMeshProUGUI tmp = textGo.GetComponent<TextMeshProUGUI>();
        if (uiFont != null) tmp.font = uiFont;
        tmp.text = message;
        tmp.fontSize = 22f;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;

        return box;
    }
}