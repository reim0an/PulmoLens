using UnityEngine;

[System.Serializable]
public class StageAffectedParts
{
    public LungPartHighlight[] parts;
}

public class LungHighlightManager : MonoBehaviour
{
    [Header("Affected Parts Per Stage")]
    public StageAffectedParts stage1;
    public StageAffectedParts stage2;
    public StageAffectedParts stage3;
    public StageAffectedParts stage4;

    private int currentStage = 1;

    public void SetCurrentStage(int stage)
    {
        currentStage = stage;
        Debug.Log("Current highlight stage set to: " + currentStage);
    }

    public void StartHighlightForCurrentStage()
    {
        StopAllHighlights();

        LungPartHighlight[] targetParts = null;

        switch (currentStage)
        {
            case 1: targetParts = stage1.parts; break;
            case 2: targetParts = stage2.parts; break;
            case 3: targetParts = stage3.parts; break;
            case 4: targetParts = stage4.parts; break;
        }

        if (targetParts == null || targetParts.Length == 0)
        {
            Debug.LogWarning("No affected parts assigned for stage: " + currentStage);
            return;
        }

        Debug.Log("Starting highlight for stage: " + currentStage);

        foreach (var part in targetParts)
        {
            if (part != null)
            {
                Debug.Log("Blinking part: " + part.name);
                part.StartBlinking();
            }
        }
    }

    public void StopAllHighlights()
    {
        StopStage(stage1.parts);
        StopStage(stage2.parts);
        StopStage(stage3.parts);
        StopStage(stage4.parts);
    }

    private void StopStage(LungPartHighlight[] parts)
    {
        if (parts == null) return;

        foreach (var part in parts)
        {
            if (part != null)
                part.StopBlinking();
        }
    }

    public void StopHighlightForTappedObject(Transform tappedTransform)
    {
        if (tappedTransform == null)
            return;

        LungPartHighlight partHighlight = tappedTransform.GetComponent<LungPartHighlight>();

        if (partHighlight == null)
            partHighlight = tappedTransform.GetComponentInParent<LungPartHighlight>();

        if (partHighlight != null && partHighlight.IsBlinking())
        {
            Debug.Log("Tapped blinking part: " + partHighlight.name);
            partHighlight.StopBlinking();
        }
    }
}