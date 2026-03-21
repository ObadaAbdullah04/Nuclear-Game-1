using UnityEngine;

[CreateAssetMenu(fileName = "Item_New", menuName = "GammaLeak/Inventory Item")]
public class InventoryItemData : ScriptableObject
{
    [Header("Identity")]
    [Tooltip("Unique key. Must be lowercase, no spaces. E.g. 'suit', 'manipulator'.")]
    public string itemId;
    public string displayName;
    [TextArea(1, 3)]
    public string description;
    public Sprite icon; // For inventory HUD icons

    [Header("Phase Requirements")]
    [Tooltip("Player must be at least in this phase to pick up this item.")]
    public GamePhase requiredPhase = GamePhase.Start;
    [Tooltip("Does picking this up advance the game phase?")]
    public bool advancesPhaseOnPickup = false;
    public GamePhase phaseOnPickup;
}