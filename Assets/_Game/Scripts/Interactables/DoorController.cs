using UnityEngine;

public class DoorController : MonoBehaviour, IInteractable
{
    [Header("Configuration")]
    [Tooltip("Unique name for this door, used in events. E.g. 'door_lab', 'door_powerroom'.")]
    [SerializeField] private string doorId = "door_unnamed";
    [SerializeField] private GamePhase requiredPhase = GamePhase.Lab;
    [SerializeField] private string lockedMessage = "Access Denied: Complete current objectives.";

    [Header("Visuals & Physics")]
    [SerializeField] private GameObject doorVisuals;
    [SerializeField] private Collider2D doorCollider;

    private bool _isOpen = false;

    // ── Lifecycle ───────────────────────────────────────────

    private void OnEnable()  => EventBus.Subscribe<PhaseChangedEvent>(OnPhaseChanged);
    private void OnDisable() => EventBus.Unsubscribe<PhaseChangedEvent>(OnPhaseChanged);

    private void Start()
    {
        // In case game starts in a later phase (e.g. during testing)
        if (GameManager.Instance.IsAtLeastInPhase(requiredPhase))
            OpenDoor();
    }

    // ── EventBus Listener ───────────────────────────────────

    private void OnPhaseChanged(PhaseChangedEvent e)
    {
        if (!_isOpen && e.NewPhase >= requiredPhase)
            OpenDoor();
    }

    // ── IInteractable ───────────────────────────────────────

    public void Interact()
    {
        if (_isOpen) return;

        if (CanInteract())
            OpenDoor();
        else
            Debug.Log($"[Door {doorId}] {lockedMessage}");
            // TODO: Route this to your UI notification system
    }

    public bool CanInteract() => !_isOpen && GameManager.Instance.IsAtLeastInPhase(requiredPhase);

    public string GetPromptText() => _isOpen ? "" : "Open Door";

    // ── Open Logic ──────────────────────────────────────────

    public void OpenDoor()
    {
        if (_isOpen) return;
        _isOpen = true;

        if (doorVisuals)  doorVisuals.SetActive(false);
        if (doorCollider) doorCollider.enabled = false;

        EventBus.Publish(new DoorOpenedEvent { DoorId = doorId });
        Debug.Log($"[Door] '{doorId}' opened.");
    }

    public void CloseDoor()
    {
        if (!_isOpen) return;
        _isOpen = false;

        if (doorVisuals)  doorVisuals.SetActive(true);
        if (doorCollider) doorCollider.enabled = true;

        EventBus.Publish(new DoorClosedEvent { DoorId = doorId });
        Debug.Log($"[Door] '{doorId}' closed.");
    }
}