using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class DosimeterHUD : MonoBehaviour
{
    [Header("Health")]
    [SerializeField] private Slider          healthSlider;
    [SerializeField] private TextMeshProUGUI healthValueText;

    [Header("Dose")]
    [SerializeField] private Slider          doseSlider;
    [SerializeField] private TextMeshProUGUI doseValueText;
    [SerializeField] private TextMeshProUGUI doseStatusText;
    [SerializeField] private Image           dosimeterIcon;

    [Header("Dose Thresholds (0-1 percent)")]
    [SerializeField] private float warningThreshold  = 0.35f;
    [SerializeField] private float criticalThreshold = 0.70f;

    [Header("Colors")]
    [SerializeField] private Color safeColor     = new Color(0.2f, 0.9f, 0.2f);
    [SerializeField] private Color warningColor  = new Color(1.0f, 0.8f, 0.0f);
    [SerializeField] private Color criticalColor = new Color(1.0f, 0.15f, 0.15f);
    [SerializeField] private Color healthColor   = new Color(0.2f, 0.7f, 1.0f);

    [Header("Icon Flash")]
    [SerializeField] private float flashSpeed = 3f;

    // ── Runtime ─────────────────────────────────────────────

    private float _dosePercent  = 0f;
    private bool  _isCritical   = false;
    private float _flashTimer   = 0f;

    // ── Lifecycle ───────────────────────────────────────────

    private void OnEnable()  => EventBus.Subscribe<HealthChangedEvent>(OnHealthChanged);
    private void OnDisable() => EventBus.Unsubscribe<HealthChangedEvent>(OnHealthChanged);

    private void Update()
    {
        if (!_isCritical || dosimeterIcon == null) return;

        // Flash the icon at critical dose
        _flashTimer    += Time.deltaTime * flashSpeed;
        float alpha     = Mathf.Abs(Mathf.Sin(_flashTimer));
        Color c         = dosimeterIcon.color;
        dosimeterIcon.color = new Color(c.r, c.g, c.b, alpha);
    }

    // ── EventBus Handler ────────────────────────────────────

    private void OnHealthChanged(HealthChangedEvent e)
    {
        float healthPercent = e.MaxHealth > 0f ? e.CurrentHealth / e.MaxHealth : 0f;
        _dosePercent        = e.MaxDose  > 0f ? e.CurrentDose  / e.MaxDose  : 0f;

        // ── Health Slider ──────────────────────────────────────
        if (healthSlider)
        {
            healthSlider.value = healthPercent;
            // Optionally color the fill image if assigned
            if (healthSlider.fillRect != null)
            {
                Image fill = healthSlider.fillRect.GetComponent<Image>();
                if (fill) fill.color = healthColor;
            }
        }

        if (healthValueText)
            healthValueText.text = $"HP  {Mathf.CeilToInt(e.CurrentHealth)}";

        // ── Dose Slider ────────────────────────────────────────
        if (doseSlider)
        {
            doseSlider.value = _dosePercent;
            if (doseSlider.fillRect != null)
            {
                Image fill = doseSlider.fillRect.GetComponent<Image>();
                if (fill) fill.color = DoseColor(_dosePercent);
            }
        }

        if (doseValueText)
            doseValueText.text = $"{e.CurrentDose:F2} mSv";

        // ── Status Text ─────────────────────────────────────
        if (doseStatusText)
        {
            string status;
            if (_dosePercent >= criticalThreshold)      status = "CRITICAL";
            else if (_dosePercent >= warningThreshold)  status = "WARNING";
            else                                        status = "SAFE";

            doseStatusText.text  = status;
            doseStatusText.color = DoseColor(_dosePercent);
        }

        // ── Critical Flash ───────────────────────────────────
        _isCritical = _dosePercent >= criticalThreshold;
        if (!_isCritical && dosimeterIcon != null)
        {
            Color c = dosimeterIcon.color;
            dosimeterIcon.color = new Color(c.r, c.g, c.b, 1f);
        }
    }

    // ── Helpers ─────────────────────────────────────────────

    private Color DoseColor(float pct)
    {
        if (pct >= criticalThreshold) return criticalColor;
        if (pct >= warningThreshold)  return warningColor;
        return safeColor;
    }
}
