using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

public class WinScreenUI : MonoBehaviour
{
    public VideoPlayer videoPlayer;
    public string nextSceneName = "MainMenu";
    public int maxNights = 6;

    bool saved;
    bool leaving;
    int finishedNight = 1;
    float fallbackTimer = 8f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "WinScreen")
            return;

        if (Object.FindAnyObjectByType<WinScreenUI>() != null)
            return;

        var host = new GameObject("WinScreenUI");
        host.AddComponent<WinScreenUI>();
    }

    private void Start()
    {
        SaveNextNightProgress();

        if (videoPlayer == null)
            videoPlayer = FindAnyObjectByType<VideoPlayer>();

        if (videoPlayer != null)
            videoPlayer.loopPointReached += OnVideoFinished;
        else
            fallbackTimer = 4f;
    }

    private void Update()
    {
        bool skip = Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame
            || Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        if (skip)
            Leave();

        if (videoPlayer != null && videoPlayer.isPlaying)
            return;

        fallbackTimer -= Time.unscaledDeltaTime;
        if (fallbackTimer <= 0f)
            Leave();
    }

    private void SaveNextNightProgress()
    {
        if (saved)
            return;

        saved = true;
        finishedNight = PlayerPrefs.GetInt("CurrentNight", 1);
        if (finishedNight < maxNights)
        {
            PlayerPrefs.SetInt("CurrentNight", finishedNight + 1);
            PlayerPrefs.Save();
        }
    }

    private void OnVideoFinished(VideoPlayer vp)
    {
        Leave();
    }

    void Leave()
    {
        if (leaving)
            return;

        leaving = true;
        if (finishedNight < maxNights)
            SceneManager.LoadScene("NightIntro");
        else
            SceneManager.LoadScene(nextSceneName);
    }

    private void OnDestroy()
    {
        if (videoPlayer != null)
            videoPlayer.loopPointReached -= OnVideoFinished;
    }
}
