using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DiseaseStageSliderController : MonoBehaviour
{
    [Header("References")]
    public Slider stageSlider;
    public TMP_Text stageNameText;
    public Image fillImage;

    [Header("Viewer References")]
    public ViewerInteractionController interactionController;
    public ViewerCenterController centerController;

    [Header("Diseased Default Reset")]
    public Vector3 diseasedDefaultAnchorPosition;
    public Vector3 diseasedDefaultPivotRotation;

    [Header("Stage Labels")]
    public string stage1Label = "STAGE 1 - EARLY";
    public string stage2Label = "STAGE 2 - MILD";
    public string stage3Label = "STAGE 3 - MODERATE";
    public string stage4Label = "STAGE 4 - SEVERE";

    [Header("Fill Colors")]
    public Color stage1Color = Color.green;
    public Color stage2Color = Color.yellow;
    public Color stage3Color = new Color(1f, 0.5f, 0f);
    public Color stage4Color = Color.red;

    [Header("Stage Model Roots")]
    public GameObject stage1Root;
    public GameObject stage2Root;
    public GameObject stage3Root;
    public GameObject stage4Root;

    [Header("Model Transition")]
    public float transitionDuration = 0.3f;
    public float slideDistance = 250f;

    private int currentStage = 1;
    private bool isTransitioning = false;

    public LungHighlightManager lungHighlightManager;

    private void Start()
    {
        if (stageSlider != null)
            stageSlider.onValueChanged.AddListener(OnSliderValueChanged);

        if (stageSlider != null)
        {
            stageSlider.minValue = 1;
            stageSlider.maxValue = 4;
            stageSlider.wholeNumbers = true;
            stageSlider.SetValueWithoutNotify(1);
        }

        currentStage = 1;

        SetOnlyOneStageActive(currentStage);
        UpdateStageVisuals(currentStage);
        ApplyStageToViewer(GetStageRoot(currentStage));
    }

    private void Update()
    {
        if (stageSlider == null || interactionController == null)
            return;

        bool disableSlider = isTransitioning || interactionController.IsIsolateModeActive();
        stageSlider.interactable = !disableSlider;

        if (disableSlider && Mathf.RoundToInt(stageSlider.value) != currentStage)
            stageSlider.SetValueWithoutNotify(currentStage);
    }

    private void OnDestroy()
    {
        if (stageSlider != null)
            stageSlider.onValueChanged.RemoveListener(OnSliderValueChanged);
    }

    private void OnSliderValueChanged(float value)
    {
        if (interactionController != null && interactionController.IsIsolateModeActive())
        {
            stageSlider.SetValueWithoutNotify(currentStage);
            return;
        }

        int newStage = Mathf.RoundToInt(value);

        if (newStage == currentStage || isTransitioning)
            return;

        // snap handle visually to the selected stage immediately
        if (stageSlider != null)
            stageSlider.SetValueWithoutNotify(newStage);

        if (lungHighlightManager != null)
            lungHighlightManager.SetCurrentStage(newStage);

        StartCoroutine(AnimateStageSwitch(currentStage, newStage));

        if (ViewerStagePopupManager.Instance != null)
            ViewerStagePopupManager.Instance.ShowStageInfo(newStage);

    }

    private void UpdateStageVisuals(int stage)
    {
        switch (stage)
        {
            case 1:
                if (stageNameText != null) stageNameText.text = stage1Label;
                if (fillImage != null) fillImage.color = stage1Color;
                break;

            case 2:
                if (stageNameText != null) stageNameText.text = stage2Label;
                if (fillImage != null) fillImage.color = stage2Color;
                break;

            case 3:
                if (stageNameText != null) stageNameText.text = stage3Label;
                if (fillImage != null) fillImage.color = stage3Color;
                break;

            case 4:
                if (stageNameText != null) stageNameText.text = stage4Label;
                if (fillImage != null) fillImage.color = stage4Color;
                break;
        }
    }

    private void SetOnlyOneStageActive(int stage)
    {
        if (stage1Root != null) stage1Root.SetActive(stage == 1);
        if (stage2Root != null) stage2Root.SetActive(stage == 2);
        if (stage3Root != null) stage3Root.SetActive(stage == 3);
        if (stage4Root != null) stage4Root.SetActive(stage == 4);
    }

    private GameObject GetStageRoot(int stage)
    {
        switch (stage)
        {
            case 1: return stage1Root;
            case 2: return stage2Root;
            case 3: return stage3Root;
            case 4: return stage4Root;
            default: return stage1Root;
        }
    }

    private IEnumerator AnimateStageSwitch(int fromStage, int toStage)
    {
        isTransitioning = true;

        if (stageSlider != null)
            stageSlider.interactable = false;

        GameObject outgoing = GetStageRoot(fromStage);
        GameObject incoming = GetStageRoot(toStage);

        if (outgoing == null || incoming == null)
        {
            SetOnlyOneStageActive(toStage);
            currentStage = toStage;
            UpdateStageVisuals(toStage);
            ApplyStageToViewer(GetStageRoot(toStage));
            isTransitioning = false;
            yield break;
        }

        Transform outgoingT = outgoing.transform;
        Transform incomingT = incoming.transform;

        Vector3 basePos = outgoingT.localPosition;
        bool movingForward = toStage > fromStage;

        Vector3 outgoingStart = basePos;
        Vector3 outgoingEnd;
        Vector3 incomingStart;
        Vector3 incomingEnd = basePos;

        if (movingForward)
        {
            outgoingEnd = basePos + Vector3.right * slideDistance;
            incomingStart = basePos + Vector3.left * slideDistance;
        }
        else
        {
            outgoingEnd = basePos + Vector3.left * slideDistance;
            incomingStart = basePos + Vector3.right * slideDistance;
        }

        incoming.SetActive(true);
        incomingT.localPosition = incomingStart;

        float timer = 0f;

        while (timer < transitionDuration)
        {
            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / transitionDuration);
            float eased = Mathf.SmoothStep(0f, 1f, t);

            outgoingT.localPosition = Vector3.Lerp(outgoingStart, outgoingEnd, eased);
            incomingT.localPosition = Vector3.Lerp(incomingStart, incomingEnd, eased);

            yield return null;
        }

        outgoingT.localPosition = basePos;
        outgoing.SetActive(false);

        incomingT.localPosition = incomingEnd;

        currentStage = toStage;

        // force slider handle to exact stage position
        if (stageSlider != null)
            stageSlider.SetValueWithoutNotify(currentStage);

        UpdateStageVisuals(currentStage);
        ApplyStageToViewer(incoming);

        isTransitioning = false;

        if (stageSlider != null)
            stageSlider.interactable = false;
    }

    private void ApplyStageToViewer(GameObject activeStageRoot)
    {
        if (activeStageRoot == null || interactionController == null)
            return;

        interactionController.ClearHighlight();
        interactionController.SetInteractionEnabled(false);

        interactionController.modelPartsRoot = activeStageRoot.transform;

        if (interactionController.modelAnchor != null)
            interactionController.modelAnchor.position = diseasedDefaultAnchorPosition;

        if (interactionController.rotationPivot != null)
            interactionController.rotationPivot.rotation = Quaternion.Euler(diseasedDefaultPivotRotation);

        interactionController.RebuildModelReferences();
        interactionController.AlignCurrentWholePivotToBounds();
        interactionController.SyncRotationFromCurrent();
        interactionController.ForceRestoreInteraction();

        if (centerController != null)
            centerController.CenterView();
    }

    public int GetCurrentStage()
    {
        return currentStage;
    }

}