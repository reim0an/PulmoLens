using TMPro;
using UnityEngine;

[System.Serializable]
public class StageInfoData
{
    public string title;

    [TextArea(3, 8)]
    public string description;
}

public class ViewerStagePopupManager : MonoBehaviour
{
    public static ViewerStagePopupManager Instance;

    [Header("Popup UI")]
    public GameObject popupRoot;
    public TMP_Text stageTitleText;
    public TMP_Text stageInfoText;

    [Header("Stage Info (Inspector)")]
    public StageInfoData[] stageInfos;

    [Header("Highlight Manager")]
    public LungHighlightManager lungHighlightManager;

    private void Awake()
    {
        Instance = this;

        if (popupRoot != null)
            popupRoot.SetActive(false);
    }

    public void ShowStageInfo(int stageNumber)
    {
        if (popupRoot != null)
            popupRoot.SetActive(true);

        int index = stageNumber - 1;

        if (stageInfos != null && index >= 0 && index < stageInfos.Length)
        {
            if (stageTitleText != null)
                stageTitleText.text = stageInfos[index].title;

            if (stageInfoText != null)
                stageInfoText.text = stageInfos[index].description;
        }
        else
        {
            if (stageTitleText != null)
                stageTitleText.text = "ASTHMA STAGE";

            if (stageInfoText != null)
                stageInfoText.text = "Stage information unavailable.";
        }

        Debug.Log("ShowStageInfo called for stage: " + stageNumber);
    }

    public void ClosePopup()
    {
        if (popupRoot != null)
            popupRoot.SetActive(false);

        Debug.Log("ClosePopup called");

        if (lungHighlightManager != null)
        {
            lungHighlightManager.StartHighlightForCurrentStage();
            Debug.Log("StartHighlightForCurrentStage triggered");
        }
        else
        {
            Debug.LogWarning("LungHighlightManager is NOT assigned in ViewerStagePopupManager");
        }
    }
}