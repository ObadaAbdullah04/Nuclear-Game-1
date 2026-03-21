using UnityEngine;
using System;
using System.Collections;
using UnityEngine.InputSystem;

public class ZoomController : MonoBehaviour
{
    public static ZoomController Instance { get; private set; }

    [Header("Camera")]
    [Tooltip("Leave null to auto-find Camera.main")]
    [SerializeField] private Camera gameCamera;

    [Header("Zoom Settings")]
    [SerializeField] private float zoomSpeed     = 4f;
    [SerializeField] private float snapThreshold = 0.05f;

    [Header("Default Ortho Size")]
    [Tooltip("Match your Camera's normal Orthographic Size exactly.")]
    [SerializeField] private float defaultOrthoSize = 5f;

    [Header("Exit Prompt UI")]
    [Tooltip("'Press E to Exit' shown while zoomed in, no questions open.")]
    [SerializeField] private GameObject exitPromptUI;

    // ── Runtime ─────────────────────────────────────────────

    private Transform _cameraParent;
    private Vector3   _cameraLocalPos;
    private bool      _isZoomed     = false;
    private bool      _isZoomingOut = false;
    private Coroutine _activeCoroutine;
    private PlayerControls _controls;

    public bool IsZoomed => _isZoomed;

    // ── Lifecycle ───────────────────────────────────────────

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        if (gameCamera == null) gameCamera = Camera.main;
        _controls = new PlayerControls();
    }

    private void Start()
    {
        _cameraParent   = gameCamera.transform.parent;
        _cameraLocalPos = gameCamera.transform.localPosition;

        ForceHidePrompt();
    }

    private void OnEnable()
    {
        _controls.Player.Enable();
        EventBus.Subscribe<ZoomRequestedEvent>(OnZoomRequested);
        EventBus.Subscribe<ZoomReleasedEvent>(OnZoomReleased);
        EventBus.Subscribe<PhaseChangedEvent>(OnPhaseChanged);
    }

    private void OnDisable()
    {
        _controls.Player.Disable();
        EventBus.Unsubscribe<ZoomRequestedEvent>(OnZoomRequested);
        EventBus.Unsubscribe<ZoomReleasedEvent>(OnZoomReleased);
        EventBus.Unsubscribe<PhaseChangedEvent>(OnPhaseChanged);
    }

    // ── Update ──────────────────────────────────────────────

    private void Update()
    {
        // Not zoomed, or zooming out → nothing to do
        if (!_isZoomed || _isZoomingOut) return;

        bool questionsOpen = QuestionSystemUI.Instance != null
                             && QuestionSystemUI.Instance.IsPanelOpen;

        bool bookOpen = false; // extend here if InteractiveBook needs to block E

        bool anyPanelOpen = questionsOpen || bookOpen;

        // E to exit only when no panels are blocking
        if (!anyPanelOpen && _controls.Player.Exit.WasPressedThisFrame())
        {
            ZoomOut();
            return; // don't update prompt after calling ZoomOut
        }

        // Prompt visibility
        if (exitPromptUI) exitPromptUI.SetActive(!anyPanelOpen);
    }

    // ── EventBus ────────────────────────────────────────────

    private void OnZoomRequested(ZoomRequestedEvent e)
        => ZoomTo(e.Target.position, e.ZoomSize, e.OnZoomInComplete);

    private void OnZoomReleased(ZoomReleasedEvent _)
        => ZoomOut();

    private void OnPhaseChanged(PhaseChangedEvent e)
    {
        // Force zoom out on game end so player isn't stuck on a close-up
        if ((e.NewPhase == GamePhase.Win || e.NewPhase == GamePhase.Fail) && _isZoomed)
            ZoomOut();
    }

    // ── Public API ──────────────────────────────────────────

    public void ZoomTo(Vector3 worldPosition, float targetSize, Action onComplete = null)
    {
        if (_isZoomed) return;
        _isZoomed     = true;
        _isZoomingOut = false;

        gameCamera.transform.SetParent(null);
        EventBus.Publish(new PlayerFrozenEvent { IsFrozen = true });

        if (_activeCoroutine != null) StopCoroutine(_activeCoroutine);
        _activeCoroutine = StartCoroutine(ZoomInCoroutine(worldPosition, targetSize, onComplete));
    }

    public void ZoomOut()
    {
        if (!_isZoomed || _isZoomingOut) return;

        _isZoomingOut = true;
        ForceHidePrompt(); // hide immediately — don't wait for coroutine

        if (_activeCoroutine != null) StopCoroutine(_activeCoroutine);
        _activeCoroutine = StartCoroutine(ZoomOutCoroutine());
    }

    // ── Coroutines ──────────────────────────────────────────

    private IEnumerator ZoomInCoroutine(Vector3 worldPos, float targetSize, Action onComplete)
    {
        Vector3 targetCamPos = new Vector3(worldPos.x, worldPos.y,
                                           gameCamera.transform.position.z);

        while (true)
        {
            gameCamera.transform.position = Vector3.Lerp(
                gameCamera.transform.position, targetCamPos, Time.deltaTime * zoomSpeed);
            gameCamera.orthographicSize   = Mathf.Lerp(
                gameCamera.orthographicSize, targetSize, Time.deltaTime * zoomSpeed);

            if (Vector3.Distance(gameCamera.transform.position, targetCamPos) < snapThreshold
                && Mathf.Abs(gameCamera.orthographicSize - targetSize) < snapThreshold)
                break;

            yield return null;
        }

        gameCamera.transform.position = targetCamPos;
        gameCamera.orthographicSize   = targetSize;
        onComplete?.Invoke();
    }

    private IEnumerator ZoomOutCoroutine()
    {
        while (true)
        {
            Vector3 targetCamPos = _cameraParent != null
                ? _cameraParent.TransformPoint(_cameraLocalPos)
                : new Vector3(0, 0, gameCamera.transform.position.z);

            gameCamera.transform.position = Vector3.Lerp(
                gameCamera.transform.position, targetCamPos, Time.deltaTime * zoomSpeed);
            gameCamera.orthographicSize   = Mathf.Lerp(
                gameCamera.orthographicSize, defaultOrthoSize, Time.deltaTime * zoomSpeed);

            if (Vector3.Distance(gameCamera.transform.position, targetCamPos) < snapThreshold
                && Mathf.Abs(gameCamera.orthographicSize - defaultOrthoSize) < snapThreshold)
                break;

            yield return null;
        }

        // Re-attach camera
        if (_cameraParent != null)
        {
            gameCamera.transform.SetParent(_cameraParent);
            gameCamera.transform.localPosition = _cameraLocalPos;
        }

        gameCamera.orthographicSize = defaultOrthoSize;

        // Clear flags — order matters
        _isZoomingOut = false;
        _isZoomed     = false;

        ForceHidePrompt();
        EventBus.Publish(new PlayerFrozenEvent { IsFrozen = false });
    }

    // ── Helper ──────────────────────────────────────────────

    private void ForceHidePrompt()
    {
        if (exitPromptUI) exitPromptUI.SetActive(false);
    }
}