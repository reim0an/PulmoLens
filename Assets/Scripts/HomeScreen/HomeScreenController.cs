using UnityEngine;
using UnityEngine.SceneManagement;

public class HomeScreenController : MonoBehaviour
{
    [Header("Scene Names")]
    public string librarySceneName = "Library";

    [Header("Tutorial")]
    public GameObject tutorialPanel;
    public TutorialPanelController tutorialController;

    public void OpenLibrary()
    {
        SceneManager.LoadScene(librarySceneName);
    }

    public void OpenTutorial()
    {
        if (tutorialPanel != null)
        {
            tutorialPanel.SetActive(true);
        }

        if (tutorialController != null)
        {
            tutorialController.OpenTutorial();
        }
        else
        {
            Debug.LogWarning("Tutorial Controller is not assigned in HomeScreenController.");
        }
    }

    public void OpenInfo()
    {
        Debug.Log("Info button clicked.");
    }

    public void OpenSettings()
    {
        Debug.Log("Settings button clicked.");
    }
}