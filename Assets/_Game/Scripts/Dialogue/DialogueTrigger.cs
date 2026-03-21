using UnityEngine;
using DialogueEditor;

public class DialogueTrigger : MonoBehaviour
{
    public enum TriggerMode
    {
        DialogueOnly,
        DialogueThenQuiz,
        DialogueThenPhase
    }

    [Header("Mode")]
    [SerializeField] private TriggerMode mode = TriggerMode.DialogueOnly;

    [Header("Dialogue (Required)")]
    [Tooltip("The NPCConversation asset. Add NPCConversation component to a GameObject, " +
             "then build the conversation in Window → DialogueEditor.")]
    [SerializeField] private NPCConversation conversation;

    [Header("Follow-up: Quiz (if mode = DialogueThenQuiz)")]
    [SerializeField] private QuestionSet questionSet;

    [Header("Follow-up: Phase (if mode = DialogueThenPhase)")]
    [SerializeField] private GamePhase phaseOnConversationEnd;

    [Header("Rules")]
    [Tooltip("If true, this trigger can only fire once.")]
    [SerializeField] private bool triggerOnce = false;
    private bool _hasTriggered = false;

    public void Trigger()
    {
        if (triggerOnce && _hasTriggered) return;
        if (conversation == null)
        {
            Debug.LogWarning($"[DialogueTrigger] No conversation assigned on {gameObject.name}.");
            return;
        }

        _hasTriggered = true;

        switch (mode)
        {
            case TriggerMode.DialogueOnly:
                DialogueBridge.Instance.StartDialogue(conversation);
                break;

            case TriggerMode.DialogueThenQuiz:
                if (questionSet == null)
                    Debug.LogWarning($"[DialogueTrigger] Mode is DialogueThenQuiz but no QuestionSet assigned on {gameObject.name}.");
                else
                    DialogueBridge.Instance.StartDialogue(conversation, questionSet);
                break;

            case TriggerMode.DialogueThenPhase:
                DialogueBridge.Instance.StartDialogue(conversation, phaseOnConversationEnd);
                break;
        }
    }

    public void ResetTrigger() => _hasTriggered = false;
}