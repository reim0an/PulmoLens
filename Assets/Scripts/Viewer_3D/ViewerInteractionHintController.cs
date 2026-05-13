using TMPro;
using UnityEngine;

public class ViewerInteractionHintController : MonoBehaviour
{
    [Header("References")]
    public GameObject hintRoot;
    public TMP_Text hintText;
    public ViewerInteractionController interactionController;

    [Header("Animation")]
    public float blinkSpeed = 2f;
    public float minAlpha = 0.25f;
    public float maxAlpha = 1f;

    private bool isHidden = false;

    private void Start()
    {
        if (hintRoot != null)
            hintRoot.SetActive(true);
    }

    private void Update()
    {
        if (isHidden)
            return;

        if (interactionController != null && interactionController.HasUserInteracted())
        {
            HideHint();
            return;
        }

        AnimateHint();
    }

    private void AnimateHint()
    {
        if (hintText == null)
            return;

        Color c = hintText.color;
        float t = Mathf.PingPong(Time.time * blinkSpeed, 1f);
        c.a = Mathf.Lerp(minAlpha, maxAlpha, t);
        hintText.color = c;
    }

    public void HideHint()
    {
        isHidden = true;

        if (hintRoot != null)
            hintRoot.SetActive(false);
    }
}