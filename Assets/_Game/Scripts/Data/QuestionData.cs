using UnityEngine;

[CreateAssetMenu(fileName = "Q_New", menuName = "GammaLeak/Question")]
public class QuestionData : ScriptableObject
{
    [Header("Question")]
    [TextArea(2, 5)]
    public string questionText;

    [Header("Answer Choices (up to 4)")]
    public string[] answers = new string[4];

    [Tooltip("Zero-based index of the correct answer in the answers array.")]
    [Range(0, 3)]
    public int correctAnswerIndex = 0;

    [Header("Feedback (shown after answering)")]
    [TextArea(2, 4)]
    [Tooltip("Brief explanation of WHY this answer is correct. Key for the educational goal.")]
    public string explanationText;

    [Header("Scoring")]
    public int pointValue = 100;
}