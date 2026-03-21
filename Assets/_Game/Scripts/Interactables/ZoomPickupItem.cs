using UnityEngine;
using UnityEngine.Events;

public class ZoomPickupItem : MonoBehaviour, IInteractable
{
    [Header("Item")]
    [Tooltip("The InventoryItemData SO for this pickup.")]
    [SerializeField] private InventoryItemData itemData;

    [Header("Phase Gate")]
    [SerializeField] private bool      requiresPhase = true;
    [SerializeField] private GamePhase requiredPhase = GamePhase.Storage;

    [Header("Zoom")]
    [Tooltip("Leave null to zoom to this object's own position.")]
    [SerializeField] private Transform zoomTarget;
    [SerializeField] private float     zoomSize = 2.5f;

    [Header("Questions (Optional)")]
    [Tooltip("Questions shown after zoom-in. Must answer correctly to collect.")]
    [SerializeField] private QuestionSet questionSet;

    [Header("Events")]
    [Tooltip("Fires after item is collected (before object is destroyed).")]
    public UnityEvent OnCollected;

    // ── Runtime ─────────────────────────────────────────────

    private bool _collected = false;

    private void Awake()
    {
        if (zoomTarget == null) zoomTarget = transform;
    }

    // ── IInteractable ───────────────────────────────────────

    public void Interact()
    {
        if (_collected) return;
        if (!CanInteract()) return;

        ZoomController.Instance.ZoomTo(zoomTarget.position, zoomSize, OnZoomedIn);
    }

    public bool CanInteract()
    {
        if (_collected) return false;
        if (requiresPhase && !GameManager.Instance.IsAtLeastInPhase(requiredPhase))
            return false;
        return true;
    }

    public string GetPromptText()
    {
        if (itemData != null) return $"Press E to Examine {itemData.displayName}";
        return "Press E to Examine";
    }

    // ── Zoom Flow ────────────────────────────────────────────

    private void OnZoomedIn()
    {
        if (questionSet != null)
        {
            // Questions must be completed before pickup
            QuestionSystemUI.Instance.StartQuestionSet(questionSet, OnQuestionsDone);
        }
        else
        {
            // No questions — collect immediately on zoom-in complete
            // Player can see the item close-up, then press E to exit which
            // triggers collection via OnExitClicked → ZoomOut → OnZoomOutComplete...
            // Actually for zoom-only: collect on zoom-in, then auto zoom-out
            CollectAndExit();
        }
    }

    private void OnQuestionsDone(int score, int correctCount)
    {
        // QuestionSystemUI already called ZoomOut() or will via exit button.
        // We collect after questions are finished.
        CollectAndExit();
    }

    private void CollectAndExit()
    {
        if (_collected) return;
        _collected = true;

        // Add to inventory
        if (itemData != null)
            PlayerInventory.Instance.CollectItem(itemData);

        OnCollected?.Invoke();

        // Zoom out and then destroy
        ZoomController.Instance.ZoomOut();

        // Destroy after a short delay to let zoom-out start
        Destroy(gameObject, 0.1f);

        Debug.Log($"[ZoomPickupItem] Collected: {itemData?.displayName}");
    }
}