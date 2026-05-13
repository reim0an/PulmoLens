using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SplashScreenController : MonoBehaviour
{
    [Header("Logo Fade Settings")]
    public CanvasGroup logoCanvasGroup;

    [Header("Timing")]
    public float fadeInDuration = 1.5f;
    public float stayDuration = 1.0f;

    [Header("Next Scene")]
    public string nextSceneName = "HomeScreen";

    private void Start()
    {
        if (logoCanvasGroup == null)
        {
            Debug.LogError("Logo CanvasGroup is not assigned in the Inspector.");
            return;
        }

        logoCanvasGroup.alpha = 0f;
        StartCoroutine(PlaySplashSequence());
    }

    private IEnumerator PlaySplashSequence()
    {
        float timer = 0f;

        while (timer < fadeInDuration)
        {
            timer += Time.deltaTime;
            float t = timer / fadeInDuration;
            logoCanvasGroup.alpha = Mathf.Lerp(0f, 1f, t);
            yield return null;
        }

        logoCanvasGroup.alpha = 1f;

        yield return new WaitForSeconds(stayDuration);

        SceneManager.LoadScene(nextSceneName);
    }
}