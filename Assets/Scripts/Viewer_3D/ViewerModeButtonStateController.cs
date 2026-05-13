using UnityEngine;
using UnityEngine.UI;

public class ViewerModeButtonStateController : MonoBehaviour
{
    [Header("References")]
    public ViewerInteractionController interactionController;
    public Button healthyModeButton;
    public Button diseasedModeButton;

    [Header("Optional Visuals")]
    public GameObject healthyDisabledOverlay;
    public GameObject diseasedDisabledOverlay;

    private void Update()
    {
        bool disableModeButtons = interactionController != null && interactionController.IsIsolateModeActive();

        if (healthyModeButton != null)
            healthyModeButton.interactable = !disableModeButtons;

        if (diseasedModeButton != null)
            diseasedModeButton.interactable = !disableModeButtons;

        if (healthyDisabledOverlay != null)
            healthyDisabledOverlay.SetActive(disableModeButtons && healthyModeButton != null && healthyModeButton.gameObject.activeInHierarchy);

        if (diseasedDisabledOverlay != null)
            diseasedDisabledOverlay.SetActive(disableModeButtons && diseasedModeButton != null && diseasedModeButton.gameObject.activeInHierarchy);
    }
}