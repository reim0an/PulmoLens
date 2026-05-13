using TMPro;
using UnityEngine;

public class ViewerModeController : MonoBehaviour
{
    [Header("Disease Intro")]
    public DiseaseIntroController diseaseIntroController;

    [Header("Healthy References")]
    public GameObject healthyAnchor;
    public Transform healthyPivot;
    public Transform healthyPartsRoot;

    [Header("Disease Progression UI")]
    public GameObject diseasedProgressionRoot;

    [Header("Diseased References")]
    public GameObject diseasedAnchor;
    public Transform diseasedPivot;
    public Transform diseasedPartsRoot;

    [Header("Identifier UI")]
    public TMP_Text identifierText;

    [Header("Mode Buttons")]
    public GameObject healthyButton;
    public GameObject diseasedButton;

    [Header("Interaction Controller")]
    public ViewerInteractionController interactionController;

    [Header("Center Controller")]
    public ViewerCenterController centerController;
    public Camera mainCamera;

    [Header("Healthy Defaults")]
    public Vector3 healthyDefaultAnchorPosition;
    public Vector3 healthyDefaultPivotRotation;
    public Vector3 healthyDefaultCameraRotation;
    public float healthyDefaultCameraDistance = 300f;

    [Header("Diseased Defaults")]
    public Vector3 diseasedDefaultAnchorPosition;
    public Vector3 diseasedDefaultPivotRotation;
    public Vector3 diseasedDefaultCameraRotation;
    public float diseasedDefaultCameraDistance = 300f;

    [Header("Progression Panel")]
    public DiseaseProgressionPanelController progressionPanelController;

    [Header("Lung Highlight")]
    public LungHighlightManager lungHighlightManager;

    private bool isDiseasedMode = false;

    private void Start()
    {
        bool returnToDiseased = ViewerSceneReturnState.ReturnToDiseasedMode;
        ViewerSceneReturnState.ReturnToDiseasedMode = false;

        if (returnToDiseased)
            ActivateDiseased(true);
        else
            ActivateHealthy(true);

        if (ViewerEntryState.PlayOpeningZoom && centerController != null)
        {
            ViewerEntryState.PlayOpeningZoom = false;
            centerController.PlayOpeningZoom();
        }
    }

    public void SetHealthyMode()
    {
        if (!isDiseasedMode)
            return;

        ActivateHealthy(true);
    }

    public void SetDiseasedMode()
    {
        if (isDiseasedMode)
            return;

        ActivateDiseased(true);
    }

    private void ApplyModeSetup(
        Transform anchor,
        Transform pivot,
        Transform partsRoot,
        Vector3 defaultAnchorPos,
        Vector3 defaultPivotRot,
        Vector3 defaultCamRot,
        float defaultCamDistance)
    {
        if (interactionController == null)
            return;

        interactionController.ClearHighlight();
        interactionController.SetInteractionEnabled(false);

        interactionController.modelAnchor = anchor;
        interactionController.rotationPivot = pivot;
        interactionController.modelPartsRoot = partsRoot;

        // Reset all blinking highlights whenever setup changes
        if (lungHighlightManager != null)
            lungHighlightManager.StopAllHighlights();

        // Reset muna before aligning para hindi rotated bounds ang gamitin
        if (anchor != null)
            anchor.position = defaultAnchorPos;

        if (pivot != null)
            pivot.rotation = Quaternion.Euler(defaultPivotRot);

        if (mainCamera != null)
            mainCamera.transform.rotation = Quaternion.Euler(defaultCamRot);

        interactionController.RebuildModelReferences();
        interactionController.AlignCurrentWholePivotToBounds();

        interactionController.SetCameraDistance(defaultCamDistance);
        interactionController.SyncRotationFromCurrent();

        // force one immediate camera update para walang first-frame bounce
        if (mainCamera != null && interactionController.rotationPivot != null)
        {
            Vector3 dir = (mainCamera.transform.position - interactionController.rotationPivot.position).normalized;
            if (dir == Vector3.zero)
                dir = Vector3.back;

            mainCamera.transform.position = interactionController.rotationPivot.position + dir * defaultCamDistance;
        }

        interactionController.ForceRestoreInteraction();

        if (centerController != null)
        {
            centerController.SetModeTargets(
                anchor,
                pivot,
                mainCamera,
                defaultAnchorPos,
                defaultPivotRot,
                defaultCamRot,
                defaultCamDistance
            );
        }
    }

    private void ActivateHealthy(bool refreshInteraction)
    {
        isDiseasedMode = false;

        if (healthyAnchor != null) healthyAnchor.SetActive(true);
        if (diseasedAnchor != null) diseasedAnchor.SetActive(false);

        if (identifierText != null)
            identifierText.text = "HEALTHY";

        if (diseaseIntroController != null)
            diseaseIntroController.ResetIntro();

        if (progressionPanelController != null)
            progressionPanelController.ForceClosedInstant();

        if (diseasedProgressionRoot != null)
            diseasedProgressionRoot.SetActive(false);

        if (healthyButton != null)
            healthyButton.SetActive(false);
        if (diseasedButton != null)
            diseasedButton.SetActive(true);

        // Reset highlight state when going back to healthy
        if (lungHighlightManager != null)
        {
            lungHighlightManager.StopAllHighlights();
            lungHighlightManager.SetCurrentStage(1);
        }

        if (refreshInteraction)
        {
            ApplyModeSetup(
                healthyAnchor != null ? healthyAnchor.transform : null,
                healthyPivot,
                healthyPartsRoot,
                healthyDefaultAnchorPosition,
                healthyDefaultPivotRotation,
                healthyDefaultCameraRotation,
                healthyDefaultCameraDistance
            );
        }
    }

    private void ActivateDiseased(bool refreshInteraction)
    {
        isDiseasedMode = true;

        if (healthyAnchor != null) healthyAnchor.SetActive(false);
        if (diseasedAnchor != null) diseasedAnchor.SetActive(true);

        if (identifierText != null)
            identifierText.text = "DISEASED";

        if (progressionPanelController != null)
            progressionPanelController.ForceClosedInstant();

        if (diseasedProgressionRoot != null)
            diseasedProgressionRoot.SetActive(true);

        if (healthyButton != null)
            healthyButton.SetActive(true);
        if (diseasedButton != null)
            diseasedButton.SetActive(false);

        // Reset highlight state before diseased intro / stage popup flow
        if (lungHighlightManager != null)
        {
            lungHighlightManager.StopAllHighlights();
            lungHighlightManager.SetCurrentStage(1);
        }

        if (diseaseIntroController != null)
            diseaseIntroController.PlayIntro();

        if (refreshInteraction)
        {
            ApplyModeSetup(
                diseasedAnchor != null ? diseasedAnchor.transform : null,
                diseasedPivot,
                diseasedPartsRoot,
                diseasedDefaultAnchorPosition,
                diseasedDefaultPivotRotation,
                diseasedDefaultCameraRotation,
                diseasedDefaultCameraDistance
            );
        }
    }

    public bool IsDiseasedMode()
    {
        return isDiseasedMode;
    }

}