using UnityEngine;
using System.Collections.Generic;
using System;

public class PlayerInventory : MonoBehaviour
{
    public static PlayerInventory Instance { get; private set; }

    // ── Collected Items ─────────────────────────────────────
    private readonly HashSet<string> _collectedIds = new HashSet<string>();

    // ── Loadout Config ──────────────────────────────────────
    [Header("Power Room Loadout Requirements")]
    [Tooltip("All items that must be collected to unlock the Power Room door.")]
    [SerializeField] private List<InventoryItemData> requiredForPowerRoom;

    // ── Events ──────────────────────────────────────────────
    // Other UI components (HUD, dialogue) listen to these
    public static event Action<InventoryItemData> OnItemCollected;
    public static event Action OnLoadoutComplete;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    public bool HasItem(string itemId) => _collectedIds.Contains(itemId);

    public bool HasItem(InventoryItemData item) => item != null && HasItem(item.itemId);


    public void CollectItem(InventoryItemData item)
    {
        if (item == null)
        {
            Debug.LogWarning("[Inventory] CollectItem called with null InventoryItemData.");
            return;
        }

        if (HasItem(item.itemId))
        {
            Debug.Log($"[Inventory] Already have: {item.displayName}");
            return;
        }

        _collectedIds.Add(item.itemId);
        Debug.Log($"[Inventory]  Collected: {item.displayName}");

        OnItemCollected?.Invoke(item);
        EventBus.Publish(new ItemPickedUpEvent { Item = item });

        // Phase advance baked into the item SO itself
        if (item.advancesPhaseOnPickup)
            GameManager.Instance.CompletePhase(item.phaseOnPickup);

        CheckLoadout();
    }

    // ── Private ─────────────────────────────────────────────

    private void CheckLoadout()
    {
        if (requiredForPowerRoom == null || requiredForPowerRoom.Count == 0) return;

        foreach (var required in requiredForPowerRoom)
        {
            if (!HasItem(required.itemId))
            {
                Debug.Log($"[Inventory] Still need: {required.displayName}");
                return; // Missing at least one item, stop checking
            }
        }

        // All required items collected
        Debug.Log("[Inventory]  Full loadout! Power Room access granted.");
        OnLoadoutComplete?.Invoke();
        EventBus.Publish(new LoadoutCompleteEvent());
        GameManager.Instance.CompletePhase(GamePhase.PowerRoom);
    }
}