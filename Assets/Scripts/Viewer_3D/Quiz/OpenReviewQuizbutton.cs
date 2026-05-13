using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneNavigation : MonoBehaviour
{
    [Header("Scene Names")]
    [SerializeField] private string reviewQuizScene = "ReviewQuiz";
    [SerializeField] private string viewerScene = "Viewer_Asthma";

    [Header("Viewer Mode Reference")]
    [SerializeField] private ViewerModeController viewerModeController;

    public void OpenReviewQuiz()
    {
        ViewerSceneReturnState.ReturnToDiseasedMode =
            viewerModeController != null && viewerModeController.IsDiseasedMode();

        SceneManager.LoadScene(reviewQuizScene);
    }

    public void BackToViewer()
    {
        SceneManager.LoadScene(viewerScene);
    }
}