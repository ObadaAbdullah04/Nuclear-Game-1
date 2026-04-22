using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    public static PlayerHealth Instance { get; private set; }

    [Header("Health")]
    [SerializeField] private float maxHealth = 100f;

    [Header("Radiation Dose")]
    [Tooltip("Lethal accumulated dose in mSv. 0.5 mSv is the limit for this mission.")]
    [SerializeField] private float maxDose = 0.5f;

    [Header("Suit Protection")]
    [Range(0f, 1f)]
    [Tooltip("Fraction of dose/damage blocked when wearing the suit. 0.7 = 70% reduction.")]
    [SerializeField] private float suitProtection = 0.7f;

    [Header("Formula Tweak")]
    [Tooltip("How much health (pH) to lose per 1 mSv of accumulated dose. 200 means 0.5 mSv = 100 HP.")]
    [SerializeField] private float healthDegradationPerMSv = 200f;

    // ── Read-only state ──────────────────────────────────────

    private float _currentHealth;
    private float _currentDose;
    private bool  _isDead = false;
    private bool  _isFrozen = false;
    private float _lastBroadcastHealth = -1f;

    public float CurrentHealth => _currentHealth;
    public float CurrentDose   => _currentDose;
    public float HealthPercent => _currentHealth / maxHealth;
    public float DosePercent   => Mathf.Clamp01(_currentDose / maxDose);

    // ── Lifecycle ───────────────────────────────────────────

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }
    }

    private void Start()
    {
        _currentHealth = maxHealth;
        _currentDose   = 0f;
        _lastBroadcastHealth = _currentHealth;
        BroadcastState();
    }

    private void Update()
    {
        if (_isDead) return;

        // We allow the rest of Update to run even while frozen. 
        // This ensures the HUD updates in real-time and the death check (dose >= maxDose) 
        // is always active during questions/interactions.

        // Optimization: Only broadcast if values changed significantly
        if (Mathf.Abs(_currentHealth - _lastBroadcastHealth) > 0.001f)
        {
            _lastBroadcastHealth = _currentHealth;
            BroadcastState();
        }

        if (_currentHealth <= 0f || _currentDose >= maxDose)
            Die();
    }

    private void OnEnable()
    {
        EventBus.Subscribe<RadiationDamageEvent>(OnRadiationDamage);
        EventBus.Subscribe<PlayerFrozenEvent>(OnPlayerFrozen);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<RadiationDamageEvent>(OnRadiationDamage);
        EventBus.Unsubscribe<PlayerFrozenEvent>(OnPlayerFrozen);
    }

    private void OnPlayerFrozen(PlayerFrozenEvent e) => _isFrozen = e.IsFrozen;

    // ── Radiation Handling ──────────────────────────────────

    private void OnRadiationDamage(RadiationDamageEvent e)
    {
        if (_isDead) return;

        // Background radiation (IgnoreProtection) should always apply if the event is fired,
        // even if frozen, to allow real-time HUD updates.
        // If it's NOT background radiation, we only apply it if the player isn't frozen.
        if (_isFrozen && !e.IgnoreProtection) return;

        // Apply the dose
        float doseFromZone = e.DamagePerSecond * Time.deltaTime;
        ApplyDose(doseFromZone);
    }

    private void ApplyDose(float amount)
    {
        if (_isDead) return;

        // Increase accumulated dose
        _currentDose += amount;

        // Health (pH) level gradually and proportionately decreases as mSv increases.
        float healthLoss = amount * healthDegradationPerMSv;
        _currentHealth = Mathf.Max(0f, _currentHealth - healthLoss);

        // We don't call Die() here anymore, Update() handles the death check 
        // every frame to ensure the HUD updates before the game ends.
    }

    // ── Public API ──────────────────────────────────────────

    public void Heal(float amount)
    {
        if (_isDead) return;
        _currentHealth = Mathf.Min(maxHealth, _currentHealth + amount);
        _lastBroadcastHealth = -1f; // Force broadcast
    }

    /// <summary>
    /// Call this to kill the player with a short delay (e.g. from Timer).
    /// </summary>
    public void DieWithDelay(float delay = 1.0f)
    {
        if (_isDead) return;
        StartCoroutine(PerformDeathSequence(delay));
    }

    private void Die()
    {
        if (_isDead) return;
        // Internal immediate death check from Update (Dose/Health)
        // We still add the delay here so the user can see the 0.5 mSv on HUD
        StartCoroutine(PerformDeathSequence(1.0f));
    }

    private System.Collections.IEnumerator PerformDeathSequence(float delay)
    {
        if (_isDead) yield break;
        _isDead = true;
        _currentHealth = 0f;
        BroadcastState();

        // Wait so player can see the lethal dose/zero HP on HUD
        yield return new WaitForSeconds(delay);

        EventBus.Publish(new PlayerDeathEvent());
        GameManager.Instance.FailGame();
        Debug.Log("[PlayerHealth] Player succumbed to radiation effects.");
    }

    private void BroadcastState()
    {
        EventBus.Publish(new HealthChangedEvent
        {
            CurrentHealth = _currentHealth,
            MaxHealth     = maxHealth,
            CurrentDose   = _currentDose,
            MaxDose       = maxDose
        });
    }
}
