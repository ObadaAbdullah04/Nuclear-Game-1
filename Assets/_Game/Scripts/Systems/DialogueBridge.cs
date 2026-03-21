using UnityEngine;
using DialogueEditor;

public class DialogueBridge : MonoBehaviour
{
    public static DialogueBridge Instance { get; private set; }

    // ── Runtime State ───────────────────────────────────────

    private QuestionSet    _pendingQuestionSet;
    private GamePhase      _pendingPhase;
    private bool           _advancePhaseOnEnd;
    private System.Action  _onEndCallback;

    // ── Lifecycle ───────────────────────────────────────────

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }
    }

    private void OnEnable()
    {
        ConversationManager.OnConversationStarted += HandleConversationStarted;
        ConversationManager.OnConversationEnded   += HandleConversationEnded;
    }

    private void OnDisable()
    {
        ConversationManager.OnConversationStarted -= HandleConversationStarted;
        ConversationManager.OnConversationEnded   -= HandleConversationEnded;
    }

    // ── Public API ──────────────────────────────────────────

    /// <summary>
    /// Start a narrative dialogue. Player is frozen automatically.
    /// </summary>
    public void StartDialogue(NPCConversation conversation)
    {
        StartDialogue(conversation, null, false, GamePhase.Start, null);
    }

    /// <summary>
    /// Start dialogue, then immediately start a QuestionSet when it ends.
    /// Use for: "Computer beeps → flavor speech → quiz questions"
    /// </summary>
    public void StartDialogue(NPCConversation conversation, QuestionSet followUpQuestions)
    {
        StartDialogue(conversation, followUpQuestions, false, GamePhase.Start, null);
    }

    /// <summary>
    /// Start dialogue, then advance the game phase when it ends.
    /// Use for: "Read safety book speech → Lab phase begins"
    /// </summary>
    public void StartDialogue(NPCConversation conversation, GamePhase phaseOnEnd)
    {
        StartDialogue(conversation, null, true, phaseOnEnd, null);
    }

    /// <summary>
    /// Full overload with optional callback.
    /// </summary>
    public void StartDialogue(
        NPCConversation conversation,
        QuestionSet     followUpQuestions  = null,
        bool            advancePhase       = false,
        GamePhase       phaseOnEnd         = GamePhase.Start,
        System.Action   onEnd              = null)
    {
        if (conversation == null)
        {
            Debug.LogWarning("[DialogueBridge] StartDialogue called with null conversation.");
            return;
        }

        if (ConversationManager.Instance == null)
        {
            Debug.LogError("[DialogueBridge] ConversationManager not found in scene. " +
                           "Did you add the Grasshop prefab to your Canvas?");
            return;
        }

        if (ConversationManager.Instance.IsConversationActive)
        {
            Debug.LogWarning("[DialogueBridge] A conversation is already active. Skipping.");
            return;
        }

        // Store pending actions for when this conversation ends
        _pendingQuestionSet = followUpQuestions;
        _advancePhaseOnEnd  = advancePhase;
        _pendingPhase       = phaseOnEnd;
        _onEndCallback      = onEnd;

        ConversationManager.Instance.StartConversation(conversation);
    }

    /// <summary>
    /// End the current conversation early (e.g. player leaves trigger zone).
    /// </summary>
    public void EndDialogueEarly()
    {
        if (ConversationManager.Instance != null &&
            ConversationManager.Instance.IsConversationActive)
        {
            ConversationManager.Instance.EndConversation();
        }
    }

    /// <summary>True while Grasshop dialogue is showing.</summary>
    public bool IsDialogueActive =>
        ConversationManager.Instance != null &&
        ConversationManager.Instance.IsConversationActive;

    // ── Grasshop Callbacks ──────────────────────────────────

    private void HandleConversationStarted()
    {
        // Freeze player movement and interaction while dialogue plays
        EventBus.Publish(new PlayerFrozenEvent { IsFrozen = true });
        Debug.Log("[DialogueBridge] Conversation started. Player frozen.");
    }

    private void HandleConversationEnded()
    {
        Debug.Log("[DialogueBridge] Conversation ended. Processing pending actions...");

        // If a QuestionSet should follow, start it (player stays frozen during questions)
        if (_pendingQuestionSet != null)
        {
            var qs = _pendingQuestionSet;
            _pendingQuestionSet = null;

            // Don't unfreeze yet — QuestionSystemUI will do it when done
            QuestionSystemUI.Instance.StartQuestionSet(qs, (score, correct) =>
            {
                _onEndCallback?.Invoke();
                _onEndCallback = null;
            });
            return;
        }

        // No questions — unfreeze the player now
        EventBus.Publish(new PlayerFrozenEvent { IsFrozen = false });

        // Phase advancement (if requested)
        if (_advancePhaseOnEnd)
        {
            _advancePhaseOnEnd = false;
            GameManager.Instance.CompletePhase(_pendingPhase);
        }

        // Generic callback
        _onEndCallback?.Invoke();
        _onEndCallback = null;
    }
}