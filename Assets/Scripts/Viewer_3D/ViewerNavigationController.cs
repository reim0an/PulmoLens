using UnityEngine;
using UnityEngine.SceneManagement;

public class ViewerNavigationController : MonoBehaviour
{
    [Header("Scene Names")]
    public string librarySceneName = "Library";
    public string homeSceneName = "HomeScreen";

    public void GoToLibrary()
    {
        SceneManager.LoadScene(librarySceneName);
    }

    public void GoToHome()
    {
        SceneManager.LoadScene(homeSceneName);
    }
}