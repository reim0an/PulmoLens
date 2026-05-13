using System.Collections;
using UnityEngine;

public class ViewerTutorialController : MonoBehaviour
{
    [Header("UI State")]
    public ViewerUIStateController uiStateController;

    [Header("Modal")]
    public GameObject tutorialModal;
    public CanvasGroup tutorialCanvasGroup;

    [Header("Fade Settings")]
    public float fadeDuration = 0.2f;

    private bool isOpen = false;
    private bool isAnimating = false;

    private void Start()
    {
        if (tutorialModal != null)
            tutorialModal.SetActive(false);

        if (tutorialCanvasGroup != null)
        {
            tutorialCanvasGroup.alpha = 0f;
            tutorialCanvasGroup.interactable = false;
            tutorialCanvasGroup.blocksRaycasts = false;
        }
    }

    public void OpenTutorial()
    {
        if (isAnimating || isOpen) return;

        if (tutorialModal != null)
            tutorialModal.SetActive(true);

        if (uiStateController != null)
            uiStateController.RegisterModalOpen();

        isOpen = true;
        StartCoroutine(FadeCanvasGroup(0f, 1f, true));
    }

    public void CloseTutorial()
    {
        if (isAnimating || !isOpen) return;

        StartCoroutine(FadeOutAndHide());
    }

    public bool IsTutorialOpen()
    {
        return isOpen || isAnimating;
    }

    private IEnumerator FadeOutAndHide()
    {
        yield return StartCoroutine(FadeCanvasGroup(1f, 0f, false));

        if (tutorialModal != null)
            tutorialModal.SetActive(false);

        if (uiStateController != null)
            uiStateController.RegisterModalClose();

        isOpen = false;
    }

    private IEnumerator FadeCanvasGroup(float startAlpha, float endAlpha, bool enableInteractionAtEnd)
    {
        if (tutorialCanvasGroup == null)
            yield break;

        isAnimating = true;

        tutorialCanvasGroup.alpha = startAlpha;

        if (startAlpha < endAlpha)
        {
            tutorialCanvasGroup.interactable = false;
            tutorialCanvasGroup.blocksRaycasts = true;
        }

        float timer = 0f;

        while (timer < fadeDuration)
        {
            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / fadeDuration);
            tutorialCanvasGroup.alpha = Mathf.Lerp(startAlpha, endAlpha, t);
            yield return null;
        }

        tutorialCanvasGroup.alpha = endAlpha;
        tutorialCanvasGroup.interactable = enableInteractionAtEnd;
        tutorialCanvasGroup.blocksRaycasts = enableInteractionAtEnd;

        if (!enableInteractionAtEnd)
        {
            tutorialCanvasGroup.interactable = false;
            tutorialCanvasGroup.blocksRaycasts = false;
        }

        isAnimating = false;
    }
}