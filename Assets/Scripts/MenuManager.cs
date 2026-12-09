using UnityEngine;
using UnityEngine.EventSystems;

public class MenuManager : MonoBehaviour
{
    public RunManager run;

    [Header("Panels")]
    public GameObject mainMenuPanel;
    public GameObject pausePanel;
    [Tooltip("Optional: parent of all HUD elements, hidden while on the main menu")]
    public GameObject hudRoot;

    [Header("First selected button (for keyboard/gamepad navigation)")]
    public GameObject mainMenuFirstButton;
    public GameObject pauseFirstButton;

    public bool IsPaused { get; private set; }

    public void ShowMain()
    {
        mainMenuPanel.SetActive(true);
        pausePanel.SetActive(false);
        if (hudRoot != null) hudRoot.SetActive(false);
        Select(mainMenuFirstButton);
    }

    public void HideAll()
    {
        mainMenuPanel.SetActive(false);
        pausePanel.SetActive(false);
        if (hudRoot != null) hudRoot.SetActive(true);
    }

    public void TogglePause()
    {
        if (IsPaused) Resume();
        else Pause();
    }

    public void Pause()
    {
        IsPaused = true;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        pausePanel.SetActive(true);
        Select(pauseFirstButton);
    }

    public void Resume()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        pausePanel.SetActive(false);
    }

    public void PlayFullRun() => run.StartFromMenu(false);
    public void PlayMainEvent() => run.StartFromMenu(true);
    public void RestartFullRun() { Resume(); run.Restart(false); }
    public void RestartMainEvent() { Resume(); run.Restart(true); }
    public void GoToMainMenu() { Resume(); run.GoToMainMenu(); }
    public void Quit() => run.Quit();

    void Select(GameObject go)
    {
        if (go == null || EventSystem.current == null) return;
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(go);
    }
}