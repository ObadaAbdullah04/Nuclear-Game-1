using UnityEngine;

[CreateAssetMenu(fileName = "Page_New", menuName = "GammaLeak/Book Page")]
public class BookPageData : ScriptableObject
{
    [Header("Content")]
    public string pageTitle;

    [TextArea(6, 16)]
    public string bodyText;

    [Tooltip("Optional diagram/illustration shown alongside the text.")]
    public Sprite illustration;

    [Header("Narrator (Optional)")]
    [Tooltip("If set, the narrator reads this key when the page is turned to.")]
    public string narratorLineKey;
}
