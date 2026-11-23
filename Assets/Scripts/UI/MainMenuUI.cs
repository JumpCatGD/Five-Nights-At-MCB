using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuUI : MonoBehaviour
{
    public string gameSceneName = "MainGame";
    public Button continueButton;

    private void Start()
    {
        int savedNight = PlayerPrefs.GetInt("CurrentNight", 1);

        if (continueButton != null)
        {
            continueButton.interactable = savedNight > 1;
        }
    }

    public void StartNewGame()
    {
        PlayerPrefs.SetInt("CurrentNight", 1);
        PlayerPrefs.Save();
        SceneManager.LoadScene(gameSceneName);
    }

    public void ContinueGame()
    {
        SceneManager.LoadScene(gameSceneName);
    }

    public void ExitGame()
    {
        Application.Quit();
        Debug.Log("Выход из игры");
    }
}
