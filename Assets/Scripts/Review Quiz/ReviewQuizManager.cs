using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ReviewQuizManager : MonoBehaviour
{
    [System.Serializable]
    public class QuizQuestion
    {
        [TextArea(2, 5)]
        public string question;

        public string choiceA;
        public string choiceB;
        public string choiceC;
        public string choiceD;

        [Range(0, 3)]
        public int correctAnswerIndex;

        [TextArea(2, 5)]
        public string helpfulTip;
    }

    [System.Serializable]
    public class ReviewAnswerEntry
    {
        public string question;
        public string yourAnswer;
        public string correctAnswer;
        public bool isCorrect;
    }

    [Header("Scene Navigation")]
    [SerializeField] private string viewerSceneName = "Viewer_Asthma";

    [Header("Question Timer")]
    public bool useTimer = false;
    public float questionTimeLimit = 10f;
    public TMP_Text timerText;

    private float currentQuestionTime = 0f;
    private bool timerRunning = false;

    [Header("Question UI")]
    public TMP_Text questionText;
    public TMP_Text progressText;
    public Slider progressSlider;

    [Header("Answer Buttons")]
    public QuizAnswerButton answerA;
    public QuizAnswerButton answerB;
    public QuizAnswerButton answerC;
    public QuizAnswerButton answerD;

    [Header("Question Bank")]
    public List<QuizQuestion> questions = new();
    public int maxQuestionsPerQuiz = 10;

    [Header("Double Tap")]
    public float doubleTapThreshold = 0.4f;

    [Header("Answer Delay")]
    public float answerRevealDelay = 2f;

    [Header("Answer Modal")]
    public GameObject answerModal;
    public TMP_Text modalQuestionText;
    public TMP_Text modalAnswerText;
    public TMP_Text modalTipText;

    [Header("Modal Buttons")]
    public Button btnNextQuestion;
    public Button btnViewResult;

    [Header("Progress Colors")]
    public Image progressFillImage;
    public Color colorRed;
    public Color colorOrange;
    public Color colorBlue;
    public Color colorGreen;

    [Header("Progress Color Animation")]
    public float progressColorLerpSpeed = 6f;
    private Color targetProgressColor;

    [Header("Result Modal")]
    public GameObject resultModal;
    public Slider resultSlider;
    public Image resultFillImage;
    public TMP_Text resultScoreText;
    public TMP_Text resultLevelText;
    public Button btnRetakeQuiz;
    public Button btnReviewAnswer;
    public Button btnView3D;
    public float resultSliderAnimDuration = 1.2f;

    [Header("Review Answer Modal")]
    public GameObject reviewAnswerModal;
    public Transform reviewAnswerContent;
    public GameObject reviewAnswerItemPrefab;
    public Button btnCloseReview;

    [Header("Scene Navigation")]
    public string view3DSceneName = "Viewer_Asthma";

    private readonly List<QuizQuestion> activeQuizQuestions = new();
    private readonly List<ReviewAnswerEntry> reviewEntries = new();

    private QuizAnswerButton[] answerButtons;

    private int currentQuestionIndex = 0;
    private int selectedAnswerIndex = -1;
    private int lastPressedAnswerIndex = -1;
    private float lastPressedTime = -999f;

    private bool isAnswered = false;
    private bool waitingForModal = false;

    private int score = 0;

    public int CurrentScore => score;
    public int TotalQuestions => activeQuizQuestions.Count;
    public bool IsLastQuestion => currentQuestionIndex >= activeQuizQuestions.Count - 1;

    private void Start()
    {
        answerButtons = new QuizAnswerButton[]
        {
            answerA, answerB, answerC, answerD
        };

        SetupButtons();

        if (progressFillImage != null)
            targetProgressColor = progressFillImage.color;

        BuildRandomQuiz();
        LoadQuestion();

        SetQuestionTimerDuration(10f);
        SetTimerEnabled(false);

    }

    private void Update()
    {
        if (progressFillImage != null)
        {
            progressFillImage.color = Color.Lerp(
                progressFillImage.color,
                targetProgressColor,
                Time.deltaTime * progressColorLerpSpeed
            );
        }

        UpdateQuestionTimer();
    }

    private void UpdateQuestionTimer()
    {
        if (!useTimer)
        {
            timerRunning = false;
            return;
        }

        if (!timerRunning)
            return;

        currentQuestionTime -= Time.deltaTime;

        if (timerText != null)
            timerText.text = Mathf.CeilToInt(currentQuestionTime).ToString();

        if (currentQuestionTime <= 0f)
        {
            currentQuestionTime = 0f;
            timerRunning = false;

            HandleTimeOut();
        }
    }

    private void HandleTimeOut()
    {
        if (isAnswered || currentQuestionIndex >= activeQuizQuestions.Count)
            return;

        QuizQuestion q = activeQuizQuestions[currentQuestionIndex];
        int correctIndex = q.correctAnswerIndex;

        isAnswered = true;
        waitingForModal = true;

        reviewEntries.Add(new ReviewAnswerEntry
        {
            question = q.question,
            yourAnswer = "No answer (Time's up)",
            correctAnswer = GetFormattedAnswer(q, correctIndex),
            isCorrect = false
        });

        for (int i = 0; i < answerButtons.Length; i++)
        {
            if (answerButtons[i] == null)
                continue;

            if (i == correctIndex)
                answerButtons[i].SetCorrect();
            else
                answerButtons[i].SetNormal();
        }

        SetAllAnswersInteractable(false);
        UpdateProgressColor();

        StartCoroutine(ShowTimeOutModalAfterDelay(q, correctIndex));
    }

    private System.Collections.IEnumerator ShowTimeOutModalAfterDelay(QuizQuestion q, int correctIndex)
    {
        yield return new WaitForSeconds(answerRevealDelay);

        if (answerModal != null)
            answerModal.SetActive(true);

        if (modalQuestionText != null)
            modalQuestionText.text = q.question;

        if (modalAnswerText != null)
            modalAnswerText.text = GetFormattedAnswer(q, correctIndex);

        if (modalTipText != null)
            modalTipText.text = "Time's up! " + q.helpfulTip;

        bool isLast = IsLastQuestion;

        if (btnNextQuestion != null)
            btnNextQuestion.gameObject.SetActive(!isLast);

        if (btnViewResult != null)
            btnViewResult.gameObject.SetActive(isLast);

        waitingForModal = false;
    }

    public void SetTimerEnabled(bool enabled)
    {
        useTimer = enabled;

        if (!useTimer)
        {
            timerRunning = false;
            currentQuestionTime = 0f;

            if (timerText != null)
            {
                timerText.gameObject.SetActive(false);
                timerText.text = "";
            }
        }
        else
        {
            if (timerText != null)
            {
                timerText.gameObject.SetActive(true);
                timerText.text = Mathf.CeilToInt(questionTimeLimit).ToString();
            }
        }
    }

    public void SetQuestionTimerDuration(float seconds)
    {
        questionTimeLimit = seconds;

        if (useTimer && timerText != null)
            timerText.text = Mathf.CeilToInt(questionTimeLimit).ToString();
    }

    private void SetupButtons()
    {
        if (answerModal != null)
            answerModal.SetActive(false);

        if (resultModal != null)
            resultModal.SetActive(false);

        if (reviewAnswerModal != null)
            reviewAnswerModal.SetActive(false);

        if (btnNextQuestion != null)
        {
            btnNextQuestion.onClick.RemoveAllListeners();
            btnNextQuestion.onClick.AddListener(NextQuestion);
        }

        if (btnViewResult != null)
        {
            btnViewResult.onClick.RemoveAllListeners();
            btnViewResult.onClick.AddListener(OpenResultModal);
        }

        if (btnRetakeQuiz != null)
        {
            btnRetakeQuiz.onClick.RemoveAllListeners();
            btnRetakeQuiz.onClick.AddListener(RetakeQuiz);
        }

        if (btnReviewAnswer != null)
        {
            btnReviewAnswer.onClick.RemoveAllListeners();
            btnReviewAnswer.onClick.AddListener(OpenReviewAnswerModal);
        }

        if (btnView3D != null)
        {
            btnView3D.onClick.RemoveAllListeners();
            btnView3D.onClick.AddListener(View3D);
        }

        if (btnCloseReview != null)
        {
            btnCloseReview.onClick.RemoveAllListeners();
            btnCloseReview.onClick.AddListener(CloseReviewAnswerModal);
        }
    }

    private void BuildRandomQuiz()
    {
        activeQuizQuestions.Clear();
        reviewEntries.Clear();

        List<QuizQuestion> shuffled = new List<QuizQuestion>(questions);
        ShuffleQuestions(shuffled);

        int count = Mathf.Min(maxQuestionsPerQuiz, shuffled.Count);
        for (int i = 0; i < count; i++)
            activeQuizQuestions.Add(shuffled[i]);

        currentQuestionIndex = 0;
        score = 0;

        UpdateProgressColor();

        if (progressFillImage != null)
            progressFillImage.color = targetProgressColor;
    }

    private void ShuffleQuestions(List<QuizQuestion> list)
    {
        for (int i = 0; i < list.Count; i++)
        {
            int randomIndex = Random.Range(i, list.Count);
            (list[i], list[randomIndex]) = (list[randomIndex], list[i]);
        }
    }

    private void LoadQuestion()
    {
        if (activeQuizQuestions.Count == 0 || currentQuestionIndex >= activeQuizQuestions.Count)
            return;

        QuizQuestion q = activeQuizQuestions[currentQuestionIndex];

        isAnswered = false;
        waitingForModal = false;
        selectedAnswerIndex = -1;
        lastPressedAnswerIndex = -1;
        lastPressedTime = -999f;

        if (questionText != null)
            questionText.text = q.question;

        if (progressText != null)
            progressText.text = $"{currentQuestionIndex + 1} out of {activeQuizQuestions.Count}";

        if (progressSlider != null)
        {
            progressSlider.maxValue = activeQuizQuestions.Count;
            progressSlider.value = currentQuestionIndex + 1;
        }

        if (answerA != null) answerA.Setup(this, 0, q.choiceA);
        if (answerB != null) answerB.Setup(this, 1, q.choiceB);
        if (answerC != null) answerC.Setup(this, 2, q.choiceC);
        if (answerD != null) answerD.Setup(this, 3, q.choiceD);

        SetAllAnswersInteractable(true);

        if (answerModal != null)
            answerModal.SetActive(false);

        StartQuestionTimer();
    }

    private void StartQuestionTimer()
    {
        if (!useTimer)
        {
            timerRunning = false;

            if (timerText != null)
            {
                timerText.gameObject.SetActive(false);
                timerText.text = "";
            }

            return;
        }

        currentQuestionTime = questionTimeLimit;
        timerRunning = true;

        if (timerText != null)
        {
            timerText.gameObject.SetActive(true);
            timerText.text = Mathf.CeilToInt(currentQuestionTime).ToString();
        }
    }

    public void RestartTimerForCurrentQuestion()
    {
        if (!useTimer)
            return;

        currentQuestionTime = questionTimeLimit;
        timerRunning = true;

        if (timerText != null)
        {
            timerText.gameObject.SetActive(true);
            timerText.text = Mathf.CeilToInt(currentQuestionTime).ToString();
        }
    }


    public void OnAnswerPressed(QuizAnswerButton pressedButton)
    {
        if (pressedButton == null || isAnswered || waitingForModal)
            return;

        int pressedIndex = pressedButton.answerIndex;
        float now = Time.time;

        bool isDoubleTap =
            pressedIndex == lastPressedAnswerIndex &&
            (now - lastPressedTime) <= doubleTapThreshold;

        if (selectedAnswerIndex != pressedIndex)
        {
            selectedAnswerIndex = pressedIndex;
            HighlightSelectedOnly(pressedIndex);

            lastPressedAnswerIndex = pressedIndex;
            lastPressedTime = now;
            return;
        }

        if (isDoubleTap)
        {
            SubmitAnswer(pressedIndex);
            return;
        }

        lastPressedAnswerIndex = pressedIndex;
        lastPressedTime = now;
    }

    private void HighlightSelectedOnly(int selectedIndex)
    {
        for (int i = 0; i < answerButtons.Length; i++)
        {
            if (answerButtons[i] == null)
                continue;

            if (i == selectedIndex)
                answerButtons[i].SetSelected();
            else
                answerButtons[i].SetNormal();
        }
    }

    private void SubmitAnswer(int chosenIndex)
    {
        timerRunning = false;

        if (currentQuestionIndex >= activeQuizQuestions.Count)
            return;

        isAnswered = true;
        waitingForModal = true;

        QuizQuestion q = activeQuizQuestions[currentQuestionIndex];
        int correctIndex = q.correctAnswerIndex;

        bool isCorrect = chosenIndex == correctIndex;
        if (isCorrect)
            score++;

        reviewEntries.Add(new ReviewAnswerEntry
        {
            question = q.question,
            yourAnswer = GetFormattedAnswer(q, chosenIndex),
            correctAnswer = GetFormattedAnswer(q, correctIndex),
            isCorrect = isCorrect
        });

        for (int i = 0; i < answerButtons.Length; i++)
        {
            if (answerButtons[i] == null)
                continue;

            if (i == correctIndex)
                answerButtons[i].SetCorrect();
            else if (i == chosenIndex && chosenIndex != correctIndex)
                answerButtons[i].SetWrong();
            else
                answerButtons[i].SetNormal();
        }

        SetAllAnswersInteractable(false);
        UpdateProgressColor();

        StartCoroutine(ShowAnswerModalAfterDelay(q, correctIndex));
    }

    private IEnumerator ShowAnswerModalAfterDelay(QuizQuestion q, int correctIndex)
    {
        yield return new WaitForSeconds(answerRevealDelay);

        if (answerModal != null)
            answerModal.SetActive(true);

        if (modalQuestionText != null)
            modalQuestionText.text = q.question;

        if (modalAnswerText != null)
            modalAnswerText.text = GetFormattedAnswer(q, correctIndex);

        if (modalTipText != null)
            modalTipText.text = q.helpfulTip;

        bool isLast = IsLastQuestion;

        if (btnNextQuestion != null)
            btnNextQuestion.gameObject.SetActive(!isLast);

        if (btnViewResult != null)
            btnViewResult.gameObject.SetActive(isLast);

        waitingForModal = false;
    }

    private string GetFormattedAnswer(QuizQuestion q, int answerIndex)
    {
        string answer = answerIndex switch
        {
            0 => q.choiceA,
            1 => q.choiceB,
            2 => q.choiceC,
            3 => q.choiceD,
            _ => ""
        };

        string letter = answerIndex switch
        {
            0 => "A.",
            1 => "B.",
            2 => "C.",
            3 => "D.",
            _ => ""
        };

        return $"{letter} {answer}";
    }

    private void UpdateProgressColor()
    {
        int s = score;

        if (s <= 2)
            targetProgressColor = colorRed;
        else if (s <= 5)
            targetProgressColor = colorOrange;
        else if (s <= 8)
            targetProgressColor = colorBlue;
        else
            targetProgressColor = colorGreen;
    }

    public void NextQuestion()
    {
        if (!isAnswered)
            return;

        if (IsLastQuestion)
        {
            OpenResultModal();
            return;
        }

        currentQuestionIndex++;
        LoadQuestion();
    }

    public void OpenResultModal()
    {
        if (answerModal != null)
            answerModal.SetActive(false);

        if (resultModal != null)
            resultModal.SetActive(true);

        if (resultScoreText != null)
            resultScoreText.text = $"{score} out of {activeQuizQuestions.Count}";

        if (resultLevelText != null)
            resultLevelText.text = GetResultLevelText(score, activeQuizQuestions.Count);

        StartCoroutine(AnimateResultSlider());
    }

    private IEnumerator AnimateResultSlider()
    {
        if (resultSlider == null)
            yield break;

        resultSlider.minValue = 0;
        resultSlider.maxValue = activeQuizQuestions.Count;
        resultSlider.value = 0;

        if (resultFillImage != null)
            resultFillImage.color = colorRed;

        float timer = 0f;
        float targetValue = score;

        Color finalColor = GetColorForScore(score);

        while (timer < resultSliderAnimDuration)
        {
            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / resultSliderAnimDuration);

            // slowmo-like easing
            float eased = Mathf.SmoothStep(0f, 1f, t);

            resultSlider.value = Mathf.Lerp(0f, targetValue, eased);

            if (resultFillImage != null)
                resultFillImage.color = Color.Lerp(colorRed, finalColor, eased);

            yield return null;
        }

        resultSlider.value = targetValue;

        if (resultFillImage != null)
            resultFillImage.color = finalColor;
    }

    private Color GetColorForScore(int s)
    {
        if (s <= 2) return colorRed;
        if (s <= 5) return colorOrange;
        if (s <= 8) return colorBlue;
        return colorGreen;
    }

    private string GetResultLevelText(int s, int total)
    {
        if (s <= 2) return "Needs Review";
        if (s <= 5) return "Fair Knowledge";
        if (s <= 8) return "Good Progress";
        return "Excellent Understanding";
    }

    public void RetakeQuiz()
    {
        if (resultModal != null)
            resultModal.SetActive(false);

        if (reviewAnswerModal != null)
            reviewAnswerModal.SetActive(false);

        BuildRandomQuiz();
        LoadQuestion();
    }

    public void OpenReviewAnswerModal()
    {
        if (reviewAnswerModal != null)
            reviewAnswerModal.SetActive(true);

        RebuildReviewAnswerList();
    }

    public void CloseReviewAnswerModal()
    {
        if (reviewAnswerModal != null)
            reviewAnswerModal.SetActive(false);
    }

    private void RebuildReviewAnswerList()
    {
        if (reviewAnswerContent == null || reviewAnswerItemPrefab == null)
            return;

        for (int i = reviewAnswerContent.childCount - 1; i >= 0; i--)
            Destroy(reviewAnswerContent.GetChild(i).gameObject);

        foreach (ReviewAnswerEntry entry in reviewEntries)
        {
            GameObject item = Instantiate(reviewAnswerItemPrefab, reviewAnswerContent);

            TMP_Text[] texts = item.GetComponentsInChildren<TMP_Text>(true);

            foreach (TMP_Text txt in texts)
            {
                if (txt.name == "TxtQuestion")
                    txt.text = entry.question;
                else if (txt.name == "TxtYourAnswer")
                    txt.text = "Your Answer: " + entry.yourAnswer;
                else if (txt.name == "TxtCorrectAnswer")
                    txt.text = "Correct Answer: " + entry.correctAnswer;
                else if (txt.name == "TxtStatus")
                    txt.text = entry.isCorrect ? "Correct" : "Wrong";
            }
        }
    }

    public void View3D()
    {
        SceneManager.LoadScene(viewerSceneName);
    }

    private void SetAllAnswersInteractable(bool value)
    {
        foreach (QuizAnswerButton btn in answerButtons)
        {
            if (btn != null)
                btn.SetInteractable(value);
        }
    }
}