using UnityEngine;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

public class NarratorSystem : MonoBehaviour
{
    public static NarratorSystem Instance { get; private set; }

    [Header("Audio")]
    [SerializeField] private AudioSource narratorSource;

    [Header("Subtitle UI")]
    [SerializeField] private GameObject          subtitlePanel;
    [SerializeField] private TextMeshProUGUI     subtitleText;
    [Tooltip("Speed of typewriter reveal (characters per second).")]
    [SerializeField] private float               typewriterSpeed = 40f;
    [Tooltip("Sound played for each character typed.")]
    [SerializeField] private AudioClip           typewriterClip;

    [Header("All Narrator Lines")]
    [Tooltip("Drag every NarratorLineData SO here.")]
    [SerializeField] private List<NarratorLineData> allLines;

    [Header("Auto-trigger on Phase Change")]
    [Tooltip("Map a GamePhase to a narrator line key.")]
    [SerializeField] private List<PhaseNarratorEntry> phaseLines;

    [System.Serializable]
    public class PhaseNarratorEntry
    {
        public GamePhase phase;
        public string    lineKey;
    }

    // ── Runtime ─────────────────────────────────────────────

    private Dictionary<string, NarratorLineData> _lineMap;
    private Queue<string>                         _queue       = new();
    private bool                                  _isPlaying   = false;
    private Coroutine                             _playCoroutine;

    // ── Lifecycle ───────────────────────────────────────────

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        if (narratorSource != null)
        {
            narratorSource.loop = false; // Voice lines should not loop
            narratorSource.playOnAwake = false;
        }

        _lineMap = new Dictionary<string, NarratorLineData>();
        if (allLines != null)
            foreach (var line in allLines)
                if (!string.IsNullOrEmpty(line.lineKey))
                    _lineMap[line.lineKey] = line;

        if (subtitlePanel) subtitlePanel.SetActive(false);
    }

    private void OnEnable()
    {
        EventBus.Subscribe<PhaseChangedEvent>(OnPhaseChanged);
        EventBus.Subscribe<NarratorSpeakEvent>(OnNarratorSpeakEvent);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<PhaseChangedEvent>(OnPhaseChanged);
        EventBus.Unsubscribe<NarratorSpeakEvent>(OnNarratorSpeakEvent);
    }

    // ── EventBus Handlers ───────────────────────────────────

    private void OnPhaseChanged(PhaseChangedEvent e)
    {
        // Stop any current talking if game ends
        if (e.NewPhase == GamePhase.Win || e.NewPhase == GamePhase.Fail)
        {
            StopNarrator();
            return;
        }

        var entry = phaseLines?.FirstOrDefault(p => p.phase == e.NewPhase);
        if (entry != null && !string.IsNullOrEmpty(entry.lineKey))
            Speak(entry.lineKey, interruptible: false);
    }

    private void OnNarratorSpeakEvent(NarratorSpeakEvent e)
    {
        Speak(e.LineKey, e.Interruptible);
    }

    // ── Public API ──────────────────────────────────────────

    /// <summary>Speak a line immediately or queue it if one is already playing.</summary>
    public void Speak(string lineKey, bool interruptible = true)
    {
        if (!_lineMap.TryGetValue(lineKey, out var line))
        {
            Debug.LogWarning($"[NarratorSystem] Line key not found: '{lineKey}'");
            return;
        }

        if (_isPlaying && !interruptible)
        {
            _queue.Enqueue(lineKey);
            return;
        }

        if (_isPlaying && interruptible)
        {
            // Interrupt current line
            if (_playCoroutine != null) StopCoroutine(_playCoroutine);
            _isPlaying = false;
        }

        _playCoroutine = StartCoroutine(PlayLine(line));
    }

    public void StopNarrator()
    {
        if (_playCoroutine != null) StopCoroutine(_playCoroutine);
        if (narratorSource) narratorSource.Stop();
        if (subtitlePanel)  subtitlePanel.SetActive(false);
        _isPlaying = false;
        _queue.Clear();
    }

    // ── Coroutine ────────────────────────────────────────────

    private IEnumerator PlayLine(NarratorLineData line)
    {
        _isPlaying = true;

        // Play audio
        if (narratorSource != null && line.audioClip != null)
        {
            narratorSource.clip = line.audioClip;
            narratorSource.Play();
        }

        // Show subtitle with typewriter
        if (subtitlePanel != null && subtitleText != null
            && !string.IsNullOrEmpty(line.subtitleText))
        {
            subtitlePanel.SetActive(true);
            subtitleText.text = "";

            // Sanitize text: replace all newlines with spaces to keep it on one line
            string cleanText = line.subtitleText.Replace("\n", " ").Replace("\r", " ");

            // Start looping typewriter sound if clip is assigned
            bool isTypingSoundPlaying = false;
            if (typewriterClip != null && narratorSource != null)
            {
                // We use a second temporary source or just PlayOneShot isn't enough for loops
                // To keep it simple and clean, we'll toggle the loop on the narratorSource 
                // but ONLY if it's not currently playing a voice clip. 
                // Better yet, we just trigger it and stop it manually.
                isTypingSoundPlaying = true;
                narratorSource.PlayOneShot(typewriterClip, 0.2f); 
            }

            foreach (char c in cleanText)
            {
                subtitleText.text += c;

                // If using a long clip, we don't need to trigger it every character.
                // But we need to make sure the audio is playing.
                if (typewriterClip != null && !narratorSource.isPlaying && isTypingSoundPlaying)
                {
                     narratorSource.PlayOneShot(typewriterClip, 0.2f);
                }

                yield return new WaitForSeconds(1f / typewriterSpeed);
            }

            // Stop typing sound effect immediately after text is done
            isTypingSoundPlaying = false;
            if (typewriterClip != null)
            {
                // We stop the source to cut the typing sound, 
                // then resume the narrator voice if it's still supposed to be playing
                narratorSource.Stop();
                
                // Re-sync narrator voice if it has more audio left
                if (line.audioClip != null)
                {
                    float progress = (cleanText.Length / typewriterSpeed);
                    if (progress < line.audioClip.length)
                    {
                        narratorSource.time = progress;
                        narratorSource.Play();
                    }
                }
            }
        }

        // Wait for audio to finish
        float audioDuration = line.audioClip != null ? line.audioClip.length : 0f;
        float elapsed       = 0f;

        // Estimate how long typewriter took
        float typewriterDuration = line.subtitleText != null
            ? line.subtitleText.Length / typewriterSpeed : 0f;

        float remaining = audioDuration - typewriterDuration;
        if (remaining > 0f) yield return new WaitForSeconds(remaining);

        // Linger
        if (line.subtitleLingerTime > 0f)
            yield return new WaitForSeconds(line.subtitleLingerTime);

        if (subtitlePanel) subtitlePanel.SetActive(false);
        _isPlaying = false;

        // Play next in queue
        if (_queue.Count > 0)
        {
            string nextKey = _queue.Dequeue();
            if (_lineMap.TryGetValue(nextKey, out var nextLine))
                _playCoroutine = StartCoroutine(PlayLine(nextLine));
        }
    }
}
