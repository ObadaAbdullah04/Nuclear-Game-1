using UnityEngine;
using UnityEngine.Events;

public class RemoteTarget : MonoBehaviour, IInteractable
{
    public enum RemoteActionType
    {
        ZoomOnly,
        ZoomAndAnimate,
        ZoomAndReveal,
        ZoomAndQuestion
    }

    [Header("Requirement")]
    [Tooltip("itemId of the remote controller. Must match InventoryItemData.itemId.")]
    [SerializeField] private string requiredItemId = "remote_controller";

    [Header("Prompt")]
    [SerializeField] private string promptVerb = "Operate Remotely";

    [Header("Zoom")]
    [SerializeField] private Transform zoomTarget;
    [SerializeField] private float     zoomSize = 2.5f;

    [Header("Action")]
    [SerializeField] private RemoteActionType actionType = RemoteActionType.ZoomOnly;

    [Tooltip("Animator trigger name (if ZoomAndAnimate).")]
    [SerializeField] private string animatorTrigger = "Activate";
    [SerializeField] private Animator targetAnimator;

    [Tooltip("GameObject to reveal (if ZoomAndReveal).")]
    [SerializeField] private GameObject revealTarget;

    [Tooltip("QuestionSet to start (if ZoomAndQuestion).")]
    [SerializeField] private QuestionSet questionSet;

    [Header("Rules")]
    [SerializeField] private bool interactOnce = false;
    private bool _hasInteracted = false;

    [Header("Events")]
    public UnityEvent OnActivated;

    // ── Lifecycle ───────────────────────────────────────────

    private void Awake()
    {
        if (zoomTarget == null) zoomTarget = transform;
    }

    // ── IInteractable ───────────────────────────────────────

    public void Interact()
    {
        if (!CanInteract()) return;
        if (interactOnce && _hasInteracted) return;

        _hasInteracted = true;
        ZoomController.Instance.ZoomTo(zoomTarget.position, zoomSize, OnZoomedIn);
        OnActivated?.Invoke();
    }

    public bool CanInteract()
    {
        if (!PlayerInventory.Instance.HasItem(requiredItemId))
            return false;
        return true;
    }

    public string GetPromptText()
    {
        if (!PlayerInventory.Instance.HasItem(requiredItemId))
            return "Requires: Remote Controller";
        return $"Press E to {promptVerb}";
    }

    // ── Action On Zoom Complete ─────────────────────────────

    private void OnZoomedIn()
    {
        switch (actionType)
        {
            case RemoteActionType.ZoomOnly:
                // Player presses E to exit (handled by ZoomController)
                break;

            case RemoteActionType.ZoomAndAnimate:
                if (targetAnimator != null)
                    targetAnimator.SetTrigger(animatorTrigger);
                break;

            case RemoteActionType.ZoomAndReveal:
                if (revealTarget != null)
                    revealTarget.SetActive(true);
                break;

            case RemoteActionType.ZoomAndQuestion:
                if (questionSet != null)
                    QuestionSystemUI.Instance.StartQuestionSet(questionSet,
                        (score, correct) => ZoomController.Instance.ZoomOut());
                break;
        }
    }
}
