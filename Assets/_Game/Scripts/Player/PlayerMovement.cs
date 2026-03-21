using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private float moveSpeed = 5f;

    private Rigidbody2D _rb;
    private Vector2 _rawInput;
    private PlayerControls _controls;
    private bool _movementEnabled = true;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _controls = new PlayerControls();
    }

    private void OnEnable()
    {
        _controls.Player.Enable();
        EventBus.Subscribe<PlayerFrozenEvent>(OnPlayerFrozen);
    }

    private void OnDisable()
    {
        _controls.Player.Disable();
        EventBus.Unsubscribe<PlayerFrozenEvent>(OnPlayerFrozen);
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
        _rb.velocity = Vector2.ClampMagnitude(_rawInput, 1f) * moveSpeed;
    }

    private void OnPlayerFrozen(PlayerFrozenEvent e)
    {
        _movementEnabled = !e.IsFrozen;
        if (!_movementEnabled) _rb.velocity = Vector2.zero;
    }
}