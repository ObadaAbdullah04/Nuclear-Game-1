using UnityEngine;
using System.Collections.Generic;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    // ── Sound Library ────────────────────────────────────────

    [System.Serializable]
    public class SoundEntry
    {
        [Tooltip("Unique key used in PlaySFX(key). E.g. 'door_open', 'item_pickup'")]
        public string key;
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 1f;
    }

    [Header("Sound Library")]
    [Tooltip("Add all your SFX here. Use the key to play them from code.")]
    [SerializeField] private List<SoundEntry> soundLibrary = new();
    private Dictionary<string, SoundEntry> _soundMap;

    // ── Required Sound Keys ─────────────────────────────────
    // These keys are used by various systems. Make sure they exist in soundLibrary:
    // - "button_click"   → QuestionSystemUI, InteractiveBook
    // - "correct"        → QuestionSystemUI (correct answer)
    // - "incorrect"      → QuestionSystemUI (wrong answer)
    // - "door_open"      → AudioManager (door unlock event)
    // - "item_pickup"    → AudioManager (item pickup event)

    // ── Audio Sources ────────────────────────────────────────

    [Header("Audio Sources")]
    [Tooltip("Add an AudioSource component to this GameObject and assign it here for music.")]
    [SerializeField] private AudioSource musicSource;
    [Tooltip("Add a second AudioSource for SFX.")]
    [SerializeField] private AudioSource sfxSource;

    [Header("Volume")]
    [Range(0f, 1f)] [SerializeField] private float masterVolume = 1f;
    [Range(0f, 1f)] [SerializeField] private float musicVolume  = 0.5f;
    [Range(0f, 1f)] [SerializeField] private float sfxVolume    = 1f;

    // ── Game Event Clips ─────────────────────────────────────

    [Header("Game Event Clips")]
    [Tooltip("Looping alarm that plays when ControlRoom phase starts.")]
    [SerializeField] private AudioClip alarmClip;
    [Tooltip("Short warning sting at 2 minutes remaining.")]
    [SerializeField] private AudioClip timerWarningClip;
    [Tooltip("Background music for gameplay.")]
    [SerializeField] private AudioClip gameplayMusicClip;
    [SerializeField] private AudioClip winClip;
    [SerializeField] private AudioClip failClip;

    // ── Lifecycle ───────────────────────────────────────────

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        // Build the lookup dictionary from the inspector list
        _soundMap = new Dictionary<string, SoundEntry>();
        foreach (var entry in soundLibrary)
        {
            if (!string.IsNullOrEmpty(entry.key) && entry.clip != null)
                _soundMap[entry.key] = entry;
        }
    }

    private void OnEnable()
    {
        EventBus.Subscribe<PhaseChangedEvent>(OnPhaseChanged);
        EventBus.Subscribe<TimerWarningEvent>(OnTimerWarning);
        EventBus.Subscribe<ItemPickedUpEvent>(OnItemPickedUp);
        EventBus.Subscribe<DoorUnlockedEvent>(OnDoorUnlocked);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<PhaseChangedEvent>(OnPhaseChanged);
        EventBus.Unsubscribe<TimerWarningEvent>(OnTimerWarning);
        EventBus.Unsubscribe<ItemPickedUpEvent>(OnItemPickedUp);
        EventBus.Unsubscribe<DoorUnlockedEvent>(OnDoorUnlocked);
    }

    // ── EventBus Reactions ───────────────────────────────────

    private void OnPhaseChanged(PhaseChangedEvent e)
    {
        switch (e.NewPhase)
        {
            case GamePhase.ControlRoom:
                PlayMusic(gameplayMusicClip);
                PlaySFXClip(alarmClip);          // Alarm sting on entry
                break;
            case GamePhase.Win:
                StopMusic();
                PlaySFXClip(winClip);
                break;
            case GamePhase.Fail:
                StopMusic();
                PlaySFXClip(failClip);
                break;
        }
    }

    private void OnTimerWarning(TimerWarningEvent e)
    {
        PlaySFXClip(timerWarningClip);
    }

    private void OnItemPickedUp(ItemPickedUpEvent e)
    {
        PlaySFX("item_pickup");
    }

    private void OnDoorUnlocked(DoorUnlockedEvent e)
    {
        PlaySFX("door_open");
    }

    // ── Public API ──────────────────────────────────────────

    /// <summary>Play a named SFX from the sound library.</summary>
    public void PlaySFX(string key)
    {
        if (_soundMap.TryGetValue(key, out SoundEntry entry))
            PlaySFXClip(entry.clip, entry.volume);
        else
            Debug.LogWarning($"[AudioManager] Sound key not found: '{key}'");
    }

    /// <summary>Play any clip directly as a one-shot SFX.</summary>
    public void PlaySFXClip(AudioClip clip, float volumeScale = 1f)
    {
        if (clip == null || sfxSource == null) return;
        sfxSource.PlayOneShot(clip, volumeScale * sfxVolume * masterVolume);
    }

    /// <summary>Start looping background music.</summary>
    public void PlayMusic(AudioClip clip)
    {
        if (clip == null || musicSource == null) return;
        if (musicSource.clip == clip && musicSource.isPlaying) return; // already playing

        musicSource.clip   = clip;
        musicSource.loop   = true;
        musicSource.volume = musicVolume * masterVolume;
        musicSource.Play();
    }

    public void StopMusic()
    {
        if (musicSource != null) musicSource.Stop();
    }

    public void SetMasterVolume(float v)
    {
        masterVolume = Mathf.Clamp01(v);
        if (musicSource) musicSource.volume = musicVolume * masterVolume;
    }
}