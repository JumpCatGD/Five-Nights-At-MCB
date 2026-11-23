using UnityEngine;
using UnityEngine.Video;
using UnityEngine.SceneManagement;

public class WinScreenUI : MonoBehaviour
{
    public VideoPlayer videoPlayer;
    public string nextSceneName = "MainMenu";
    public int maxNights = 5;

    private void Start()
    {
        SaveNextNightProgress();

        if (videoPlayer != null)
        {
            videoPlayer.loopPointReached += OnVideoFinished;
        }
    }

    private void SaveNextNightProgress()
    {
        int currentNight = PlayerPrefs.GetInt("CurrentNight", 1);

        if (currentNight < maxNights)
        {
            PlayerPrefs.SetInt("CurrentNight", currentNight + 1);
            PlayerPrefs.Save();
        }
    }

    private void OnVideoFinished(VideoPlayer vp)
    {
        SceneManager.LoadScene(nextSceneName);
    }

    private void OnDestroy()
    {
        if (videoPlayer != null)
        {
            videoPlayer.loopPointReached -= OnVideoFinished;
        }
    }
}
