using UnityEngine;
using UnityEngine.Events;

public class RemoteController : MonoBehaviour, IInteractable
{
    [Header("Item Data")]
    [Tooltip("InventoryItemData SO with itemId = 'remote_controller'")]
    [SerializeField] private InventoryItemData itemData;

    [Header("Phase Gate")]
    [SerializeField] private bool      requiresPhase = true;
    [SerializeField] private GamePhase requiredPhase = GamePhase.Lab;

    [Header("Prompt UI")]
    [SerializeField] private GameObject promptObject;

    // ── IInteractable ───────────────────────────────────────

    public void Interact()
    {
        if (!CanInteract()) return;
        PlayerInventory.Instance.CollectItem(itemData);
        // ItemPickedUpEvent is published by PlayerInventory.CollectItem
        Destroy(gameObject);
    }

    public bool CanInteract()
    {
        if (itemData == null) return false;
        if (requiresPhase && !GameManager.Instance.IsAtLeastInPhase(requiredPhase)) return false;
        return true;
    }

    public string GetPromptText() => "Press E to Pick Up Remote Controller";

    // ── Trigger Zone ─────────────────────────────────────────

    private void Start()
    {
        if (promptObject) promptObject.SetActive(false);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player") && promptObject) promptObject.SetActive(true);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player") && promptObject) promptObject.SetActive(false);
    }
}
