using UnityEngine;
using UnityEngine.UI;

public class AlarmFlash : MonoBehaviour
{
    public enum FlashTarget { UIImage, SpriteRenderer }

    [Header("Target")]
    [SerializeField] private FlashTarget target = FlashTarget.UIImage;
    [SerializeField] private Image           uiImage;
    [SerializeField] private SpriteRenderer  spriteRenderer;

    [Header("Flash Settings")]
    [SerializeField] private Color  flashColor     = new Color(1f, 0f, 0f, 0.25f);
    [SerializeField] private Color  offColor       = new Color(1f, 0f, 0f, 0f);
    [SerializeField] private float  flashSpeed     = 2.5f;
    [Tooltip("If true, flash speed increases when timer is critical.")]
    [SerializeField] private bool   intensifyOnCritical = true;

    [Header("Auto-trigger on phase")]
    [SerializeField] private bool   autoStart      = true;
    [SerializeField] private GamePhase startPhase  = GamePhase.ControlRoom;
    [SerializeField] private GamePhase stopPhase   = GamePhase.Win;

    // ── Runtime ─────────────────────────────────────────────

    private bool  _isFlashing = false;
    private float _flashTimer = 0f;
    private float _currentSpeed;

    // ── Lifecycle ───────────────────────────────────────────

    private void Awake()
    {
        _currentSpeed = flashSpeed;

        // Auto-resolve component if not assigned
        if (target == FlashTarget.UIImage && uiImage == null)
            uiImage = GetComponent<Image>();
        if (target == FlashTarget.SpriteRenderer && spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        SetColor(offColor);
    }

    private void OnEnable()
    {
        EventBus.Subscribe<PhaseChangedEvent>(OnPhaseChanged);
        EventBus.Subscribe<TimerWarningEvent>(OnTimerWarning);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<PhaseChangedEvent>(OnPhaseChanged);
        EventBus.Unsubscribe<TimerWarningEvent>(OnTimerWarning);
    }

    // ── EventBus ────────────────────────────────────────────

    private void OnPhaseChanged(PhaseChangedEvent e)
    {
        if (!autoStart) return;
        if (e.NewPhase == startPhase) StartFlashing();
        if (e.NewPhase == stopPhase  || e.NewPhase == GamePhase.Fail) StopFlashing();
    }

    private void OnTimerWarning(TimerWarningEvent e)
    {
        if (intensifyOnCritical)
            _currentSpeed = flashSpeed * 2f;
    }

    // ── Public API ──────────────────────────────────────────

    public void StartFlashing()
    {
        _isFlashing = true;
    }

    public void StopFlashing()
    {
        _isFlashing = false;
        SetColor(offColor);
    }

    // ── Update ──────────────────────────────────────────────

    private void Update()
    {
        if (!_isFlashing) return;

        _flashTimer += Time.deltaTime * _currentSpeed;
        float t      = (Mathf.Sin(_flashTimer) + 1f) * 0.5f; // 0..1
        SetColor(Color.Lerp(offColor, flashColor, t));
    }

    private void SetColor(Color c)
    {
        if (target == FlashTarget.UIImage && uiImage != null)
            uiImage.color = c;
        else if (target == FlashTarget.SpriteRenderer && spriteRenderer != null)
            spriteRenderer.color = c;
    }
}
