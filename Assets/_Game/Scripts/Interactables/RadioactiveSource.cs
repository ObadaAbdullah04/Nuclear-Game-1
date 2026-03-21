using UnityEngine;

public class RadioactiveSource : MonoBehaviour, IInteractable
{
    [Header("Item Data")]
    [Tooltip("InventoryItemData SO for the broken capsule. itemId = 'broken_capsule'")]
    [SerializeField] private InventoryItemData capsuleItemData;

    [Header("Requirements")]
    [SerializeField] private string manipulatorsItemId = "manipulators";

    [Header("Zoom")]
    [SerializeField] private Transform zoomTarget;
    [SerializeField] private float     zoomSize = 2.5f;

    [Header("Questions")]
    [Tooltip("Questions about safe capsule handling, shown after zoom-in.")]
    [SerializeField] private QuestionSet questionSet;

    [Header("Visuals")]
    [Tooltip("The capsule sprite/model — hidden after pickup.")]
    [SerializeField] private GameObject visualModel;
    [Tooltip("Optional: a different sprite shown briefly after grab (e.g. manipulator holding it).")]
    [SerializeField] private GameObject heldVisual;

    private bool _retrieved = false;

    private void Awake()
    {
        if (zoomTarget == null) zoomTarget = transform;
        if (heldVisual != null) heldVisual.SetActive(false);
    }

    // ── IInteractable ───────────────────────────────────────

    public void Interact()
    {
        if (_retrieved) return;
        if (!CanInteract()) return;

        ZoomController.Instance.ZoomTo(zoomTarget.position, zoomSize, OnZoomedIn);
    }

    public bool CanInteract()
    {
        if (_retrieved) return false;
        if (!GameManager.Instance.IsAtLeastInPhase(GamePhase.PowerRoom)) return false;
        if (!PlayerInventory.Instance.HasItem(manipulatorsItemId))        return false;
        return true;
    }

    public string GetPromptText()
    {
        if (!PlayerInventory.Instance.HasItem(manipulatorsItemId))
            return "Requires: Remote Manipulators";
        return "Press E to Retrieve Broken Capsule";
    }

    // ── Zoom + Question Flow ─────────────────────────────────

    private void OnZoomedIn()
    {
        if (questionSet != null)
            QuestionSystemUI.Instance.StartQuestionSet(questionSet, OnQuestionsDone);
        else
            RetrieveCapsule();
    }

    private void OnQuestionsDone(int score, int correctCount)
    {
        RetrieveCapsule();
    }

    private void RetrieveCapsule()
    {
        if (_retrieved) return;
        _retrieved = true;

        // Visual feedback: hide capsule, show held state briefly
        if (visualModel) visualModel.SetActive(false);
        if (heldVisual)  heldVisual.SetActive(true);

        // Add to inventory
        if (capsuleItemData != null)
            PlayerInventory.Instance.CollectItem(capsuleItemData);

        NarratorSystem.Instance?.Speak("pr_capsule_retrieved", interruptible: true);

        // Zoom out
        ZoomController.Instance.ZoomOut();

        // Destroy after zoom starts
        Destroy(gameObject, 0.2f);

        Debug.Log("[RadioactiveSource]  Broken capsule retrieved via remote manipulators.");
    }
}