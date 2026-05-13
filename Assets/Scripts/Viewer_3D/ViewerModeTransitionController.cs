using System.Collections;
using UnityEngine;

public class ViewerModeTransitionController : MonoBehaviour
{
    [Header("References")]
    public ViewerModeController modeController;

    [Header("Model Roots")]
    public GameObject healthyAnchor;
    public GameObject diseasedAnchor;

    [Header("Animation")]
    public float transitionDuration = 0.22f;
    public float startScaleMultiplier = 0.92f;
    public float endScaleMultiplier = 1.05f;

    private bool isTransitioning = false;

    public void PlayToHealthy()
    {
        if (isTransitioning) return;
        StartCoroutine(AnimateSwitch(false));
    }

    public void PlayToDiseased()
    {
        if (isTransitioning) return;
        StartCoroutine(AnimateSwitch(true));
    }

    private IEnumerator AnimateSwitch(bool toDiseased)
    {
        if (modeController == null || healthyAnchor == null || diseasedAnchor == null)
            yield break;

        isTransitioning = true;

        GameObject outgoing = toDiseased ? healthyAnchor : diseasedAnchor;
        GameObject incoming = toDiseased ? diseasedAnchor : healthyAnchor;

        Transform outgoingT = outgoing.transform;
        Transform incomingT = incoming.transform;

        Vector3 outgoingBaseScale = outgoingT.localScale;
        Vector3 incomingBaseScale = incomingT.localScale;

        // OUT animation
        float timer = 0f;
        while (timer < transitionDuration * 0.5f)
        {
            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / (transitionDuration * 0.5f));
            float eased = Mathf.SmoothStep(0f, 1f, t);

            outgoingT.localScale = Vector3.Lerp(
                outgoingBaseScale,
                outgoingBaseScale * startScaleMultiplier,
                eased
            );

            yield return null;
        }

        outgoingT.localScale = outgoingBaseScale;

        // Switch actual mode here
        if (toDiseased)
            modeController.SetDiseasedMode();
        else
            modeController.SetHealthyMode();

        incoming = toDiseased ? diseasedAnchor : healthyAnchor;
        incomingT = incoming.transform;

        Vector3 correctIncomingBaseScale = incomingT.localScale;
        incomingT.localScale = correctIncomingBaseScale * startScaleMultiplier;

        // IN animation
        timer = 0f;
        while (timer < transitionDuration * 0.5f)
        {
            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / (transitionDuration * 0.5f));
            float eased = Mathf.SmoothStep(0f, 1f, t);

            Vector3 phase1 = Vector3.Lerp(
                correctIncomingBaseScale * startScaleMultiplier,
                correctIncomingBaseScale * endScaleMultiplier,
                eased
            );

            incomingT.localScale = phase1;

            yield return null;
        }

        // settle
        timer = 0f;
        float settleDuration = 0.08f;
        Vector3 overshootScale = correctIncomingBaseScale * endScaleMultiplier;

        while (timer < settleDuration)
        {
            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / settleDuration);
            float eased = Mathf.SmoothStep(0f, 1f, t);

            incomingT.localScale = Vector3.Lerp(
                overshootScale,
                correctIncomingBaseScale,
                eased
            );

            yield return null;
        }

        incomingT.localScale = correctIncomingBaseScale;
        isTransitioning = false;
    }
}