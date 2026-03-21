using UnityEngine;
using System;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    // Legacy event kept for backward compatibility with any existing listeners
    // Prefer EventBus.Subscribe<PhaseChangedEvent> for new code
    public static event Action<GamePhase> OnPhaseChanged;

    [Header("State (Read-Only in Play Mode)")]
    [SerializeField] private GamePhase _currentPhase = GamePhase.Start;
    public GamePhase CurrentPhase => _currentPhase;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }
    }

    private void Start()
    {
        SetPhase(GamePhase.Start);
    }

    public void CompletePhase(GamePhase newPhase)
    {
        if (!CanAdvanceTo(newPhase))
        {
            Debug.LogWarning($"[GameManager] Blocked invalid transition: {_currentPhase} → {newPhase}");
            return;
        }
        SetPhase(newPhase);
    }

    // Overload for dialogue systems that pass strings
    public void CompletePhaseByString(string phaseName)
    {
        if (Enum.TryParse(phaseName, out GamePhase phase))
            CompletePhase(phase);
        else
            Debug.LogWarning($"[GameManager] Unknown phase name: '{phaseName}'");
    }

    public void WinGame()  => SetPhase(GamePhase.Win);
    public void FailGame() => SetPhase(GamePhase.Fail);

    /// <summary>True only if we are exactly in this phase.</summary>
    public bool IsInPhase(GamePhase phase) => _currentPhase == phase;

    /// <summary>True if we are in this phase OR any later one. Used by doors/interactables.</summary>
    public bool IsAtLeastInPhase(GamePhase phase) => _currentPhase >= phase;

    // ── Private ─────────────────────────────────────────────

    private bool CanAdvanceTo(GamePhase newPhase)
    {
        // Win and Fail can always be triggered
        if (newPhase == GamePhase.Win || newPhase == GamePhase.Fail) return true;
        // Normal flow: only move forward
        return newPhase > _currentPhase;
    }

    private void SetPhase(GamePhase phase)
    {
        var previous = _currentPhase;
        _currentPhase = phase;

        // Notify via both systems
        OnPhaseChanged?.Invoke(_currentPhase);
        EventBus.Publish(new PhaseChangedEvent { NewPhase = phase, PreviousPhase = previous });

        Debug.Log($"[GameManager] ── Phase: {previous} → {phase} ──");
    }
}