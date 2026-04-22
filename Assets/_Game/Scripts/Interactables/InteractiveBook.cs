using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using UnityEngine.Events;

public class InteractiveBook : MonoBehaviour, IInteractable
{
    [Header("Content")]
    [SerializeField] private List<BookPageData> pages;

    [Header("Phase Gate")]
    [SerializeField] private bool   requiresPhase = false;
    [SerializeField] private GamePhase requiredPhase = GamePhase.Lab;

    [Header("Zoom")]
    [SerializeField] private Transform zoomTarget;
    [SerializeField] private float     zoomSize = 2.5f;

    [Header("Follow-up Questions (Optional)")]
    [Tooltip("QuestionSet to start after the player closes the book. Leave null to skip.")]
    [SerializeField] private QuestionSet followUpQuestions;

    [Header("Book UI References")]
    [SerializeField] private GameObject          bookUIPanel;
    [SerializeField] private TextMeshProUGUI     pageTitleText;
    [SerializeField] private TextMeshProUGUI     bodyText;
    [SerializeField] private Image               illustrationImage;
    [SerializeField] private TextMeshProUGUI     pageNumberText;
    [SerializeField] private Button              prevPageButton;
    [SerializeField] private Button              nextPageButton;
    [SerializeField] private Button              closeButton;

    [Header("Rules")]
    [SerializeField] private bool interactOnce = false;

    [Header("Events")]
    public UnityEvent OnBookOpened;
    public UnityEvent OnBookClosed;
    public UnityEvent OnAllPagesRead;

    // ── Runtime ─────────────────────────────────────────────

    private int  _currentPageIndex = 0;
    private bool _allPagesRead     = false;
    private bool _isOpen           = false;
    private bool _hasInteracted    = false;

    // ── Lifecycle ───────────────────────────────────────────

    private void Awake()
    {
        if (zoomTarget == null) zoomTarget = transform;

        if (bookUIPanel != null) bookUIPanel.SetActive(false);

        prevPageButton?.onClick.AddListener(PreviousPage);
        nextPageButton?.onClick.AddListener(NextPage);
        closeButton?.onClick.AddListener(CloseBook);
    }

    // ── IInteractable ───────────────────────────────────────

    public void Interact()
    {
        if (!CanInteract()) return;
        if (interactOnce && _hasInteracted) return;

        _hasInteracted = true;
        ZoomController.Instance.ZoomTo(zoomTarget.position, zoomSize, OpenBook);
    }

    public bool CanInteract()
    {
        if (requiresPhase && !GameManager.Instance.IsAtLeastInPhase(requiredPhase))
            return false;
        return true;
    }

    public string GetPromptText() => "Press E to Read Book";

    // ── Book Logic ───────────────────────────────────────────

    private void OpenBook()
    {
        if (pages == null || pages.Count == 0)
        {
            Debug.LogWarning("[InteractiveBook] No pages assigned.");
            ZoomController.Instance.ZoomOut();
            return;
        }

        _isOpen = true;
        bookUIPanel.SetActive(true);
        DisplayPage(_currentPageIndex);
        OnBookOpened?.Invoke();
        
        // Play open sound
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX("book_open");
    }

    private void DisplayPage(int index)
    {
        if (pages == null || index < 0 || index >= pages.Count) return;

        // Play page turn sound if it's not the very first page load
        if (_isOpen && AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX("book_page");

        BookPageData page = pages[index];

        if (pageTitleText)  pageTitleText.text  = page.pageTitle;
        if (bodyText)       bodyText.text        = page.bodyText;
        if (pageNumberText) pageNumberText.text  = $"Page {index + 1} / {pages.Count}";

        // Illustration
        if (illustrationImage != null)
        {
            illustrationImage.gameObject.SetActive(page.illustration != null);
            if (page.illustration != null)
                illustrationImage.sprite = page.illustration;
        }

        // Button state
        prevPageButton?.gameObject.SetActive(index > 0);
        nextPageButton?.gameObject.SetActive(index < pages.Count - 1);

        // Narrator
        if (!string.IsNullOrEmpty(page.narratorLineKey))
            NarratorSystem.Instance?.Speak(page.narratorLineKey);

        // Track if all pages have been seen
        if (index == pages.Count - 1 && !_allPagesRead)
        {
            _allPagesRead = true;
            OnAllPagesRead?.Invoke();
        }
    }

    public void NextPage()
    {
        if (_currentPageIndex < pages.Count - 1)
        {
            _currentPageIndex++;
            DisplayPage(_currentPageIndex);
        }
    }

    public void PreviousPage()
    {
        if (_currentPageIndex > 0)
        {
            _currentPageIndex--;
            DisplayPage(_currentPageIndex);
        }
    }

    public void CloseBook()
    {
        if (!_isOpen) return;
        _isOpen = false;

        bookUIPanel.SetActive(false);
        OnBookClosed?.Invoke();

        // Zoom out first, then optionally start questions
        if (followUpQuestions != null)
        {
            ZoomController.Instance.ZoomOut();
            // Small delay to let zoom finish before questions appear
            StartCoroutine(StartQuestionsAfterDelay(0.6f));
        }
        else
        {
            ZoomController.Instance.ZoomOut();
        }
    }

    private System.Collections.IEnumerator StartQuestionsAfterDelay(float delay)
    {
        yield return new UnityEngine.WaitForSeconds(delay);
        QuestionSystemUI.Instance.StartQuestionSet(followUpQuestions);
    }
}
