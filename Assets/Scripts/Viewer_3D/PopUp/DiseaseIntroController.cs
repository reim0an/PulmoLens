using UnityEngine;
using System.Collections;
using TMPro;

public class DiseaseIntroController : MonoBehaviour
{
    [Header("References")]
    public RectTransform diseaseText;
    public GameObject panelBG;
    public TMP_Text diseaseTextTMP;

    [Header("Disease Name")]
    public string diseaseName = "";

    [Header("Animation")]
    public float stayDuration = 2f;
    public float moveDuration = 0.5f;

    [Header("Disease Text Color (HEX)")]
    public string textHexColor = "#FFFFFF";

    Color textColor;

    [Header("Final State")]
    public Vector2 finalAnchoredPosition;
    public float introFontSize = 120f;
    public float finalFontSize = 30f;

    private Vector2 originalAnchoredPosition;
    private float originalFontSize;
    private Color originalColor;

    private Coroutine introRoutine;

    private void Awake()
    {
        if (diseaseText != null)
            originalAnchoredPosition = diseaseText.anchoredPosition;

        if (diseaseTextTMP != null)
        {
            originalFontSize = diseaseTextTMP.fontSize;
            originalColor = diseaseTextTMP.color;
        }

        ColorUtility.TryParseHtmlString(textHexColor, out textColor);
    }

    public void PlayIntro()
    {
        gameObject.SetActive(true);

        if (introRoutine != null)
            StopCoroutine(introRoutine);

        introRoutine = StartCoroutine(IntroRoutine());
    }

    private IEnumerator IntroRoutine()
    {
        if (diseaseText == null || diseaseTextTMP == null)
            yield break;

        diseaseText.gameObject.SetActive(true);
        diseaseText.SetAsLastSibling();

        diseaseText.anchoredPosition = originalAnchoredPosition;

        diseaseTextTMP.text = diseaseName;
        diseaseTextTMP.color = Color.white;
        diseaseTextTMP.alpha = 1f;

        diseaseTextTMP.color = textColor;
        diseaseTextTMP.faceColor = textColor;
        diseaseTextTMP.outlineColor = textColor;

        // ⭐ START SMALL (zoom start)
        diseaseTextTMP.fontSize = introFontSize * 0.2f;

        if (panelBG != null)
            panelBG.SetActive(true);

        // ⭐ ZOOM IN ANIMATION
        float zoomTime = 0.5f;
        float tZoom = 0f;

        while (tZoom < zoomTime)
        {
            tZoom += Time.deltaTime;
            float lerp = Mathf.SmoothStep(0f, 1f, tZoom / zoomTime);
            diseaseTextTMP.fontSize = Mathf.Lerp(introFontSize * 0.2f, introFontSize, lerp);
            yield return null;
        }

        diseaseTextTMP.fontSize = introFontSize;

        // ⭐ STAY SA CENTER
        yield return new WaitForSeconds(stayDuration);

        Vector2 startPos = diseaseText.anchoredPosition;
        float startFont = diseaseTextTMP.fontSize;

        float t = 0f;
        while (t < moveDuration)
        {
            t += Time.deltaTime;
            float lerp = Mathf.SmoothStep(0f, 1f, t / moveDuration);

            diseaseText.anchoredPosition = Vector2.Lerp(startPos, finalAnchoredPosition, lerp);
            diseaseTextTMP.fontSize = Mathf.Lerp(startFont, finalFontSize, lerp);

            yield return null;
        }

        diseaseTextTMP.color = textColor;
        diseaseTextTMP.faceColor = textColor;
        diseaseTextTMP.outlineColor = textColor;

        diseaseText.anchoredPosition = finalAnchoredPosition;
        diseaseTextTMP.fontSize = finalFontSize;

        if (panelBG != null)
            panelBG.SetActive(false);

        diseaseText.SetAsLastSibling();

        if (ViewerStagePopupManager.Instance != null)
            ViewerStagePopupManager.Instance.ShowStageInfo(1);
    }

    public void ResetIntro()
    {
        if (introRoutine != null)
            StopCoroutine(introRoutine);

        if (diseaseText != null)
        {
            diseaseText.anchoredPosition = originalAnchoredPosition;
            diseaseText.gameObject.SetActive(true);
        }

        if (diseaseTextTMP != null)
        {
            diseaseTextTMP.fontSize = originalFontSize;
            diseaseTextTMP.color = originalColor;
            diseaseTextTMP.alpha = 1f;
        }

        if (panelBG != null)
            panelBG.SetActive(true);

        gameObject.SetActive(false);
    }
}