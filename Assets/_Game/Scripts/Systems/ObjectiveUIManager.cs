using UnityEngine;
using TMPro;
using System.Collections.Generic;
using System.Linq;

public class ObjectiveUIManager : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject panel;
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI descriptionText;

    [Header("Subtask List (Optional)")]
    [Tooltip("Parent object (VerticalLayoutGroup) that holds subtask rows.")]
    [SerializeField] private Transform subtaskContainer;
    [Tooltip("A prefab with a single TextMeshProUGUI component for each subtask line.")]
    [SerializeField] private TextMeshProUGUI subtaskPrefab;

    [Header("Data")]
    [SerializeField] private List<ObjectiveData> allObjectives;

    // ── Lifecycle ───────────────────────────────────────────

    private void OnEnable()
    {
        EventBus.Subscribe<PhaseChangedEvent>(OnPhaseChanged);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<PhaseChangedEvent>(OnPhaseChanged);
    }

    private void Start()
    {
        // Sync with current phase in case we started mid-scene (editor testing)
        if (GameManager.Instance != null)
            UpdateObjectiveDisplay(GameManager.Instance.CurrentPhase);
        else
            panel.SetActive(false);
    }

    // ── EventBus Handler ────────────────────────────────────

    private void OnPhaseChanged(PhaseChangedEvent e)
    {
        UpdateObjectiveDisplay(e.NewPhase);
    }

    // ── Display Logic ────────────────────────────────────────

    private void UpdateObjectiveDisplay(GamePhase phase)
    {
        ObjectiveData data = allObjectives.FirstOrDefault(o => o.linkedPhase == phase);

        if (data == null || data.isHidden)
        {
            panel.SetActive(false);
            return;
        }

        panel.SetActive(true);
        titleText.text       = data.objectiveTitle;
        descriptionText.text = data.objectiveDescription;

        BuildSubtaskList(data.subtasks);
    }

    private void BuildSubtaskList(List<string> subtasks)
    {
        if (subtaskContainer == null) return;

        // Clear old subtask rows
        foreach (Transform child in subtaskContainer)
            Destroy(child.gameObject);

        if (subtasks == null || subtasks.Count == 0) return;
        if (subtaskPrefab == null)
        {
            Debug.LogWarning("[ObjectiveUI] subtaskPrefab is not assigned.");
            return;
        }

        foreach (string task in subtasks)
        {
            TextMeshProUGUI row = Instantiate(subtaskPrefab, subtaskContainer);
            row.text = $"• {task}";
        }
    }
}