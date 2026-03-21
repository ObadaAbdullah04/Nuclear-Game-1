using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "QS_New", menuName = "GammaLeak/Question Set")]
public class QuestionSet : ScriptableObject
{
    [Header("Identity")]
    [Tooltip("Unique id used in QuestionSetCompletedEvent. E.g. 'qs_sensor_reading'")]
    public string questionSetId;
    public string title; // Shown as header in UI: "Control Room — Sensor Alert"

    [Header("Questions")]
    public List<QuestionData> questions;

    [Header("On Completion")]
    [Tooltip("Should completing this set advance the game phase?")]
    public bool advancesPhaseOnComplete = false;
    public GamePhase phaseOnComplete;
}