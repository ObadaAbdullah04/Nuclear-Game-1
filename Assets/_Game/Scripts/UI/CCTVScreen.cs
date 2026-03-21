using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class CCTVScreen : MonoBehaviour
{
    [System.Serializable]
    public class CameraFeed
    {
        public string          feedName;
        public RenderTexture   renderTexture;
        public RawImage        displayImage;
        [Tooltip("Red overlay Image — set inactive in scene by default.")]
        public Image           alertOverlay;
        [Tooltip("TMP label showing feed name and ALERT/NOMINAL status.")]
        public TextMeshProUGUI statusLabel;
        [Tooltip("Set TRUE for feeds that should start in ALERT state (e.g. Power Room).")]
        public bool            startInAlert = false;
    }

    [Header("CCTV Feeds")]
    [SerializeField] private List<CameraFeed> feeds;

    [Header("Alert Visuals")]
    [SerializeField] private Color alertOverlayColor = new Color(1f, 0.1f, 0.1f, 0.5f);
    [SerializeField] private float flashSpeed        = 2.5f;
    [SerializeField] private string alertText        = "ALERT";
    [SerializeField] private string nominalText      = "NOMINAL";

    // ── Runtime ─────────────────────────────────────────────

    // Alert states — index matches feeds list
    private List<bool> _alertStates = new();
    private float      _flashTimer  = 0f;

    // ── Lifecycle ───────────────────────────────────────────

    private void Awake()
    {
        // Connect render textures to display images
        foreach (var feed in feeds)
        {
            if (feed.displayImage != null && feed.renderTexture != null)
                feed.displayImage.texture = feed.renderTexture;

            // Start overlays hidden — Update() will show them if needed
            if (feed.alertOverlay != null)
                feed.alertOverlay.gameObject.SetActive(false);
        }
    }

    private void Start()
    {
        // Initialise alert states from Inspector configuration
        _alertStates.Clear();
        foreach (var feed in feeds)
            _alertStates.Add(feed.startInAlert);

        // Apply initial labels immediately — no activation needed
        UpdateAllLabels();
    }

    private void OnEnable()  => EventBus.Subscribe<PhaseChangedEvent>(OnPhaseChanged);
    private void OnDisable() => EventBus.Unsubscribe<PhaseChangedEvent>(OnPhaseChanged);

    // ── Update — runs every frame, always ───────────────────

    private void Update()
    {
        _flashTimer += Time.deltaTime * flashSpeed;
        float alpha  = (Mathf.Sin(_flashTimer) + 1f) * 0.5f; // 0..1 smooth pulse

        for (int i = 0; i < feeds.Count; i++)
        {
            var  feed    = feeds[i];
            bool inAlert = i < _alertStates.Count && _alertStates[i];

            // Overlay flash
            if (feed.alertOverlay != null)
            {
                feed.alertOverlay.gameObject.SetActive(inAlert);
                if (inAlert)
                {
                    Color c = alertOverlayColor;
                    feed.alertOverlay.color = new Color(c.r, c.g, c.b, c.a * alpha);
                }
            }
        }
    }

    // ── Phase Handler ────────────────────────────────────────

    private void OnPhaseChanged(PhaseChangedEvent e)
    {
        if (e.NewPhase == GamePhase.Win)
        {
            // All clear on win
            for (int i = 0; i < _alertStates.Count; i++) _alertStates[i] = false;
            UpdateAllLabels();
        }
    }

    // ── Public API ──────────────────────────────────────────

    /// <summary>
    /// Set a feed's alert state by index.
    /// 0 = first feed in Inspector list, etc.
    /// </summary>
    public void SetFeedAlert(int feedIndex, bool isAlert)
    {
        while (_alertStates.Count <= feedIndex) _alertStates.Add(false);
        _alertStates[feedIndex] = isAlert;
        UpdateLabel(feedIndex);
    }

    /// <summary>
    /// Set a feed's alert state by its feedName string (case-insensitive).
    /// E.g. SetFeedAlertByName("Power Room", true)
    /// </summary>
    public void SetFeedAlertByName(string feedName, bool isAlert)
    {
        int idx = feeds.FindIndex(f =>
            string.Equals(f.feedName, feedName, System.StringComparison.OrdinalIgnoreCase));

        if (idx >= 0) SetFeedAlert(idx, isAlert);
        else Debug.LogWarning($"[CCTVScreen] Feed not found: '{feedName}'");
    }

    // ── Label Helpers ────────────────────────────────────────

    private void UpdateAllLabels()
    {
        for (int i = 0; i < feeds.Count; i++) UpdateLabel(i);
    }

    private void UpdateLabel(int i)
    {
        if (i >= feeds.Count) return;
        var  feed    = feeds[i];
        bool inAlert = i < _alertStates.Count && _alertStates[i];

        if (feed.statusLabel == null) return;

        feed.statusLabel.text  = $"{feed.feedName}\n{(inAlert ? alertText : nominalText)}";
        feed.statusLabel.color = inAlert ? Color.red : Color.green;
    }
}