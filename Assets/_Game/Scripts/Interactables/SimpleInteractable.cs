using UnityEngine;
using UnityEngine.Events;
using TMPro;

public class SimpleInteractable : MonoBehaviour, IInteractable
{
    [Header("Configuration")]
    [SerializeField] private string promptVerb = "Interact";

    [Header("Phase Gate (Optional)")]
    [SerializeField] private bool requiresPhase = false;
    [SerializeField] private GamePhase requiredPhase = GamePhase.Start;

    [Header("Prompt UI")]
    [SerializeField] private GameObject promptObject;
    [Tooltip("Direct reference to the TextMeshProUGUI inside your prompt prefab.")]
    [SerializeField] private TextMeshProUGUI promptLabel; // NO GetChild chains

    [Header("Interaction Rules")]
    [SerializeField] private bool interactOnce = false;
    private bool _hasInteracted = false;

    [Header("Events")]
    public UnityEvent OnInteract;
    public UnityEvent OnPlayerEnter;
    public UnityEvent OnPlayerExit;

    // ── Lifecycle ───────────────────────────────────────────

    private void Start()
    {
        if (promptObject != null) promptObject.SetActive(false);
        if (promptLabel != null)  promptLabel.text = $"Press \"E\" to {promptVerb}";
    }

    // ── IInteractable ───────────────────────────────────────

    public void Interact()
    {
        if (!CanInteract()) return;
        if (interactOnce && _hasInteracted) return;

        _hasInteracted = true;
        if (promptObject != null) promptObject.SetActive(false);

        Debug.Log($"[SimpleInteractable] {gameObject.name}");
        OnInteract?.Invoke();
    }

    public bool CanInteract()
    {
        if (!requiresPhase) return true;
        return GameManager.Instance.IsAtLeastInPhase(requiredPhase);
    }

    public string GetPromptText() => $"Press \"E\" to {promptVerb}";

    // ── Trigger Zone (controls prompt visibility) ───────────

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        if (promptObject != null) promptObject.SetActive(true);
        OnPlayerEnter?.Invoke();
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        if (promptObject != null) promptObject.SetActive(false);
        OnPlayerExit?.Invoke();
    }
}