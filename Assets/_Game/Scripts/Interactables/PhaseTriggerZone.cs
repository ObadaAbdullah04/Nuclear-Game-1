using UnityEngine;

public class PhaseTriggerZone : MonoBehaviour
{
    [Header("Configuration")]
    [Tooltip("Phase to set when player enters this zone.")]
    [SerializeField] private GamePhase targetPhase = GamePhase.ControlRoom;

    [Tooltip("If true, only fires once. Recommended.")]
    [SerializeField] private bool triggerOnce = true;

    private bool _triggered = false;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        if (triggerOnce && _triggered) return;

        // Only advance — never go backward
        if (!GameManager.Instance.IsAtLeastInPhase(targetPhase))
        {
            _triggered = true;
            GameManager.Instance.CompletePhase(targetPhase);
            Debug.Log($"[PhaseTriggerZone] Player entered zone → Phase: {targetPhase}");
        }
        else
        {
            _triggered = true;
        }
    }
}