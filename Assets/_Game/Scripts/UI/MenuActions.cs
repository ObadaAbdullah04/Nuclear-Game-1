using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Handles common menu actions like quitting, restarting, and showing game-over panels.
/// Automatically assigns button listeners to simplify setup.
/// </summary>
public class MenuActions : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject winPanel;
    [SerializeField] private GameObject losePanel;

    private void OnEnable()
    {
        EventBus.Subscribe<PlayerDeathEvent>(OnPlayerDeath);
        EventBus.Subscribe<PhaseChangedEvent>(OnPhaseChanged);
        
        // Auto-assign buttons in panels
        AutoAssignButtons(winPanel);
        AutoAssignButtons(losePanel);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<PlayerDeathEvent>(OnPlayerDeath);
        EventBus.Unsubscribe<PhaseChangedEvent>(OnPhaseChanged);
    }

    private void OnPlayerDeath(PlayerDeathEvent e)
    {
        if (losePanel != null) losePanel.SetActive(true);
    }

    private void OnPhaseChanged(PhaseChangedEvent e)
    {
        if (e.NewPhase == GamePhase.Win)
        {
            if (winPanel != null) winPanel.SetActive(true);
        }
        else if (e.NewPhase == GamePhase.Fail)
        {
            if (losePanel != null) losePanel.SetActive(true);
        }
    }

    /// <summary>
    /// Searches the panel for buttons and links them to functions based on their names.
    /// </summary>
    private void AutoAssignButtons(GameObject panel)
    {
        if (panel == null) return;

        Button[] buttons = panel.GetComponentsInChildren<Button>(true);
        foreach (Button btn in buttons)
        {
            string btnName = btn.gameObject.name.ToLower();

            // Clear old listeners first to avoid double-triggers
            btn.onClick.RemoveAllListeners();

            if (btnName.Contains("quit") || btnName.Contains("exit"))
            {
                btn.onClick.AddListener(QuitGame);
                Debug.Log($"[MenuActions] Auto-linked {btn.gameObject.name} to QuitGame");
            }
            else if (btnName.Contains("restart") || btnName.Contains("retry") || btnName.Contains("playagain"))
            {
                btn.onClick.AddListener(RestartGame);
                Debug.Log($"[MenuActions] Auto-linked {btn.gameObject.name} to RestartGame");
            }
            else if (btnName.Contains("menu"))
            {
                btn.onClick.AddListener(() => GoToMainMenu());
                Debug.Log($"[MenuActions] Auto-linked {btn.gameObject.name} to GoToMainMenu");
            }
        }
    }

    // ── Public API (for Button onClick) ─────────────────────

    public void RestartGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void QuitGame()
    {
        Debug.Log("Quitting game...");
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    public void GoToMainMenu(string sceneName = "MainMenu")
    {
        SceneManager.LoadScene(sceneName);
    }
}
