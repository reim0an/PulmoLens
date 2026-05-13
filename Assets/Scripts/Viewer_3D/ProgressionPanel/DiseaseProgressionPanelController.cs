using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class DiseaseProgressionPanelController : MonoBehaviour
{
    [Header("References")]
    public RectTransform progressionPanel;
    public RectTransform bottomButtonsGroup;
    public RectTransform arrowIcon;
    public GameObject diseasedOnlyRoot;

    [Header("Panel Positions")]
    public Vector2 panelClosedAnchoredPos;
    public Vector2 panelOpenAnchoredPos;

    [Header("Bottom Buttons Positions")]
    public Vector2 buttonsClosedAnchoredPos;
    public Vector2 buttonsOpenAnchoredPos;

    [Header("Arrow Rotation")]
    public float arrowClosedZ = 0f;
    public float arrowOpenZ = 180f;

    [Header("Animation")]
    public float animationDuration = 0.25f;
    public AnimationCurve ease = AnimationCurve.EaseInOut(0, 0, 1, 1);

    private bool isOpen = false;
    private Coroutine animateRoutine;

    private void Start()
    {
        ApplyInstantState(false);
    }

    public void TogglePanel()
    {
        SetOpen(!isOpen);
    }

    public void SetOpen(bool open)
    {
        if (animateRoutine != null)
            StopCoroutine(animateRoutine);

        animateRoutine = StartCoroutine(AnimatePanel(open));
    }

    public void ForceClosedInstant()
    {
        if (animateRoutine != null)
            StopCoroutine(animateRoutine);

        ApplyInstantState(false);
    }

    public void ForceOpenInstant()
    {
        if (animateRoutine != null)
            StopCoroutine(animateRoutine);

        ApplyInstantState(true);
    }

    private void ApplyInstantState(bool open)
    {
        isOpen = open;

        if (progressionPanel != null)
            progressionPanel.anchoredPosition = open ? panelOpenAnchoredPos : panelClosedAnchoredPos;

        if (bottomButtonsGroup != null)
            bottomButtonsGroup.anchoredPosition = open ? buttonsOpenAnchoredPos : buttonsClosedAnchoredPos;

        if (arrowIcon != null)
            arrowIcon.localRotation = Quaternion.Euler(0f, 0f, open ? arrowOpenZ : arrowClosedZ);
    }

    private IEnumerator AnimatePanel(bool open)
    {
        isOpen = open;

        Vector2 startPanelPos = progressionPanel != null ? progressionPanel.anchoredPosition : Vector2.zero;
        Vector2 endPanelPos = open ? panelOpenAnchoredPos : panelClosedAnchoredPos;

        Vector2 startButtonsPos = bottomButtonsGroup != null ? bottomButtonsGroup.anchoredPosition : Vector2.zero;
        Vector2 endButtonsPos = open ? buttonsOpenAnchoredPos : buttonsClosedAnchoredPos;

        Quaternion startArrowRot = arrowIcon != null ? arrowIcon.localRotation : Quaternion.identity;
        Quaternion endArrowRot = Quaternion.Euler(0f, 0f, open ? arrowOpenZ : arrowClosedZ);

        float timer = 0f;

        while (timer < animationDuration)
        {
            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / animationDuration);
            float eased = ease.Evaluate(t);

            if (progressionPanel != null)
                progressionPanel.anchoredPosition = Vector2.Lerp(startPanelPos, endPanelPos, eased);

            if (bottomButtonsGroup != null)
                bottomButtonsGroup.anchoredPosition = Vector2.Lerp(startButtonsPos, endButtonsPos, eased);

            if (arrowIcon != null)
                arrowIcon.localRotation = Quaternion.Slerp(startArrowRot, endArrowRot, eased);

            yield return null;
        }

        if (progressionPanel != null)
            progressionPanel.anchoredPosition = endPanelPos;

        if (bottomButtonsGroup != null)
            bottomButtonsGroup.anchoredPosition = endButtonsPos;

        if (arrowIcon != null)
            arrowIcon.localRotation = endArrowRot;

        animateRoutine = null;
    }

    public bool IsOpen()
    {
        return isOpen;
    }
}