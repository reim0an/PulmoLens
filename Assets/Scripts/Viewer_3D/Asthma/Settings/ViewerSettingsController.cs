using System.Collections;
using UnityEngine;

public class ViewerSettingsController : MonoBehaviour
{
    [Header("UI State")]
    public ViewerUIStateController uiStateController;

    [Header("Modal")]
    public GameObject settingsModal;
    public CanvasGroup settingsCanvasGroup;

    [Header("Camera")]
    public Camera targetCamera;

    [Header("Highlight Objects")]
    public GameObject blackHighlight;
    public GameObject darkRedHighlight;
    public GameObject darkGrayHighlight;

    [Header("Fade Settings")]
    public float fadeDuration = 0.2f;

    private bool isModalOpen = false;
    private bool isAnimating = false;

    private Color colorBlack = HexToColor("#000000");
    private Color colorDarkRed = HexToColor("#180000");
    private Color colorDarkGray = HexToColor("#717171");

    private void Start()
    {
        if (settingsModal != null)
            settingsModal.SetActive(false);

        if (settingsCanvasGroup != null)
        {
            settingsCanvasGroup.alpha = 0f;
            settingsCanvasGroup.interactable = false;
            settingsCanvasGroup.blocksRaycasts = false;
        }

        ApplyBackground(colorDarkRed);
        SetHighlight(darkRedHighlight);
    }

    public void OpenSettings()
    {
        if (isAnimating || isModalOpen) return;

        if (settingsModal != null)
            settingsModal.SetActive(true);

        if (uiStateController != null)
            uiStateController.RegisterModalOpen();

        isModalOpen = true;
        StartCoroutine(FadeCanvasGroup(0f, 1f, true));
    }

    public void CloseSettings()
    {
        if (isAnimating || !isModalOpen) return;

        StartCoroutine(FadeOutAndHide());
    }

    public bool IsModalOpen()
    {
        return isModalOpen || isAnimating;
    }

    public void SelectBlack()
    {
        ApplyBackground(colorBlack);
        SetHighlight(blackHighlight);
    }

    public void SelectDarkRed()
    {
        ApplyBackground(colorDarkRed);
        SetHighlight(darkRedHighlight);
    }

    public void SelectDarkGray()
    {
        ApplyBackground(colorDarkGray);
        SetHighlight(darkGrayHighlight);
    }

    private void ApplyBackground(Color color)
    {
        if (targetCamera != null)
            targetCamera.backgroundColor = color;
    }

    private void SetHighlight(GameObject activeHighlight)
    {
        if (blackHighlight != null) blackHighlight.SetActive(false);
        if (darkRedHighlight != null) darkRedHighlight.SetActive(false);
        if (darkGrayHighlight != null) darkGrayHighlight.SetActive(false);

        if (activeHighlight != null)
            activeHighlight.SetActive(true);
    }

    private IEnumerator FadeOutAndHide()
    {
        yield return StartCoroutine(FadeCanvasGroup(1f, 0f, false));

        if (settingsModal != null)
            settingsModal.SetActive(false);

        if (uiStateController != null)
            uiStateController.RegisterModalClose();

        isModalOpen = false;
    }

    private IEnumerator FadeCanvasGroup(float startAlpha, float endAlpha, bool enableInteractionAtEnd)
    {
        if (settingsCanvasGroup == null)
            yield break;

        isAnimating = true;

        settingsCanvasGroup.alpha = startAlpha;

        if (startAlpha < endAlpha)
        {
            settingsCanvasGroup.interactable = false;
            settingsCanvasGroup.blocksRaycasts = true;
        }

        float timer = 0f;

        while (timer < fadeDuration)
        {
            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / fadeDuration);
            settingsCanvasGroup.alpha = Mathf.Lerp(startAlpha, endAlpha, t);
            yield return null;
        }

        settingsCanvasGroup.alpha = endAlpha;
        settingsCanvasGroup.interactable = enableInteractionAtEnd;
        settingsCanvasGroup.blocksRaycasts = enableInteractionAtEnd;

        if (!enableInteractionAtEnd)
        {
            settingsCanvasGroup.interactable = false;
            settingsCanvasGroup.blocksRaycasts = false;
        }

        isAnimating = false;
    }

    private static Color HexToColor(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out Color color);
        return color;
    }
}