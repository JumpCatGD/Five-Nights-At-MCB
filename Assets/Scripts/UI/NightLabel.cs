using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// Надпись NIGHT на экране офиса. Берёт номер текущей ночи, а не зашитую единицу.
public class NightLabel : MonoBehaviour
{
    TMP_Text label;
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
                return;
            }
        }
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
