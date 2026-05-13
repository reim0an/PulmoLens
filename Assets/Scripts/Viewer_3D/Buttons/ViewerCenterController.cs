using System.Collections;
using UnityEngine;

public class ViewerCenterController : MonoBehaviour
{
    [Header("References")]
    public Transform healthyLungsAnchor;
    public Transform healthyLungsPivot;
    public Camera mainCamera;
    public ViewerInteractionController interactionController;

    [Header("Default Anchor Transform")]
    public Vector3 defaultAnchorPosition;

    [Header("Default Pivot Rotation")]
    public Vector3 defaultPivotRotation;

    [Header("Default Camera Settings")]
    public Vector3 defaultCameraPosition;
    public Vector3 defaultCameraRotation;
    public float defaultCameraDistance = 100f;

    [Header("Animation")]
    public float centerDuration = 0.35f;
    public AnimationCurve centerEase = AnimationCurve.EaseInOut(0, 0, 1, 1);

    private Coroutine centerRoutine;

    public void CenterView()
    {
        if (interactionController != null && interactionController.IsIsolateModeActive())
        {
            interactionController.CenterIsolatedPart();
            return;
        }

        if (centerRoutine != null)
            StopCoroutine(centerRoutine);

        centerRoutine = StartCoroutine(AnimateCenterView());
    }

    private IEnumerator AnimateCenterView()
    {
        if (interactionController != null)
            interactionController.SetInteractionEnabled(false);

        Vector3 startAnchorPos = healthyLungsAnchor != null ? healthyLungsAnchor.position : Vector3.zero;
        Quaternion startPivotRot = healthyLungsPivot != null ? healthyLungsPivot.rotation : Quaternion.identity;

        Quaternion startCamRot = mainCamera != null ? mainCamera.transform.rotation : Quaternion.identity;

        float startDistance = interactionController != null
            ? interactionController.GetCameraDistance()
            : defaultCameraDistance;

        Quaternion targetPivotRot = Quaternion.Euler(defaultPivotRotation);
        Quaternion targetCamRot = Quaternion.Euler(defaultCameraRotation);

        float timer = 0f;

        while (timer < centerDuration)
        {
            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / centerDuration);
            float easedT = centerEase.Evaluate(t);

            if (healthyLungsAnchor != null)
                healthyLungsAnchor.position = Vector3.Lerp(startAnchorPos, defaultAnchorPosition, easedT);

            if (healthyLungsPivot != null)
                healthyLungsPivot.rotation = Quaternion.Slerp(startPivotRot, targetPivotRot, easedT);

            if (mainCamera != null)
            {
                mainCamera.transform.rotation = Quaternion.Slerp(startCamRot, targetCamRot, easedT);
            }

            if (interactionController != null)
            {
                float blendedDistance = Mathf.Lerp(startDistance, defaultCameraDistance, easedT);
                interactionController.SetCameraDistance(blendedDistance);
            }

            yield return null;
        }

        if (healthyLungsAnchor != null)
            healthyLungsAnchor.position = defaultAnchorPosition;

        if (healthyLungsPivot != null)
            healthyLungsPivot.rotation = targetPivotRot;

        if (mainCamera != null)
        {
            mainCamera.transform.rotation = targetCamRot;
        }

        if (interactionController != null)
        {
            interactionController.SetCameraDistance(defaultCameraDistance);
            interactionController.SyncRotationFromCurrent();
            interactionController.SetInteractionEnabled(true);
        }

        centerRoutine = null;
        Debug.Log("Viewer centered to default view.");
    }

    [ContextMenu("Capture Current As Default")]
    public void CaptureCurrentAsDefault()
    {
        if (healthyLungsAnchor != null)
            defaultAnchorPosition = healthyLungsAnchor.position;

        if (healthyLungsPivot != null)
            defaultPivotRotation = healthyLungsPivot.rotation.eulerAngles;

        if (mainCamera != null)
        {
            defaultCameraPosition = mainCamera.transform.position;
            defaultCameraRotation = mainCamera.transform.rotation.eulerAngles;
        }

        if (interactionController != null)
            defaultCameraDistance = interactionController.GetCameraDistance();

        Debug.Log("Captured current viewer setup as default.");
    }

    public void SetModeTargets(
    Transform newAnchor,
    Transform newPivot,
    Camera newCamera,
    Vector3 newDefaultAnchorPosition,
    Vector3 newDefaultPivotRotation,
    Vector3 newDefaultCameraRotation,
    float newDefaultCameraDistance)
    {
        healthyLungsAnchor = newAnchor;
        healthyLungsPivot = newPivot;
        mainCamera = newCamera;

        defaultAnchorPosition = newDefaultAnchorPosition;
        defaultPivotRotation = newDefaultPivotRotation;
        defaultCameraRotation = newDefaultCameraRotation;
        defaultCameraDistance = newDefaultCameraDistance;
    }

    public void PlayOpeningZoom()
    {
        if (centerRoutine != null)
            StopCoroutine(centerRoutine);

        centerRoutine = StartCoroutine(AnimateOpeningZoom());
    }

    private IEnumerator AnimateOpeningZoom()
    {
        if (interactionController != null)
            interactionController.SetInteractionEnabled(false);

        if (healthyLungsAnchor == null || healthyLungsPivot == null || mainCamera == null || interactionController == null)
            yield break;

        // start farther away for cinematic zoom-in
        float startDistance = defaultCameraDistance * 1.35f;
        float endDistance = defaultCameraDistance;

        Vector3 startAnchorPos = healthyLungsAnchor.position;
        Quaternion startPivotRot = healthyLungsPivot.rotation;
        Quaternion startCamRot = mainCamera.transform.rotation;

        Quaternion targetPivotRot = Quaternion.Euler(defaultPivotRotation);
        Quaternion targetCamRot = Quaternion.Euler(defaultCameraRotation);

        interactionController.SetCameraDistance(startDistance);

        float timer = 0f;
        float duration = 1.1f;

        while (timer < duration)
        {
            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / duration);
            float easedT = Mathf.SmoothStep(0f, 1f, t);

            healthyLungsAnchor.position = Vector3.Lerp(startAnchorPos, defaultAnchorPosition, easedT);
            healthyLungsPivot.rotation = Quaternion.Slerp(startPivotRot, targetPivotRot, easedT);
            mainCamera.transform.rotation = Quaternion.Slerp(startCamRot, targetCamRot, easedT);

            float blendedDistance = Mathf.Lerp(startDistance, endDistance, easedT);
            interactionController.SetCameraDistance(blendedDistance);

            yield return null;
        }

        healthyLungsAnchor.position = defaultAnchorPosition;
        healthyLungsPivot.rotation = targetPivotRot;
        mainCamera.transform.rotation = targetCamRot;

        interactionController.SetCameraDistance(endDistance);
        interactionController.SyncRotationFromCurrent();
        interactionController.SetInteractionEnabled(true);

        centerRoutine = null;
    }
}