using UnityEngine;
using UnityEngine.UI;

public class RadiationVisuals : MonoBehaviour
{
    [Header("Vignette Settings")]
    [SerializeField] private Image vignetteOverlay;
    [SerializeField] private Color healthyColor = new Color(1, 1, 1, 0);
    [SerializeField] private Color criticalColor = new Color(1, 0, 0, 0.4f);

    [Header("Static / Grain")]
    [SerializeField] private Image staticOverlay;
    [SerializeField] private float maxStaticAlpha = 0.15f;

    private float _intensity = 0f;

    private void OnEnable() => EventBus.Subscribe<HealthChangedEvent>(OnHealthChanged);
    private void OnDisable() => EventBus.Unsubscribe<HealthChangedEvent>(OnHealthChanged);

    private void OnHealthChanged(HealthChangedEvent e)
    {
        // Intensity increases as health decreases (0 at 100%, 1 at 0%)
        _intensity = 1f - (e.CurrentHealth / e.MaxHealth);
    }

    private void Update()
    {
        if (vignetteOverlay != null)
        {
            // Subtle pulse effect
            float pulse = (Mathf.Sin(Time.time * 2f) + 1f) * 0.5f;
            float targetAlpha = Mathf.Lerp(healthyColor.a, criticalColor.a, _intensity);
            
            Color c = Color.Lerp(healthyColor, criticalColor, _intensity);
            c.a = targetAlpha + (pulse * 0.1f * _intensity); // Pulse gets stronger when sick
            vignetteOverlay.color = c;
        }

        if (staticOverlay != null)
        {
            // Randomize static alpha for flickering effect
            Color sc = staticOverlay.color;
            sc.a = Random.Range(0f, maxStaticAlpha) * _intensity;
            staticOverlay.color = sc;
        }
    }
}
