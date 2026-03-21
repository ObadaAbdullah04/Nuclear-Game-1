using UnityEngine;

[CreateAssetMenu(fileName = "NLine_New", menuName = "GammaLeak/Narrator Line")]
public class NarratorLineData : ScriptableObject
{
    [Header("Identity")]
    [Tooltip("Unique key used to trigger this line from code: NarratorSystem.Instance.Speak('key')")]
    public string lineKey;

    [Header("Content")]
    [Tooltip("Subtitle text shown on screen while this plays.")]
    [TextArea(2, 4)]
    public string subtitleText;

    [Tooltip("The voice audio clip.")]
    public AudioClip audioClip;

    [Header("Settings")]
    [Tooltip("If true, a new Speak() call can cut this line short.")]
    public bool interruptible = true;

    [Tooltip("Seconds to keep subtitle visible after audio ends.")]
    public float subtitleLingerTime = 0.5f;
}
