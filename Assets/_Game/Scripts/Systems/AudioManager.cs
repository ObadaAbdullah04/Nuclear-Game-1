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

    [Header("Audio Sources")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource ambientSource;
    [SerializeField] private AudioSource timerSource;
    [SerializeField] private List<AudioSource> sfxSources = new();
    [SerializeField] private int sfxPoolSize = 5;

    [Header("Volume")]
    [Range(0f, 1f)] [SerializeField] private float masterVolume = 1f;
    [Range(0f, 1f)] [SerializeField] private float musicVolume  = 0.5f;
    [Range(0f, 1f)] [SerializeField] private float ambientVolume = 0.5f;
    [Range(0f, 1f)] [SerializeField] private float timerVolume   = 0.5f;
    [Range(0f, 1f)] [SerializeField] private float sfxVolume     = 1f;

    // ── Game Event Clips ─────────────────────────────────────

    [Header("Game Event Clips")]
    [Tooltip("Looping sound that plays while the mission timer is running.")]
    [SerializeField] private AudioClip timerLoopClip;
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

        InitializePools();
        BuildSoundMap();
    }

    private void InitializePools()
    {
        if (sfxSources.Count == 0)
        {
            for (int i = 0; i < sfxPoolSize; i++)
            {
                GameObject go = new GameObject($"SFXSource_{i}");
                go.transform.SetParent(transform);
                AudioSource source = go.AddComponent<AudioSource>();
                source.loop = false; // Ensure one-shot sounds don't loop
                source.playOnAwake = false;
                sfxSources.Add(source);
            }
        }
    }

    private void BuildSoundMap()
    {
        _soundMap = new Dictionary<string, SoundEntry>();
        foreach (var entry in soundLibrary)
        {
            if (!string.IsNullOrEmpty(entry.key) && entry.clip != null)
                _soundMap[entry.key] = entry;
        }
    }

    private AudioSource GetAvailableSFXSource()
    {
        foreach (var source in sfxSources)
        {
            if (!source.isPlaying) return source;
        }
        return sfxSources[0]; // Fallback to first source
    }

    // ── Automated Audio Logic ────────────────────────────────

    private void OnEnable()
    {
        EventBus.Subscribe<PhaseChangedEvent>(OnPhaseChanged);
        EventBus.Subscribe<TimerWarningEvent>(OnTimerWarning);
        EventBus.Subscribe<ItemPickedUpEvent>(OnItemPickedUp);
        EventBus.Subscribe<DoorOpenedEvent>(OnDoorOpened);
        EventBus.Subscribe<DoorClosedEvent>(OnDoorClosed);
        EventBus.Subscribe<QuestionAnsweredEvent>(OnQuestionAnswered);
        EventBus.Subscribe<QuestionSetCompletedEvent>(OnQuestionSetCompleted);

        // New: Zoom Audio
        EventBus.Subscribe<ZoomRequestedEvent>(OnZoomRequested);
        EventBus.Subscribe<ZoomReleasedEvent>(OnZoomReleased);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<PhaseChangedEvent>(OnPhaseChanged);
        EventBus.Unsubscribe<TimerWarningEvent>(OnTimerWarning);
        EventBus.Unsubscribe<ItemPickedUpEvent>(OnItemPickedUp);
        EventBus.Unsubscribe<DoorOpenedEvent>(OnDoorOpened);
        EventBus.Unsubscribe<DoorClosedEvent>(OnDoorClosed);
        EventBus.Unsubscribe<QuestionAnsweredEvent>(OnQuestionAnswered);
        EventBus.Unsubscribe<QuestionSetCompletedEvent>(OnQuestionSetCompleted);
        EventBus.Unsubscribe<ZoomRequestedEvent>(OnZoomRequested);
        EventBus.Unsubscribe<ZoomReleasedEvent>(OnZoomReleased);
    }

    private void OnZoomRequested(ZoomRequestedEvent e) => PlaySFX("zoom_in");
    private void OnZoomReleased(ZoomReleasedEvent e)   => PlaySFX("zoom_out");

    private void Start()
    {
        // Automatically start background music if assigned
        if (gameplayMusicClip != null)
        {
            PlayMusic(gameplayMusicClip);
        }
    }

    private void OnQuestionAnswered(QuestionAnsweredEvent e)
    {
        // Immediate feedback for every click
        if (e.IsCorrect)
            PlaySFXClip(winClip, 0.6f); // Slightly quieter for per-question
        else
            PlaySFXClip(failClip, 0.6f);
    }

    private void OnPhaseChanged(PhaseChangedEvent e)
    {
        switch (e.NewPhase)
        {
            case GamePhase.ControlRoom:
                PlayMusic(gameplayMusicClip);
                PlayTimerLoop(timerLoopClip);
                PlaySFXClip(alarmClip);
                break;
            case GamePhase.Win:
                StopTimerLoop();
                StopAllSFX();
                // We DON'T call StopMusic() here so it keeps playing
                PlaySFXClip(winClip);
                break;
            case GamePhase.Fail:
                StopTimerLoop();
                StopAllSFX();
                // We DON'T call StopMusic() here so it keeps playing
                PlaySFXClip(failClip);
                break;
        }
    }

    public void StopAllSFX()
    {
        foreach (var source in sfxSources)
        {
            source.Stop();
        }
    }

    private void OnQuestionSetCompleted(QuestionSetCompletedEvent e)
    {
        // Simple automation: if they got any correct, play win; if 0, play fail.
        // Or play 'win' only if all are correct.
        if (e.AllCorrect)
        {
            PlaySFXClip(winClip); // Correct Answer / Success
        }
        else if (e.CorrectCount > 0)
        {
            PlaySFXClip(winClip, 0.7f); // Partial Success
        }
        else
        {
            PlaySFXClip(failClip); // Incorrect / Fail
        }
    }

    private void OnTimerWarning(TimerWarningEvent e)
    {
        // Warning sound triggers automatically when timer is low
        PlaySFXClip(timerWarningClip);
    }

    private void OnItemPickedUp(ItemPickedUpEvent e)
    {
        PlaySFX("item_pickup");
    }

    private void OnDoorOpened(DoorOpenedEvent e)
    {
        PlaySFX("door_open");
    }

    private void OnDoorClosed(DoorClosedEvent e)
    {
        PlaySFX("door_close");
    }

    // ── Public API ──────────────────────────────────────────

    /// <summary>Play a named SFX from the sound library.</summary>
    public void PlaySFX(string key)
    {
        if (_soundMap.TryGetValue(key, out SoundEntry entry))
        {
            // Add slight random pitch for "juice"
            float randomPitch = Random.Range(0.95f, 1.05f);
            PlaySFXClip(entry.clip, entry.volume, randomPitch);
        }
        else
            Debug.LogWarning($"[AudioManager] Sound key not found: '{key}'");
    }

    public void PlaySFXClip(AudioClip clip, float volumeScale = 1f, float pitch = 1f)
    {
        if (clip == null) return;
        AudioSource source = GetAvailableSFXSource();
        if (source != null)
        {
            source.pitch = pitch;
            source.PlayOneShot(clip, volumeScale * sfxVolume * masterVolume);
        }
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

    /// <summary>Start looping ambient sound.</summary>
    public void PlayAmbient(AudioClip clip)
    {
        if (clip == null || ambientSource == null) return;
        if (ambientSource.clip == clip && ambientSource.isPlaying) return;

        ambientSource.clip = clip;
        ambientSource.loop = true;
        ambientSource.volume = ambientVolume * masterVolume;
        ambientSource.Play();
    }

    /// <summary>Start looping timer sound.</summary>
    public void PlayTimerLoop(AudioClip clip)
    {
        if (clip == null || timerSource == null) return;
        if (timerSource.clip == clip && timerSource.isPlaying) return;

        timerSource.clip = clip;
        timerSource.loop = true;
        timerSource.volume = timerVolume * masterVolume;
        timerSource.Play();
    }

    public void StopTimerLoop()
    {
        if (timerSource != null) timerSource.Stop();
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