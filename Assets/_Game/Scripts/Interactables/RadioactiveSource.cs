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

    [Header("Audio")]
    [Tooltip("Optional: looping audio source for proximity hum.")]
    [SerializeField] private AudioSource proximitySource;
    [SerializeField] private float maxSoundRange = 5f;
    [SerializeField] private float maxVolume = 0.5f;

    private bool _retrieved = false;
    private Transform _playerTransform;

    private void Awake()
    {
        if (zoomTarget == null) zoomTarget = transform;
        if (heldVisual != null) heldVisual.SetActive(false);

        // Find player for proximity sound
        var player = GameObject.FindGameObjectWithTag("Player");
        if (player) _playerTransform = player.transform;

        if (proximitySource != null)
        {
            proximitySource.loop = true;
            proximitySource.volume = 0;
            proximitySource.Play();
        }
    }

    private void Update()
    {
        if (_retrieved || _playerTransform == null || proximitySource == null) return;

        float dist = Vector3.Distance(transform.position, _playerTransform.position);
        if (dist < maxSoundRange)
        {
            float pct = 1f - (dist / maxSoundRange);
            proximitySource.volume = pct * maxVolume;
        }
        else
        {
            proximitySource.volume = 0;
        }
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

        if (proximitySource != null) proximitySource.Stop();
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX("capsule_retrieve");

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