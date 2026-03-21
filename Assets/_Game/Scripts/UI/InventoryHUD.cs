using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class InventoryHUD : MonoBehaviour
{
    [System.Serializable]
    public class InventorySlot
    {
        [Tooltip("Must match InventoryItemData.itemId exactly.")]
        public string itemId;
        public Image  slotImage;
        [Tooltip("Icon shown when item is collected.")]
        public Sprite activeSprite;
        [Tooltip("Greyed-out icon shown when item is not yet collected.")]
        public Sprite inactiveSprite;
        [Tooltip("Optional label shown under the slot.")]
        public TextMeshProUGUI label;
    }

    [Header("Slots (configure one per item)")]
    [SerializeField] private List<InventorySlot> itemSlots;

    [Header("Colors")]
    [SerializeField] private Color activeColor   = Color.white;
    [SerializeField] private Color inactiveColor = new Color(1f, 1f, 1f, 0.3f);

    [Header("Collected Animation")]
    [Tooltip("Brief scale punch when item is collected. Set 0 to disable.")]
    [SerializeField] private float punchScale    = 1.25f;
    [SerializeField] private float punchDuration = 0.2f;

    // ── Lifecycle ───────────────────────────────────────────

    private void Start()
    {
        // Initialise all slots to inactive state
        foreach (var slot in itemSlots)
            SetSlotState(slot, collected: false);
    }

    private void OnEnable()  => EventBus.Subscribe<ItemPickedUpEvent>(OnItemPickedUp);
    private void OnDisable() => EventBus.Unsubscribe<ItemPickedUpEvent>(OnItemPickedUp);

    // ── EventBus Handler ────────────────────────────────────

    private void OnItemPickedUp(ItemPickedUpEvent e)
    {
        if (e.Item == null) return;

        var slot = itemSlots.Find(s => s.itemId == e.Item.itemId);
        if (slot == null) return;

        SetSlotState(slot, collected: true);

        // Scale punch animation
        if (slot.slotImage != null && punchScale > 1f)
            StartCoroutine(PunchAnimation(slot.slotImage.rectTransform));
    }

    // ── Helpers ─────────────────────────────────────────────

    private void SetSlotState(InventorySlot slot, bool collected)
    {
        if (slot.slotImage == null) return;

        slot.slotImage.color = collected ? activeColor : inactiveColor;

        if (collected && slot.activeSprite   != null) slot.slotImage.sprite = slot.activeSprite;
        if (!collected && slot.inactiveSprite != null) slot.slotImage.sprite = slot.inactiveSprite;

        if (slot.label != null)
            slot.label.color = collected ? activeColor : inactiveColor;
    }

    private System.Collections.IEnumerator PunchAnimation(RectTransform rt)
    {
        Vector3 original = rt.localScale;
        Vector3 punched  = original * punchScale;
        float   elapsed  = 0f;

        // Scale up
        while (elapsed < punchDuration * 0.5f)
        {
            elapsed            += Time.deltaTime;
            rt.localScale       = Vector3.Lerp(original, punched, elapsed / (punchDuration * 0.5f));
            yield return null;
        }

        elapsed = 0f;

        // Scale back
        while (elapsed < punchDuration * 0.5f)
        {
            elapsed            += Time.deltaTime;
            rt.localScale       = Vector3.Lerp(punched, original, elapsed / (punchDuration * 0.5f));
            yield return null;
        }

        rt.localScale = original;
    }
}
