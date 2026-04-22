using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MissionTimer : MonoBehaviour
{
    public static MissionTimer Instance { get; private set; }

    [Header("Settings")]
    [Tooltip("Total mission time in seconds. 600 = 10 minutes.")]
    [SerializeField] private float totalSeconds = 600f;

    [Tooltip("Seconds remaining when yellow warning triggers.")]
    [SerializeField] private float warningThreshold = 30f;

    [Tooltip("Seconds remaining when red critical triggers.")]
    [SerializeField] private float criticalThreshold = 15f;

    [Tooltip("If true, timer pauses while player is frozen (dialogue, questions, zoom). " +
             "Set false for harder mode — radiation doesn't wait.")]
    [SerializeField] private bool pauseWhileFrozen = true;

    [Header("UI")]
    [SerializeField] private TextMeshProUGUI timerText;
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color warningColor = Color.yellow;
    [SerializeField] private Color criticalColor = Color.red;

    // ── Runtime ─────────────────────────────────────────────

    private float _remaining;
    private bool _isRunning = false;
    private bool _isFrozen = false;
    private bool _warningFired = false;

    public float RemainingSeconds => _remaining;
    public bool IsRunning => _isRunning;

    [SerializeField] private GameObject LosePNL;

    // ── Lifecycle ───────────────────────────────────────────

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void OnEnable()
    {
        EventBus.Subscribe<PhaseChangedEvent>(OnPhaseChanged);
        EventBus.Subscribe<PlayerFrozenEvent>(OnPlayerFrozen);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<PhaseChangedEvent>(OnPhaseChanged);
        EventBus.Unsubscribe<PlayerFrozenEvent>(OnPlayerFrozen);
    }

    // ── EventBus Handlers ───────────────────────────────────

    private void OnPhaseChanged(PhaseChangedEvent e)
    {
        switch (e.NewPhase)
        {
            case GamePhase.ControlRoom:
                StartTimer();
                break;

            case GamePhase.Win:
                StopTimer();
                break;

            case GamePhase.Fail:
                StopTimer();
                if (LosePNL != null) LosePNL.SetActive(true);
                break;
        }
    }

    private void OnPlayerFrozen(PlayerFrozenEvent e)
    {
        _isFrozen = e.IsFrozen;
    }

    // ── Public API ──────────────────────────────────────────

    public void StartTimer()
    {
        _remaining = totalSeconds;
        _isRunning = true;
        _warningFired = false;
        UpdateTimerUI();

        Debug.Log($"[MissionTimer] ⏱ Started. {totalSeconds}s on the clock.");
    }

    public void StopTimer()
    {
        _isRunning = false;
    }

    public void AddTime(float seconds)
    {
        _remaining = Mathf.Min(_remaining + seconds, totalSeconds);
    }

    // ── Tick ────────────────────────────────────────────────

    private void Update()
    {
        if (!_isRunning) return;
        if (pauseWhileFrozen && _isFrozen) return;

        _remaining -= Time.deltaTime;

        if (!_warningFired && _remaining <= warningThreshold)
        {
            _warningFired = true;
            EventBus.Publish(new TimerWarningEvent { RemainingSeconds = _remaining });
            Debug.Log($"[MissionTimer]  Warning! {Mathf.CeilToInt(_remaining)}s left.");
        }

        if (_remaining <= 0f)
        {
            _remaining = 0f;
            _isRunning = false;
            UpdateTimerUI();

            EventBus.Publish(new MissionFailedEvent());
            
            // Trigger delayed death so player sees the timer at 00:00 for a moment
            if (PlayerHealth.Instance != null)
                PlayerHealth.Instance.DieWithDelay(1.0f);
            else
                GameManager.Instance.FailGame();

            Debug.Log("[MissionTimer]  Time expired. Mission failed.");
            return;
        }

        UpdateTimerUI();
    }

    // ── UI ──────────────────────────────────────────────────

    public void Reset()
    {
        if (Application.isPlaying)
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }

    private void UpdateTimerUI()
    {
        if (timerText == null) return;

        int minutes = Mathf.FloorToInt(_remaining / 60f);
        int seconds = Mathf.FloorToInt(_remaining % 60f);
        timerText.text = $"{minutes:00}:{seconds:00}";

        if (_remaining <= criticalThreshold) timerText.color = criticalColor;
        else if (_remaining <= warningThreshold) timerText.color = warningColor;
        else timerText.color = normalColor;
    }
}