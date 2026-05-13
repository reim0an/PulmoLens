using UnityEngine;
using UnityEngine.UI;

public class TutorialPanelController : MonoBehaviour
{
    [Header("Main Panel")]
    public GameObject tutorialPanel;

    [Header("Step Panels")]
    public GameObject step1Panel;
    public GameObject step2Panel;
    public GameObject step3Panel;

    [Header("Dots")]
    public Image dot1;
    public Image dot2;
    public Image dot3;

    [Header("Dot Colors")]
    public Color activeDotColor = Color.white;
    public Color inactiveDotColor = Color.gray;

    private int currentStep = 1;

    private void Start()
    {
        if (tutorialPanel != null)
        {
            tutorialPanel.SetActive(false);
        }

        ShowStep(1);
    }

    public void OpenTutorial()
    {
        if (tutorialPanel != null)
        {
            tutorialPanel.SetActive(true);
        }

        ShowStep(1);
    }

    public void CloseTutorial()
    {
        if (tutorialPanel != null)
        {
            tutorialPanel.SetActive(false);
        }
    }

    public void NextFromStep1()
    {
        ShowStep(2);
    }

    public void NextFromStep2()
    {
        ShowStep(3);
    }

    public void PrevFromStep2()
    {
        ShowStep(1);
    }

    public void PrevFromStep3()
    {
        ShowStep(2);
    }

    public void DoneTutorial()
    {
        CloseTutorial();
    }

    private void ShowStep(int stepNumber)
    {
        currentStep = stepNumber;

        if (step1Panel != null)
            step1Panel.SetActive(stepNumber == 1);

        if (step2Panel != null)
            step2Panel.SetActive(stepNumber == 2);

        if (step3Panel != null)
            step3Panel.SetActive(stepNumber == 3);

        UpdateDots();
    }

    private void UpdateDots()
    {
        if (dot1 != null)
            dot1.color = (currentStep == 1) ? activeDotColor : inactiveDotColor;

        if (dot2 != null)
            dot2.color = (currentStep == 2) ? activeDotColor : inactiveDotColor;

        if (dot3 != null)
            dot3.color = (currentStep == 3) ? activeDotColor : inactiveDotColor;
    }
}