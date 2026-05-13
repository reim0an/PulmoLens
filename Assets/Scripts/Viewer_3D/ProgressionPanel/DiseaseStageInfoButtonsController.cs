using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DiseaseStageInfoButtonsController : MonoBehaviour
{
    [System.Serializable]
    public class StageContent
    {
        [Header("View Info")]
        [TextArea(3, 10)] public string viewInfoTitle;
        [TextArea(5, 20)] public string viewInfoContent;

        [Header("Treatment")]
        [TextArea(3, 10)] public string treatmentTitle;
        [TextArea(5, 20)] public string treatmentContent;
    }

    [Header("Buttons")]
    public Button btnViewInfo;
    public Button btnTreatment;

    [Header("Current Stage Source")]
    public DiseaseStageSliderController sliderController;

    [Header("Modal")]
    public GameObject modalRoot;
    public TMP_Text modalTitleText;
    public TMP_Text modalContentText;
    public Button btnCloseModal;

    [Header("Stage Content")]
    public List<StageContent> stages = new List<StageContent>();

    private void Start()
    {
        if (btnViewInfo != null)
            btnViewInfo.onClick.AddListener(OpenViewInfo);

        if (btnTreatment != null)
            btnTreatment.onClick.AddListener(OpenTreatment);

        if (btnCloseModal != null)
            btnCloseModal.onClick.AddListener(CloseModal);

        if (modalRoot != null)
            modalRoot.SetActive(false);
    }

    public void OpenViewInfo()
    {
        int stage = GetCurrentStage();
        int index = stage - 1;

        if (!IsValidIndex(index))
            return;

        if (modalTitleText != null)
            modalTitleText.text = stages[index].viewInfoTitle;

        if (modalContentText != null)
            modalContentText.text = stages[index].viewInfoContent;

        if (modalRoot != null)
            modalRoot.SetActive(true);
    }

    public void OpenTreatment()
    {
        int stage = GetCurrentStage();
        int index = stage - 1;

        if (!IsValidIndex(index))
            return;

        if (modalTitleText != null)
            modalTitleText.text = stages[index].treatmentTitle;

        if (modalContentText != null)
            modalContentText.text = stages[index].treatmentContent;

        if (modalRoot != null)
            modalRoot.SetActive(true);
    }

    public void CloseModal()
    {
        if (modalRoot != null)
            modalRoot.SetActive(false);
    }

    private int GetCurrentStage()
    {
        if (sliderController == null)
            return 1;

        return sliderController.GetCurrentStage();
    }

    private bool IsValidIndex(int index)
    {
        return stages != null && index >= 0 && index < stages.Count;
    }
}