// --- Phase & Game State ---

public struct PhaseChangedEvent
{
    public GamePhase NewPhase;
    public GamePhase PreviousPhase;
}

public struct MissionFailedEvent { }

// --- Player ---

/// <summary>
/// Freeze or unfreeze player movement and interaction.
/// Fire when: zoom starts/ends, dialogue opens/closes, questions show/hide.
/// </summary>
public struct PlayerFrozenEvent
{
    public bool IsFrozen;
}

// --- Inventory ---

public struct ItemPickedUpEvent
{
    public InventoryItemData Item;
}

public struct LoadoutCompleteEvent { }

// --- Questions ---

public struct QuestionAnsweredEvent
{
    public bool IsCorrect;
}

public struct QuestionSetCompletedEvent
{
    public string QuestionSetId;
    public int Score;
    public int CorrectCount;
    public int TotalCount;
    public bool AllCorrect;
}

// --- Zoom ---

public struct ZoomRequestedEvent
{
    public UnityEngine.Transform Target;
    public float ZoomSize;
    public System.Action OnZoomInComplete; // Called after zoom-in finishes
}

public struct ZoomReleasedEvent { }

// --- Doors ---

public struct DoorOpenedEvent
{
    public string DoorId;
}

public struct DoorClosedEvent
{
    public string DoorId;
}

// --- Timer ---

public struct TimerWarningEvent
{
    public float RemainingSeconds;
}
public struct RadiationDamageEvent
{
    public float DamagePerSecond;
    public bool  IgnoreProtection; // If true, suit protection is bypassed
}

public struct HealthChangedEvent
{
    public float CurrentHealth;
    public float MaxHealth;
    public float CurrentDose;   // Accumulated radiation dose (mSv)
    public float MaxDose;       // Lethal dose threshold
}

public struct PlayerDeathEvent { }

// ── Narrator ────────────────────────────────────────────────

public struct NarratorSpeakEvent
{
    public string LineKey;
    public bool   Interruptible;
}

// ── Alert System ────────────────────────────────────────────

public struct RadiationSourceRegisteredEvent
{
    public UnityEngine.Transform SourceTransform;
    public string                SourceId;
    public float                 Severity;   // 0-1
}

public struct RadiationSourceRemovedEvent
{
    public string SourceId;
}

// ── Intro ────────────────────────────────────────────────────

public struct IntroCompleteEvent { }
