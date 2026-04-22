using UnityEngine;

/// <summary>
/// Manages background radiation accumulation over time, perfectly synced with the MissionTimer.
/// Goal: 0.5 mSv accumulation over 180 seconds (3 minutes).
/// </summary>
public class RadiationManager : MonoBehaviour
{
    [Header("Radiation Settings")]
    [Tooltip("Total dose that will cause death (mSv).")]
    [SerializeField] private float lethalThreshold = 0.5f;

    [Tooltip("Time in seconds to reach lethal dose. Should match MissionTimer totalSeconds.")]
    [SerializeField] private float timeToDeath = 180f;

    [Header("State")]
    [SerializeField] private bool accumulationStarted = false;
    [SerializeField] private bool pauseWhileFrozen = true;

    private bool _isFrozen = false;

    private void OnEnable()
    {
        EventBus.Subscribe<PhaseChangedEvent>(OnPhaseChanged);
        EventBus.Subscribe<PlayerFrozenEvent>(OnPlayerFrozen);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<PhaseChangedEvent>(OnPhaseChanged);
        EventBus.Unsubscribe<PlayerFrozenEvent>(OnPlayerFrozen);
    }

    private void OnPhaseChanged(PhaseChangedEvent e)
    {
        if (e.NewPhase == GamePhase.ControlRoom)
        {
            accumulationStarted = true;
            Debug.Log("[RadiationManager] Background radiation accumulation STARTED.");
        }
        
        if (e.NewPhase == GamePhase.Win || e.NewPhase == GamePhase.Fail)
        {
            accumulationStarted = false;
        }
    }

    private void OnPlayerFrozen(PlayerFrozenEvent e)
    {
        _isFrozen = e.IsFrozen;
    }

    private void Update()
    {
        if (!accumulationStarted || MissionTimer.Instance == null) return;
        
        // If the MissionTimer is not running (e.g. paused while frozen), we stop accumulating
        if (!MissionTimer.Instance.IsRunning) return;
        if (pauseWhileFrozen && _isFrozen) return;

        // Sync calculation:
        float elapsed = timeToDeath - MissionTimer.Instance.RemainingSeconds;
        float progress = Mathf.Clamp01(elapsed / timeToDeath);
        float targetDose = progress * lethalThreshold;

        // Compare with current dose in PlayerHealth
        float currentDose = PlayerHealth.Instance.CurrentDose;
        float doseNeeded = targetDose - currentDose;

        if (doseNeeded > 0)
        {
            // Publish the needed dose increment. 
            // PlayerHealth now allows this even when frozen because IgnoreProtection is true.
            EventBus.Publish(new RadiationDamageEvent 
            { 
                DamagePerSecond = doseNeeded / Time.deltaTime,
                IgnoreProtection = true
            });
        }
    }
}
