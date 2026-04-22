using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private float baseMoveSpeed = 5f;
    [SerializeField] private float minSpeedMultiplier = 0.5f;

    private Rigidbody2D _rb;
    private Vector2 _rawInput;
    private PlayerControls _controls;
    private bool _movementEnabled = true;
    private float _currentSpeedMultiplier = 1f;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _controls = new PlayerControls();
    }

    private void OnEnable()
    {
        _controls.Player.Enable();
        EventBus.Subscribe<PlayerFrozenEvent>(OnPlayerFrozen);
        EventBus.Subscribe<HealthChangedEvent>(OnHealthChanged);
    }

    private void OnDisable()
    {
        _controls.Player.Disable();
        EventBus.Unsubscribe<PlayerFrozenEvent>(OnPlayerFrozen);
        EventBus.Unsubscribe<HealthChangedEvent>(OnHealthChanged);
    }

    private void Update()
    {
        if (!_movementEnabled) return;
        _rawInput = _controls.Player.Move.ReadValue<Vector2>();
    }

    private void FixedUpdate()
    {
        if (!_movementEnabled)
        {
            _rb.velocity = Vector2.zero;
            return;
        }

        float currentSpeed = baseMoveSpeed * _currentSpeedMultiplier;
        _rb.velocity = Vector2.ClampMagnitude(_rawInput, 1f) * currentSpeed;
    }

    private void OnHealthChanged(HealthChangedEvent e)
    {
        // Reduce speed as health drops
        // At 100% health -> 1.0 multiplier
        // At 0% health -> minSpeedMultiplier
        _currentSpeedMultiplier = Mathf.Lerp(minSpeedMultiplier, 1f, e.CurrentHealth / e.MaxHealth);
    }

    private void OnPlayerFrozen(PlayerFrozenEvent e)
    {
        _movementEnabled = !e.IsFrozen;
        if (!_movementEnabled)
        {
            _rb.velocity = Vector2.zero;
            _rawInput = Vector2.zero; // Fix: Clear input so player doesn't drift when unfreezing
        }
    }
}