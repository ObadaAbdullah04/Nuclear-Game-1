using UnityEngine;

public class GeigerSystem : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private float minInterval = 1.0f;
    [SerializeField] private float maxInterval = 0.05f;
    [SerializeField] private string soundKey = "geiger_click";

    private float _timer;
    private float _currentIntensity = 0f; // 0 to 1

    private void OnEnable() => EventBus.Subscribe<HealthChangedEvent>(OnHealthChanged);
    private void OnDisable() => EventBus.Unsubscribe<HealthChangedEvent>(OnHealthChanged);

    private void OnHealthChanged(HealthChangedEvent e)
    {
        // Increase intensity as dose reaches MaxDose
        _currentIntensity = e.CurrentDose / e.MaxDose;
    }

    private void Update()
    {
        // Don't click if there's no radiation or intensity is negligible
        if (_currentIntensity < 0.01f) return;

        _timer -= Time.deltaTime;
        if (_timer <= 0f)
        {
            float interval = Mathf.Lerp(minInterval, maxInterval, _currentIntensity);
            _timer = interval;
            
            // Add a tiny bit of random pitch to make it sound organic
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySFX(soundKey);
        }
    }
}
