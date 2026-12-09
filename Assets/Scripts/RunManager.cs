using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class RunManager : MonoBehaviour
{
    [Header("References")]
    public BoardController board;
    public TrickSystem tricks;
    public ScoreManager score;
    [Tooltip("Set automatically by CourseBuilder")]
    public Transform mainEventStart;
    public MenuManager menu;

    [Header("UI")]
    public TMP_Text timerText;
    public TMP_Text countdownText;
    public GameObject resultsPanel;
    public TMP_Text resultsText;

    [Header("Rules")]
    public float countdownTime = 3f;
    public int bronzeScore = 6000;
    public int silverScore = 12000;
    public int goldScore = 18000;
    [Range(0f, 1f)] public float goldRingPercent = 0.8f;

    public static bool SkipTutorial;
    public static bool ShowMainMenu = true;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        SkipTutorial = false;
        ShowMainMenu = true;
    }

    public event System.Action<int> OnCountdownTick;
    public event System.Action OnGo;
    public event System.Action<bool> OnFinish;  

    enum State { Menu, Countdown, Running, Finished }
    State state;
    float countdown, runTime, goTimer;
    bool mainEventStarted;
    int lastTick = -1;
    Rigidbody rb;

    void Start()
    {
        rb = board.GetComponent<Rigidbody>();

        if (SkipTutorial && mainEventStart != null)
        {
            board.SetRespawn(mainEventStart.position, mainEventStart.rotation);
            board.Respawn(false);
        }

        Time.timeScale = 1f;
        AudioListener.pause = false;
        if (resultsPanel != null) resultsPanel.SetActive(false);
        SetControl(false);
        countdown = countdownTime;

        if (ShowMainMenu && menu != null)
        {
            state = State.Menu;
            countdownText.text = "";
            menu.ShowMain();
        }
        else
        {
            state = State.Countdown;
            if (menu != null) menu.HideAll();
        }
    }

    void Update()
    {
        var kb = Keyboard.current;
        var pad = Gamepad.current;

        bool pausePressed = (kb != null && kb.escapeKey.wasPressedThisFrame)
                         || (pad != null && pad.startButton.wasPressedThisFrame);
        if (pausePressed && menu != null && (state == State.Countdown || state == State.Running))
        {
            menu.TogglePause();
            return;
        }
        if (menu != null && menu.IsPaused) return;

        switch (state)
        {
            case State.Countdown:
                countdown -= Time.deltaTime;
                int tick = Mathf.CeilToInt(Mathf.Max(countdown, 0.01f));
                countdownText.text = tick.ToString();
                if (tick != lastTick) { lastTick = tick; OnCountdownTick?.Invoke(tick); }
                if (countdown <= 0f)
                {
                    state = State.Running;
                    SetControl(true);
                    countdownText.text = "GO!";
                    goTimer = 0.8f;
                    OnGo?.Invoke();
                }
                break;

            case State.Running:
                runTime += Time.deltaTime;
                timerText.text = mainEventStarted ? FormatTime(runTime) : "TUTORIAL";
                if (goTimer > 0f)
                {
                    goTimer -= Time.deltaTime;
                    if (goTimer <= 0f) countdownText.text = "";
                }
                break;

            case State.Finished:
                if (kb != null && kb.mKey.wasPressedThisFrame) { GoToMainMenu(); break; }
                bool enter = kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame);
                bool full = kb != null && kb.tKey.wasPressedThisFrame;
                if (pad != null)
                {
                    enter |= pad.startButton.wasPressedThisFrame || pad.buttonSouth.wasPressedThisFrame;
                    full |= pad.buttonNorth.wasPressedThisFrame;
                }
                if (enter) Restart(true);
                else if (full) Restart(false);
                break;
        }
    }

    public void StartMainEvent()
    {
        if (mainEventStarted) return;
        mainEventStarted = true;
        runTime = 0f;
        score.ResetScore();
    }

    public void Finish()
    {
        if (state != State.Running) return;
        StartMainEvent();  
        state = State.Finished;
        rb.linearVelocity = Vector3.zero;
        SetControl(false);
        countdownText.text = "";

        bool ringsForGold = score.RingPercent >= goldRingPercent;
        string ringNote = "";
        string medal;
        if (score.Score >= goldScore && ringsForGold) medal = "<color=#FFD60A>GOLD MEDAL</color>";
        else if (score.Score >= silverScore) medal = "<color=#C0C8D0>SILVER MEDAL</color>";
        else if (score.Score >= bronzeScore) medal = "<color=#CD7F32>BRONZE MEDAL</color>";
        else medal = $"No medal - bronze is {bronzeScore:N0}";

        if (score.Score >= goldScore && !ringsForGold)
            ringNote = $"\n<size=70%>Gold needs {Mathf.CeilToInt(goldRingPercent * 100)}% of rings!</size>";

        OnFinish?.Invoke(score.Score >= goldScore && ringsForGold);

        if (resultsPanel != null) resultsPanel.SetActive(true);
        resultsText.text =
            $"<size=140%><b>FINISH!</b></size>\n\n" +
            $"SCORE  {score.Score:N0}\n" +
            $"TIME  {FormatTime(runTime)}\n" +
            $"RINGS  {score.RingsCollected}/{score.TotalRings}\n\n" +
            $"{medal}{ringNote}\n\n" +
            $"<size=70%>ENTER - Main Event again     T - Full run with tutorial     M - Main Menu</size>";
    }

    public void StartFromMenu(bool skipTutorial)
    {
        ShowMainMenu = false;
        if (skipTutorial)
        {
            Restart(true);
            return;
        }
        if (menu != null) menu.HideAll();
        countdown = countdownTime;
        state = State.Countdown;
    }

    public void Restart(bool skipTutorial)
    {
        SkipTutorial = skipTutorial;
        ShowMainMenu = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void GoToMainMenu()
    {
        SkipTutorial = false;
        ShowMainMenu = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void SetControl(bool on)
    {
        board.enabled = on;
        tricks.enabled = on;
        rb.constraints = on ? RigidbodyConstraints.FreezeRotation : RigidbodyConstraints.FreezeAll;
    }

    static string FormatTime(float t)
    {
        int m = (int)(t / 60f);
        float s = t - m * 60f;
        return $"{m}:{s:00.0}";
    }
}