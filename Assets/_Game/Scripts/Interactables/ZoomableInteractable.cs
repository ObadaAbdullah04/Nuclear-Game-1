using UnityEngine;
using UnityEngine.Events;

public class ZoomableInteractable : MonoBehaviour, IInteractable
{
    [Header("Prompt")]
    [SerializeField] private string promptVerb = "Examine"; // "Examine", "Use", "Read", etc.

    [Header("Phase Gate")]
    [SerializeField] private bool requiresPhase = false;
    [SerializeField] private GamePhase requiredPhase = GamePhase.Start;

    [Header("Inventory Gate (Optional)")]
    [SerializeField] private bool requiresItem = false;
    [SerializeField] private string requiredItemId = "";
    [SerializeField] private string missingItemMessage = "You need a specific item first.";

    [Header("Zoom")]
    [Tooltip("What to zoom toward. Defaults to this transform if left empty.")]
    [SerializeField] private Transform zoomTarget;
    [SerializeField] private float zoomSize = 2.5f;

    [Header("Questions (Optional)")]
    [Tooltip("Leave null to zoom-only with no questions.")]
    [SerializeField] private QuestionSet questionSet;

    [Header("Interaction Rules")]
    [SerializeField] private bool interactOnce = false;

    [Header("Events")]
    [Tooltip("Fires right when the zoom-in animation is complete.")]
    public UnityEvent OnZoomedIn;
    [Tooltip("Fires after questions are done and zoom-out is complete.")]
    public UnityEvent OnInteractionComplete;

    // ── Runtime ─────────────────────────────────────────────

    private bool _hasInteracted = false;
    private bool _isActive      = false; // True while zoom is ongoing

    private void Awake()
    {
        if (zoomTarget == null) zoomTarget = transform;
    }

    private void OnEnable()  => EventBus.Subscribe<ZoomReleasedEvent>(OnExternalZoomRelease);
    private void OnDisable() => EventBus.Unsubscribe<ZoomReleasedEvent>(OnExternalZoomRelease);

    // ── IInteractable ───────────────────────────────────────

    public void Interact()
    {
        if (!CanInteract()) return;
        if (interactOnce && _hasInteracted) return;

        _hasInteracted = true;
        _isActive      = true;

        ZoomController.Instance.ZoomTo(zoomTarget.position, zoomSize, OnZoomInComplete);
        OnZoomedIn?.Invoke();
    }

    public bool CanInteract()
    {
        // Phase check
        if (requiresPhase && !GameManager.Instance.IsAtLeastInPhase(requiredPhase))
            return false;

        // Inventory check
        if (requiresItem && !PlayerInventory.Instance.HasItem(requiredItemId))
        {
            Debug.Log($"[ZoomableInteractable] {missingItemMessage}");
            return false;
        }

        return true;
    }

    public string GetPromptText()
    {
        if (requiresItem && !PlayerInventory.Instance.HasItem(requiredItemId))
            return missingItemMessage;

        return $"Press E to {promptVerb}";
    }

    // ── Zoom Flow ───────────────────────────────────────────

    // Called by ZoomController when zoom-in lerp is finished
    private void OnZoomInComplete()
    {
        if (questionSet != null)
        {
            // Start questions; zoom out when they finish
            QuestionSystemUI.Instance.StartQuestionSet(questionSet, OnQuestionsDone);
        }
        // If no questions, player presses E (or the exit button) to zoom out
    }

    private void OnQuestionsDone(int score, int correctCount)
    {
        ZoomController.Instance.ZoomOut();
        CompleteInteraction();
    }

    // Called when ZoomReleasedEvent fires (player pressed E to exit manually)
    private void OnExternalZoomRelease(ZoomReleasedEvent e)
    {
        if (!_isActive) return;
        CompleteInteraction();
    }

    private void CompleteInteraction()
    {
        _isActive = false;
        OnInteractionComplete?.Invoke();
    }
}