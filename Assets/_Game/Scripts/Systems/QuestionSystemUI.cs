using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using System.Collections.Generic;

public class QuestionSystemUI : MonoBehaviour
{
    public static QuestionSystemUI Instance { get; private set; }

    [Header("Panel")]
    [SerializeField] private GameObject questionPanel;

    [Header("Text")]
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI questionText;
    [SerializeField] private TextMeshProUGUI feedbackText;
    [SerializeField] private TextMeshProUGUI scoreText;

    [Header("Answer Buttons (assign all 4)")]
    [SerializeField] private Button[] answerButtons = new Button[4];
    [SerializeField] private TextMeshProUGUI[] answerLabels = new TextMeshProUGUI[4];

    [Header("Control Buttons")]
    [SerializeField] private Button continueButton;
    [SerializeField] private Button exitButton;
    [SerializeField] private Button retryButton;

    [Header("Colors")]
    [SerializeField] private Color correctColor = new Color(0.2f, 0.8f, 0.2f);
    [SerializeField] private Color wrongColor   = new Color(0.9f, 0.2f, 0.2f);
    [SerializeField] private Color defaultColor = Color.white;

    [Header("Answer Reveal")]
    [Tooltip("OFF (default): wrong answer shows your pick in red only — correct answer stays hidden.\n" +
             "ON: wrong answer also highlights the correct answer in green (educational mode).")]
    [SerializeField] private bool showCorrectAnswerOnWrong = false;

    /// <summary>Toggle at runtime if needed.</summary>
    public bool ShowCorrectOnWrong
    {
        get => showCorrectAnswerOnWrong;
        set => showCorrectAnswerOnWrong = value;
    }

    [Header("Passing Threshold")]
    [Range(0, 100)]
    [SerializeField] private int passingScorePercent = 100;

    // ── Public state ────────────────────────────────────────
    public bool IsPanelOpen => questionPanel != null && questionPanel.activeSelf;

    // ── Progress Saving ─────────────────────────────────────
    private readonly Dictionary<string, int> _savedIndex   = new();
    private readonly Dictionary<string, int> _savedScore   = new();
    private readonly Dictionary<string, int> _savedCorrect = new();

    // ── Runtime ─────────────────────────────────────────────
    private QuestionSet      _currentSet;
    private int              _currentIndex;
    private int              _score;
    private int              _correctCount;
    private Action<int, int> _onComplete;

    // ── Lifecycle ───────────────────────────────────────────

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        questionPanel.SetActive(false);

        continueButton.onClick.AddListener(OnContinueClicked);
        exitButton.onClick.AddListener(OnExitClicked);
        retryButton.onClick.AddListener(OnRetryClicked);

        ShowControlButtons(false, false, false);
    }

    private void PlayButtonClickSound()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX("button_click");
    }

    private void PlayCorrectSound()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX("correct");
    }

    private void PlayIncorrectSound()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX("incorrect");
    }

    // ── Public API ──────────────────────────────────────────

    public void StartQuestionSet(QuestionSet set, Action<int, int> onComplete = null)
    {
        if (set == null || set.questions == null || set.questions.Count == 0)
        {
            Debug.LogWarning("[QuestionSystemUI] QuestionSet is null or empty.");
            onComplete?.Invoke(0, 0);
            return;
        }

        _currentSet   = set;
        _onComplete   = onComplete;

        string id     = set.questionSetId;
        _currentIndex = _savedIndex.GetValueOrDefault(id, 0);
        _score        = _savedScore.GetValueOrDefault(id, 0);
        _correctCount = _savedCorrect.GetValueOrDefault(id, 0);

        if (_currentIndex == int.MaxValue)
        {
            Debug.Log($"[QuestionSystemUI] '{id}' already completed.");
            _onComplete?.Invoke(_score, _correctCount);
            return;
        }

        questionPanel.SetActive(true);
        ShowCurrentQuestion();
    }

    public bool IsSetComplete(string questionSetId)
        => _savedIndex.GetValueOrDefault(questionSetId, 0) == int.MaxValue;

    // ── Question Flow ────────────────────────────────────────

    private void ShowCurrentQuestion()
    {
        if (_currentIndex >= _currentSet.questions.Count)
        {
            FinishSet();
            return;
        }

        QuestionData q = _currentSet.questions[_currentIndex];

        if (titleText) titleText.text = _currentSet.title;
        if (scoreText) scoreText.text = $"Score: {_score}";
        questionText.text = $"Q{_currentIndex + 1}/{_currentSet.questions.Count}:  {q.questionText}";

        feedbackText.gameObject.SetActive(false);
        ShowControlButtons(false, true, false);

        for (int i = 0; i < answerButtons.Length; i++)
        {
            bool hasAnswer = i < q.answers.Length && !string.IsNullOrEmpty(q.answers[i]);
            answerButtons[i].gameObject.SetActive(hasAnswer);
            if (!hasAnswer) continue;

            answerLabels[i].text          = q.answers[i];
            answerButtons[i].image.color  = defaultColor;
            answerButtons[i].interactable = true;

            int captured = i;
            answerButtons[i].onClick.RemoveAllListeners();
            answerButtons[i].onClick.AddListener(() => OnAnswerSelected(captured));
        }
    }

    private void OnAnswerSelected(int selectedIndex)
    {
        QuestionData q = _currentSet.questions[_currentIndex];
        bool isCorrect = selectedIndex == q.correctAnswerIndex;

        foreach (var btn in answerButtons) btn.interactable = false;

        // ── Color feedback ────────────────────────────────────
        for (int i = 0; i < answerButtons.Length; i++)
        {
            if (!answerButtons[i].gameObject.activeSelf) continue;

            if (i == selectedIndex && isCorrect)
            {
                // Correct pick → always green
                answerButtons[i].image.color = correctColor;
            }
            else if (i == selectedIndex && !isCorrect)
            {
                // Wrong pick → always red
                answerButtons[i].image.color = wrongColor;
            }
            else if (i == q.correctAnswerIndex && !isCorrect && showCorrectAnswerOnWrong)
            {
                // Reveal correct only when showCorrectAnswerOnWrong is ON
                answerButtons[i].image.color = correctColor;
            }
            // All other buttons: stay defaultColor
        }

        if (isCorrect)
        {
            _score        += q.pointValue;
            _correctCount++;
            feedbackText.text  = $"Correct!\n\n{q.explanationText}";
            feedbackText.color = correctColor;
            ShowControlButtons(true, true, false);
            PlayCorrectSound();
        }
        else
        {
            // Show explanation even on wrong — educational value regardless of reveal setting
            feedbackText.text  = showCorrectAnswerOnWrong
                ? $"Incorrect.\n\n{q.explanationText}"
                : $"Incorrect. Try again.";
            feedbackText.color = wrongColor;
            ShowControlButtons(false, true, true);
            PlayIncorrectSound();
        }

        feedbackText.gameObject.SetActive(true);
        if (scoreText) scoreText.text = $"Score: {_score}";

        SaveProgress();
    }

    private void OnContinueClicked()
    {
        PlayButtonClickSound();
        _currentIndex++;
        SaveProgress();
        ShowCurrentQuestion();
    }

    private void OnRetryClicked()
    {
        PlayButtonClickSound();
        // Reset answer button colors before replaying
        ShowCurrentQuestion();
    }

    private void OnExitClicked()
    {
        PlayButtonClickSound();
        SaveProgress();
        questionPanel.SetActive(false);

        if (ZoomController.Instance != null)
            ZoomController.Instance.ZoomOut();
    }

    private void FinishSet()
    {
        SaveProgress(markComplete: true);
        questionPanel.SetActive(false);

        float pct   = (float)_correctCount / _currentSet.questions.Count * 100f;
        bool passed = pct >= passingScorePercent;

        if (_currentSet.advancesPhaseOnComplete)
        {
            if (passed)
                GameManager.Instance.CompletePhase(_currentSet.phaseOnComplete);
            else
                Debug.Log($"[QuestionSystemUI] Score too low ({pct:0}%). Need {passingScorePercent}%.");
        }

        EventBus.Publish(new QuestionSetCompletedEvent
        {
            QuestionSetId = _currentSet.questionSetId,
            Score         = _score,
            CorrectCount  = _correctCount,
            TotalCount    = _currentSet.questions.Count,
            AllCorrect    = _correctCount == _currentSet.questions.Count
        });

        _onComplete?.Invoke(_score, _correctCount);
    }

    // ── Helpers ─────────────────────────────────────────────

    private void ShowControlButtons(bool showContinue, bool showExit, bool showRetry)
    {
        continueButton.gameObject.SetActive(showContinue);
        exitButton.gameObject.SetActive(showExit);
        retryButton.gameObject.SetActive(showRetry);
    }

    private void SaveProgress(bool markComplete = false)
    {
        string id         = _currentSet.questionSetId;
        _savedIndex[id]   = markComplete ? int.MaxValue : _currentIndex;
        _savedScore[id]   = _score;
        _savedCorrect[id] = _correctCount;
    }
}