using UnityEngine;
using UnityEngine.UI;

public class ViewerUndoButtonStateController : MonoBehaviour
{
    [Header("References")]
    public ViewerInteractionController interactionController;
    public Button undoButton;

    [Header("Optional Visuals")]
    public GameObject undoDisabledOverlay;

    private void Update()
    {
        bool hasUndo = interactionController != null && interactionController.HasHiddenPartsToUndo();

        if (undoButton != null)
            undoButton.interactable = hasUndo;

        if (undoDisabledOverlay != null)
            undoDisabledOverlay.SetActive(!hasUndo);
    }
}