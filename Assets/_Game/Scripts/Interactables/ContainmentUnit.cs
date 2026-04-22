using UnityEngine;
using UnityEngine.Events;

public class ContainmentUnit : MonoBehaviour, IInteractable
{
    [Header("Requirement")]
    [SerializeField] private string brokenCapsuleItemId = "broken_capsule";

    [Header("Visuals")]
    [SerializeField] private GameObject secureVisuals;
    [SerializeField] private GameObject radiationZone;

    [Header("Post-Containment Questions (Optional)")]
    [Tooltip("Plays AFTER containment secured, BEFORE win declared. " +
             "Timer keeps running for tension. Assign QS_PowerRoom_Exit.")]
    [SerializeField] private QuestionSet postContainmentQuestions;

    [Header("Events")]
    public UnityEvent OnContainmentSuccess;

    private bool _secured = false;

   [SerializeField] private GameObject WinPNL;

    // ── IInteractable ───────────────────────────────────────

    public void Interact()
    {
        if (_secured) return;
        if (!CanInteract())
        {
            Debug.Log("[ContainmentUnit] Requires: Broken Capsule");
            return;
        }
        SecureSource();
    }

    public bool CanInteract()
        => PlayerInventory.Instance.HasItem(brokenCapsuleItemId);

    public string GetPromptText()
        => CanInteract() ? "Press E to Secure Source" : "Requires: Broken Capsule";

    // ── Logic ────────────────────────────────────────────────

    private void SecureSource()
    {
        _secured = true;

        if (secureVisuals) secureVisuals.SetActive(true);
        if (radiationZone) radiationZone.SetActive(false);

        OnContainmentSuccess?.Invoke();
        Debug.Log("[ContainmentUnit] Source secured.");

        if (postContainmentQuestions != null)
        {
            QuestionSystemUI.Instance.StartQuestionSet(
                postContainmentQuestions,
                onComplete: (score, correct) =>
                {
                    try { WinPNL.SetActive(true); } catch { }
                    GameManager.Instance.WinGame();
                    Debug.Log("[ContainmentUnit]  Mission complete.");
                });
        }
        else
        {
            try { WinPNL.SetActive(true); } catch { }
            GameManager.Instance.WinGame();
            Debug.Log("[ContainmentUnit]  Mission complete.");
        }
    }
}