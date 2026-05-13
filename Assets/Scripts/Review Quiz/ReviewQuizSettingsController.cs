using UnityEngine;
using UnityEngine.UI;

public class ReviewQuizSettingsController : MonoBehaviour
{
    [Header("UI References")]
    public GameObject settingsModal;
    public Toggle toggleTimer;
    public GameObject timerOptionsRoot;

    public Button btn10s;
    public Button btn15s;
    public Button btn20s;
    public Button btnSetTimer;

    [Header("Quiz Manager")]
    public ReviewQuizManager reviewQuizManager;

    private float pendingSelectedTime = 15f;

    private void Start()
    {
        if (toggleTimer != null)
        {
            toggleTimer.isOn = false; // default OFF
            toggleTimer.onValueChanged.AddListener(OnToggleTimerChanged);
        }

        if (btn10s != null)
            btn10s.onClick.AddListener(() => SelectTime(10f));

        if (btn15s != null)
            btn15s.onClick.AddListener(() => SelectTime(15f));

        if (btn20s != null)
            btn20s.onClick.AddListener(() => SelectTime(20f));

        if (btnSetTimer != null)
            btnSetTimer.onClick.AddListener(ApplyTimerSetting);

        pendingSelectedTime = 15f;

        if (reviewQuizManager != null)
            reviewQuizManager.SetTimerEnabled(false);

        UpdateTimerOptionsVisibility();
    }

    public void OpenSettings()
    {
        if (settingsModal != null)
            settingsModal.SetActive(true);
    }

    public void CloseSettings()
    {
        if (settingsModal != null)
            settingsModal.SetActive(false);
    }

    private void OnToggleTimerChanged(bool isOn)
    {
        UpdateTimerOptionsVisibility();

        if (reviewQuizManager != null)
            reviewQuizManager.SetTimerEnabled(isOn);
    }

    private void UpdateTimerOptionsVisibility()
    {
        if (timerOptionsRoot != null)
            timerOptionsRoot.SetActive(toggleTimer != null && toggleTimer.isOn);
    }

    private void SelectTime(float seconds)
    {
        pendingSelectedTime = seconds;
        Debug.Log("Selected timer: " + pendingSelectedTime + " seconds");
    }

    private void ApplyTimerSetting()
    {
        if (reviewQuizManager == null)
            return;

        bool timerEnabled = toggleTimer != null && toggleTimer.isOn;

        reviewQuizManager.SetQuestionTimerDuration(pendingSelectedTime);
        reviewQuizManager.SetTimerEnabled(timerEnabled);

        if (timerEnabled)
            reviewQuizManager.RestartTimerForCurrentQuestion();

        Debug.Log("Timer Applied | Enabled: " + timerEnabled + " | Seconds: " + pendingSelectedTime);

        CloseSettings();
    }
}