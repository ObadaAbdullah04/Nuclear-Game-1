using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

[RequireComponent(typeof(PlayerMovement))]
public class PlayerInteraction : MonoBehaviour
{
    [Header("Interaction Settings")]
    [SerializeField] private float interactionRange = 1.5f;
    [SerializeField] private LayerMask interactableLayer;

    [Header("Prompt UI")]
    [SerializeField] private TextMeshProUGUI promptLabel;
    [SerializeField] private GameObject promptContainer;

    private PlayerControls _controls;
    private IInteractable  _currentCandidate;
    private bool           _interactionEnabled = true;

    private void Awake() => _controls = new PlayerControls();

    private void OnEnable()
    {
        _controls.Player.Enable();
        EventBus.Subscribe<PlayerFrozenEvent>(OnPlayerFrozen);
    }

    private void OnDisable()
    {
        _controls.Player.Disable();
        EventBus.Unsubscribe<PlayerFrozenEvent>(OnPlayerFrozen);
    }

    private void Update()
    {
        // ── EXIT ZOOM — runs even while frozen ──────────────
        if (_controls.Player.Interact.WasPressedThisFrame())
        {
            if (ZoomController.Instance != null && ZoomController.Instance.IsZoomed)
            {
                // Only exit zoom if no question/book panel is blocking
                bool blocked = (QuestionSystemUI.Instance != null && QuestionSystemUI.Instance.IsPanelOpen);
                if (!blocked)
                {
                    EventBus.Publish(new ZoomReleasedEvent());
                    return;
                }
            }
        }

        // ── NORMAL INTERACT — blocked while frozen ──────────
        if (!_interactionEnabled) return;

        UpdateNearestCandidate();

        if (_controls.Player.Interact.WasPressedThisFrame())
            TryInteract();
    }

    // ── Candidate Detection ─────────────────────────────────

    private void UpdateNearestCandidate()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(
            transform.position, interactionRange, interactableLayer);

        IInteractable closest     = null;
        float         closestDist = float.MaxValue;

        foreach (var hit in hits)
        {
            if (hit == null) continue;

            // Guard: destroyed objects can linger in the overlap results briefly
            var go = hit.gameObject;
            if (go == null) continue;

            var interactable = go.GetComponent<IInteractable>();
            if (interactable == null) continue;

            float dist = Vector2.Distance(transform.position, hit.transform.position);
            if (dist < closestDist)
            {
                closestDist = dist;
                closest     = interactable;
            }
        }

        _currentCandidate = closest;
        UpdatePromptUI();
    }

    // ── Interaction ─────────────────────────────────────────

    private void TryInteract()
    {
        if (_currentCandidate == null) return;

        // Guard against destroyed candidate (e.g. item was just picked up)
        if (_currentCandidate is UnityEngine.Object obj && obj == null)
        {
            _currentCandidate = null;
            UpdatePromptUI();
            return;
        }

        if (!_currentCandidate.CanInteract())
        {
            Debug.Log($"[PlayerInteraction] Cannot interact: " +
                      $"{(_currentCandidate as UnityEngine.Object)?.name}");
            return;
        }

        _currentCandidate.Interact();

        // ✅ FIX: Clear and refresh immediately after interact.
        // Handles the case where the object is Destroy()d inside Interact()
        // (like ItemPickup). Without this, the prompt stays for one extra frame.
        _currentCandidate = null;
        UpdatePromptUI();
    }

    // ── UI Prompt ───────────────────────────────────────────

    private void UpdatePromptUI()
    {
        if (promptContainer == null) return;

        // Null-check: candidate may have been destroyed
        bool hasCandidateObj = _currentCandidate != null
                               && !(_currentCandidate is UnityEngine.Object o && o == null);

        bool showPrompt = hasCandidateObj && _currentCandidate.CanInteract();
        promptContainer.SetActive(showPrompt);

        if (showPrompt && promptLabel != null)
            promptLabel.text = _currentCandidate.GetPromptText();
    }

    // ── Freeze ──────────────────────────────────────────────

    private void OnPlayerFrozen(PlayerFrozenEvent e)
    {
        _interactionEnabled = !e.IsFrozen;

        if (e.IsFrozen)
        {
            // Hide prompt immediately on freeze
            _currentCandidate = null;
            if (promptContainer != null) promptContainer.SetActive(false);
        }
        else
        {
            //  FIX: Force-refresh candidate immediately on unfreeze.
            // Don't wait for the next Update tick.
            UpdateNearestCandidate();
        }
    }

    // ── Gizmo ───────────────────────────────────────────────

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, interactionRange);
    }
}