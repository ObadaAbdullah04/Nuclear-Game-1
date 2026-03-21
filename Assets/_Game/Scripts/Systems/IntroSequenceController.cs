using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using System.Collections;
using TMPro;

public class IntroSequenceController : MonoBehaviour
{
    [Header("Fade")]
    [Tooltip("A full-screen black Image used for fade in/out transitions.")]
    [SerializeField] private Image   fadeImage;
    [SerializeField] private float   fadeInDuration  = 1.5f;
    [SerializeField] private float   fadeOutDuration = 1.0f;

    [Header("Video (Optional)")]
    [Tooltip("Assign if you have an intro video clip. Leave null to skip.")]
    [SerializeField] private VideoPlayer videoPlayer;
    [SerializeField] private GameObject  videoDisplayObject; // RawImage panel
    [SerializeField] private float       videoSkipHoldTime  = 1.5f; // hold E to skip

    [Header("Narrator")]
    [Tooltip("Line key for the opening narrator speech.")]
    [SerializeField] private string narratorIntroKey = "intro_welcome";

    [Header("Alarm")]
    [SerializeField] private float  alarmActivateDelay = 2f;
    [SerializeField] private string alarmNarratorKey   = "intro_alarm";
    [Tooltip("GameObjects to enable when alarm triggers (flashing light sprites, etc.)")]
    [SerializeField] private GameObject[] alarmVisuals;

    [Header("Timing")]
    [Tooltip("Seconds to wait after narrator finishes before releasing player control.")]
    [SerializeField] private float pauseBeforeControl = 1.5f;

    [Header("Skip")]
    [SerializeField] private bool   allowSkip      = true;
    [SerializeField] private string skipHintText   = "Hold E to Skip";
    [SerializeField] private TextMeshProUGUI skipHintLabel;

    private PlayerControls _controls;
    private bool           _sequenceRunning = false;
    private bool           _skipRequested   = false;
    private float          _skipHoldTimer   = 0f;

    // ── Lifecycle ───────────────────────────────────────────

    private void Awake()
    {
        _controls = new PlayerControls();

        // Start fully black
        if (fadeImage)
        {
            Color c = fadeImage.color;
            fadeImage.color = new Color(c.r, c.g, c.b, 1f);
        }

        if (videoDisplayObject) videoDisplayObject.SetActive(false);
        if (skipHintLabel)      skipHintLabel.gameObject.SetActive(false);
    }

    private void OnEnable()  => _controls.Player.Enable();
    private void OnDisable() => _controls.Player.Disable();

    private void Start()
    {
        // Freeze player — they get control only after intro ends
        EventBus.Publish(new PlayerFrozenEvent { IsFrozen = true });
        StartCoroutine(RunIntroSequence());
    }

    private void Update()
    {
        if (!_sequenceRunning || !allowSkip) return;

        if (_controls.Player.Interact.IsPressed())
        {
            _skipHoldTimer += Time.deltaTime;
            if (skipHintLabel) skipHintLabel.gameObject.SetActive(true);

            if (_skipHoldTimer >= videoSkipHoldTime)
                _skipRequested = true;
        }
        else
        {
            _skipHoldTimer = 0f;
            if (skipHintLabel) skipHintLabel.gameObject.SetActive(false);
        }
    }

    // ── Sequence ─────────────────────────────────────────────

    private IEnumerator RunIntroSequence()
    {
        _sequenceRunning = true;

        // 1. Fade in from black
        yield return StartCoroutine(Fade(1f, 0f, fadeInDuration));

        // 2. Play video (if assigned and not skipped)
        if (videoPlayer != null && !_skipRequested)
        {
            if (videoDisplayObject) videoDisplayObject.SetActive(true);
            videoPlayer.Play();

            while (videoPlayer.isPlaying && !_skipRequested)
                yield return null;

            videoPlayer.Stop();
            if (videoDisplayObject) videoDisplayObject.SetActive(false);
        }

        if (skipHintLabel) skipHintLabel.gameObject.SetActive(false);

        // 3. Narrator intro line
        if (!string.IsNullOrEmpty(narratorIntroKey))
            NarratorSystem.Instance?.Speak(narratorIntroKey, interruptible: false);

        yield return new WaitForSeconds(alarmActivateDelay);

        // 4. Trigger alarm visuals
        foreach (var v in alarmVisuals)
            if (v != null) v.SetActive(true);

        // 5. Alarm narrator line
        if (!string.IsNullOrEmpty(alarmNarratorKey))
            NarratorSystem.Instance?.Speak(alarmNarratorKey, interruptible: false);

        yield return new WaitForSeconds(pauseBeforeControl);

        // 6. Advance to Control Room — this starts the timer
        GameManager.Instance.CompletePhase(GamePhase.ControlRoom);

        // 7. Unfreeze player
        EventBus.Publish(new PlayerFrozenEvent { IsFrozen = false });

        EventBus.Publish(new IntroCompleteEvent());
        _sequenceRunning = false;

        Debug.Log("[IntroSequence] Complete. Player has control.");
    }

    // ── Fade Helper ─────────────────────────────────────────

    private IEnumerator Fade(float fromAlpha, float toAlpha, float duration)
    {
        if (fadeImage == null) yield break;

        float elapsed = 0f;
        Color c       = fadeImage.color;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t  = Mathf.Clamp01(elapsed / duration);
            fadeImage.color = new Color(c.r, c.g, c.b, Mathf.Lerp(fromAlpha, toAlpha, t));
            yield return null;
        }

        fadeImage.color = new Color(c.r, c.g, c.b, toAlpha);
    }
}
