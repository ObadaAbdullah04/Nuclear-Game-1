using UnityEngine;

public class RadiationZone : MonoBehaviour
{
    [Header("Identity")]
    [Tooltip("Unique id. Used by RadiationAlertUI to track this source.")]
    [SerializeField] private string sourceId        = "zone_unnamed";

    [Header("Damage")]
    [Tooltip("HP lost per real second while the player is inside this zone.")]
    [SerializeField] private float  damagePerSecond = 5f;

    [Header("Alert Severity")]
    [Range(0f, 1f)]
    [Tooltip("0 = barely dangerous, 1 = extremely dangerous. Drives arrow opacity.")]
    [SerializeField] private float  severity        = 0.8f;

    private bool _playerInside = false;

    // ── Lifecycle ───────────────────────────────────────────

    private void OnEnable()
    {
        EventBus.Publish(new RadiationSourceRegisteredEvent
        {
            SourceTransform = transform,
            SourceId        = sourceId,
            Severity        = severity
        });
    }

    private void OnDisable()
    {
        EventBus.Publish(new RadiationSourceRemovedEvent { SourceId = sourceId });
    }

    // ── Damage Tick — every frame ────────────────────────────

    private void Update()
    {
        if (!_playerInside) return;

        // Fire every frame. PlayerHealth multiplies by Time.deltaTime.
        // Result = exactly damagePerSecond HP lost per real second.
        EventBus.Publish(new RadiationDamageEvent { DamagePerSecond = damagePerSecond });
    }

    // ── Triggers ─────────────────────────────────────────────

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            _playerInside = true;
            Debug.Log($"[RadiationZone] ☢ Player entered: {sourceId}");
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            _playerInside = false;
            Debug.Log($"[RadiationZone] Player exited: {sourceId}");
        }
    }
}