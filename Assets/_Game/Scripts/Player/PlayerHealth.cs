using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    public static PlayerHealth Instance { get; private set; }

    [Header("Health")]
    [SerializeField] private float maxHealth = 100f;

    [Header("Radiation Dose")]
    [Tooltip("Lethal accumulated dose in mSv. Real-world LD50 is ~4000 mSv.")]
    [SerializeField] private float maxDose = 4000f;
    [Tooltip("mSv added per 1 HP of radiation damage taken.")]
    [SerializeField] private float dosePerDamagePoint = 1f;

    [Header("Suit Protection")]
    [Range(0f, 1f)]
    [Tooltip("Fraction of damage blocked when wearing the suit. 0.7 = 70% reduction.")]
    [SerializeField] private float suitProtection = 0.7f;

    // ── Read-only state ──────────────────────────────────────

    private float _currentHealth;
    private float _currentDose;
    private bool  _isDead = false;

    public float CurrentHealth => _currentHealth;
    public float CurrentDose   => _currentDose;
    public float HealthPercent => _currentHealth / maxHealth;
    public float DosePercent   => _currentDose   / maxDose;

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
        BroadcastState();
    }

    private void OnEnable()  => EventBus.Subscribe<RadiationDamageEvent>(OnRadiationDamage);
    private void OnDisable() => EventBus.Unsubscribe<RadiationDamageEvent>(OnRadiationDamage);

    // ── Radiation Damage ────────────────────────────────────

    private void OnRadiationDamage(RadiationDamageEvent e)
    {
        if (_isDead) return;

        // RadiationZone sends DamagePerSecond every frame.
        // Multiply by Time.deltaTime → frame-rate independent.
        float rawDamage = e.DamagePerSecond * Time.deltaTime;

        // Suit protection
        bool  hasSuit   = PlayerInventory.Instance != null
                          && PlayerInventory.Instance.HasItem("suit");
        float reduction  = hasSuit ? suitProtection : 0f;
        float finalDamage = rawDamage * (1f - reduction);

        ApplyDamage(finalDamage);
    }

    // ── Public API ──────────────────────────────────────────

    public void ApplyDamage(float amount)
    {
        if (_isDead || amount <= 0f) return;

        _currentHealth  = Mathf.Max(0f, _currentHealth - amount);
        _currentDose   += amount * dosePerDamagePoint;

        BroadcastState();

        if (_currentHealth <= 0f || _currentDose >= maxDose)
            Die();
    }

    public void Heal(float amount)
    {
        if (_isDead) return;
        _currentHealth = Mathf.Min(maxHealth, _currentHealth + amount);
        BroadcastState();
    }

    // ── Death ────────────────────────────────────────────────

    private void Die()
    {
        if (_isDead) return;
        _isDead = true;

        _currentHealth = 0f;
        BroadcastState();

        EventBus.Publish(new PlayerDeathEvent());
        GameManager.Instance.FailGame();
        Debug.Log("[PlayerHealth]  Player died from radiation.");
    }

    // ── Broadcast ────────────────────────────────────────────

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