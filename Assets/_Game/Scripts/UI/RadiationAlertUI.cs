using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class RadiationAlertUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform    playerTransform;
    [SerializeField] private GameObject   arrowPrefab;
    [SerializeField] private RectTransform arrowContainer;
    [SerializeField] private Camera        gameCamera;

    [Header("Settings")]
    [SerializeField] private float screenEdgePadding = 60f;
    [SerializeField] private float minAlpha          = 0.2f;
    [SerializeField] private float maxAlpha          = 1.0f;
    [Tooltip("Distance at which arrow is at minimum alpha.")]
    [SerializeField] private float farDistance       = 20f;

    [Header("Pulse")]
    [SerializeField] private float pulseSpeed        = 3f;
    [SerializeField] private float pulseAmplitude    = 0.2f;

    // ── Runtime ─────────────────────────────────────────────

    private class ArrowEntry
    {
        public Transform     Source;
        public float         Severity;
        public RectTransform Arrow;
        public Image         ArrowImage;
    }

    private readonly Dictionary<string, ArrowEntry> _arrows = new();
    private float _pulseTime = 0f;

    // ── Lifecycle ───────────────────────────────────────────

    private void Awake()
    {
        if (gameCamera == null) gameCamera = Camera.main;
    }

    private void OnEnable()
    {
        EventBus.Subscribe<RadiationSourceRegisteredEvent>(OnSourceRegistered);
        EventBus.Subscribe<RadiationSourceRemovedEvent>(OnSourceRemoved);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<RadiationSourceRegisteredEvent>(OnSourceRegistered);
        EventBus.Unsubscribe<RadiationSourceRemovedEvent>(OnSourceRemoved);
    }

    // ── EventBus Handlers ───────────────────────────────────

    private void OnSourceRegistered(RadiationSourceRegisteredEvent e)
    {
        if (_arrows.ContainsKey(e.SourceId)) return;
        if (arrowPrefab == null || arrowContainer == null) return;

        var go    = Instantiate(arrowPrefab, arrowContainer);
        var entry = new ArrowEntry
        {
            Source     = e.SourceTransform,
            Severity   = e.Severity,
            Arrow      = go.GetComponent<RectTransform>(),
            ArrowImage = go.GetComponent<Image>()
        };

        _arrows[e.SourceId] = entry;
    }

    private void OnSourceRemoved(RadiationSourceRemovedEvent e)
    {
        if (_arrows.TryGetValue(e.SourceId, out var entry))
        {
            if (entry.Arrow != null) Destroy(entry.Arrow.gameObject);
            _arrows.Remove(e.SourceId);
        }
    }

    // ── Update ──────────────────────────────────────────────

    private void LateUpdate()
    {
        if (playerTransform == null) return;

        _pulseTime += Time.deltaTime * pulseSpeed;
        float pulse = Mathf.Sin(_pulseTime) * pulseAmplitude;

        foreach (var kvp in _arrows)
        {
            var entry = kvp.Value;
            if (entry.Source == null || entry.Arrow == null) continue;

            UpdateArrow(entry, pulse);
        }
    }

    private void UpdateArrow(ArrowEntry entry, float pulse)
    {
        Vector3 sourceWorld  = entry.Source.position;
        Vector3 playerWorld  = playerTransform.position;
        Vector3 dir          = sourceWorld - playerWorld;
        float   distance     = dir.magnitude;

        // ── Rotation: point arrow toward source ──────────────
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        // Subtract 90 because Unity UI arrows typically point up
        entry.Arrow.rotation = Quaternion.Euler(0f, 0f, angle - 90f);

        // ── Position: clamp to screen edge ───────────────────
        Vector3 screenPos = gameCamera.WorldToScreenPoint(sourceWorld);

        // Check if source is visible on screen
        bool onScreen = screenPos.z > 0
                        && screenPos.x > 0 && screenPos.x < Screen.width
                        && screenPos.y > 0 && screenPos.y < Screen.height;

        if (onScreen)
        {
            // Hide arrow when source is directly visible
            entry.Arrow.gameObject.SetActive(false);
            return;
        }

        entry.Arrow.gameObject.SetActive(true);

        // Convert to -1..1 range relative to center
        float cx     = screenPos.x - Screen.width  * 0.5f;
        float cy     = screenPos.y - Screen.height * 0.5f;
        float halfW  = Screen.width  * 0.5f - screenEdgePadding;
        float halfH  = Screen.height * 0.5f - screenEdgePadding;
        float scale  = Mathf.Min(halfW / Mathf.Abs(cx + 0.0001f),
                                 halfH / Mathf.Abs(cy + 0.0001f));
        scale        = Mathf.Min(scale, 1f);

        entry.Arrow.anchoredPosition = new Vector2(cx * scale, cy * scale);

        // ── Alpha: closer / higher severity = more visible ───
        float distAlpha = Mathf.Lerp(maxAlpha, minAlpha, distance / farDistance);
        float alpha     = Mathf.Clamp01(distAlpha * entry.Severity + pulse);

        if (entry.ArrowImage != null)
        {
            Color c           = entry.ArrowImage.color;
            entry.ArrowImage.color = new Color(c.r, c.g, c.b, alpha);
        }
    }
}
