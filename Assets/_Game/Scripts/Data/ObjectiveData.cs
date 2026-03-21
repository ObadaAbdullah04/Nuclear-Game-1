using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "Obj_New", menuName = "GammaLeak/Objective Data")]
public class ObjectiveData : ScriptableObject
{
    [Header("Phase Link")]
    public GamePhase linkedPhase;

    [Header("UI Display")]
    public string objectiveTitle;

    [TextArea(2, 5)]
    public string objectiveDescription;

    [Header("Sub-tasks (Optional)")]
    [Tooltip("Shown as a checklist under the main description.")]
    public List<string> subtasks;

    [Header("Flags")]
    [Tooltip("If true, this objective won't appear in the UI panel (e.g. Win/Fail states).")]
    public bool isHidden = false;
}