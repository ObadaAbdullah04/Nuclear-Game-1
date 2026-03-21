using UnityEngine;

public class ItemPickup : MonoBehaviour, IInteractable
{
    [Header("Item Data")]
    [Tooltip("The ScriptableObject defining this item. Create via GammaLeak/Inventory Item.")]
    [SerializeField] private InventoryItemData itemData;

    [Header("Phase Gate (Optional)")]
    [SerializeField] private bool requiresPhase = false;
    [SerializeField] private GamePhase requiredPhase = GamePhase.Start;

    [Header("Prompt UI (Optional)")]
    [SerializeField] private GameObject promptObject;

    // ── Lifecycle ───────────────────────────────────────────

    private void Start()
    {
        if (promptObject != null) promptObject.SetActive(false);
    }

    // ── IInteractable ───────────────────────────────────────

    public void Interact()
    {
        if (itemData == null)
        {
            Debug.LogWarning($"[ItemPickup] No InventoryItemData assigned on {gameObject.name}!");
            return;
        }

        PlayerInventory.Instance.CollectItem(itemData);
        Destroy(gameObject);
    }

    public bool CanInteract()
    {
        if (!requiresPhase) return true;
        return GameManager.Instance.IsAtLeastInPhase(requiredPhase);
    }

    public string GetPromptText()
    {
        return itemData != null
            ? $"Press E to Pick Up {itemData.displayName}"
            : "Press E to Pick Up";
    }

    // ── Trigger (Prompt Visibility) ──────────────────────────

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player") && promptObject != null)
            promptObject.SetActive(true);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player") && promptObject != null)
            promptObject.SetActive(false);
    }
}