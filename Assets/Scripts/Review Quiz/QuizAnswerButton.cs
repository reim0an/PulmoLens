using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class QuizAnswerButton : MonoBehaviour
{
    [Header("UI")]
    public Button button;
    public TMP_Text answerText;

    [Header("Glow Objects")]
    public GameObject selectedGlowObject;
    public GameObject correctGlowObject;
    public GameObject wrongGlowObject;

    [HideInInspector] public int answerIndex;

    private ReviewQuizManager quizManager;

    public void Setup(ReviewQuizManager manager, int index, string text)
    {
        quizManager = manager;
        answerIndex = index;

        if (answerText != null)
            answerText.text = text;

        SetNormal();

        if (button != null)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(OnPressed);
        }
    }

    private void OnPressed()
    {
        if (quizManager != null)
            quizManager.OnAnswerPressed(this);
    }

    public void SetNormal()
    {
        SetGlow(false, false, false);
    }

    public void SetSelected()
    {
        SetGlow(true, false, false);
    }

    public void SetCorrect()
    {
        SetGlow(false, true, false);
    }

    public void SetWrong()
    {
        SetGlow(false, false, true);
    }

    private void SetGlow(bool selected, bool correct, bool wrong)
    {
        if (selectedGlowObject != null)
            selectedGlowObject.SetActive(selected);

        if (correctGlowObject != null)
            correctGlowObject.SetActive(correct);

        if (wrongGlowObject != null)
            wrongGlowObject.SetActive(wrong);
    }

    public void SetInteractable(bool value)
    {
        if (button != null)
            button.interactable = value;
    }
}