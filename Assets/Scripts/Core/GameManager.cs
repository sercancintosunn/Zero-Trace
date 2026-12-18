using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public enum GameState { Playing, Hacking, Paused, LevelComplete, GameOver, Briefing, Intro, Outro, Ending, Respawning }

    public const string MainMenuScene = "MainMenu";

    public static GameManager Instance { get; private set; }

    [SerializeField, Min(1)] private int maxLives = 3;

    public GameState State { get; private set; } = GameState.Playing;
    public bool IsPlaying => State == GameState.Playing;
    public bool IsCutscene => State == GameState.Intro || State == GameState.Outro;

    public bool IsFinalLevel => LevelDatabase.Instance != null && LevelIndex >= 0 && LevelIndex == LevelDatabase.Instance.levels.Length - 1;
    public bool DataCopied { get; private set; }
    public float LevelTime { get; private set; }
    public int Lives { get; private set; }
    public int MaxLives => maxLives;


    public int LevelIndex { get; private set; } = -1;

    public string LevelName
    {
        get
        {
            LevelDatabase db = LevelDatabase.Instance;
            return db != null && LevelIndex >= 0 ? db.levels[LevelIndex].displayName : SceneManager.GetActiveScene().name;
        }
    }

    public LevelDatabase.Level LevelData
    {
        get
        {
            LevelDatabase db = LevelDatabase.Instance;
            return db != null && LevelIndex >= 0 ? db.levels[LevelIndex] : null;
        }
    }


    private static string lastBriefedScene;
    private static string lastIntroScene;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        lastBriefedScene = null;
        lastIntroScene = null;
    }

    public bool ShouldPlayIntro => lastIntroScene != SceneManager.GetActiveScene().name;

    public bool HasNextLevel
    {
        get
        {
            LevelDatabase db = LevelDatabase.Instance;
            return db != null && LevelIndex >= 0 && db.IsPlayable(LevelIndex + 1);
        }
    }

    public event Action<GameState> StateChanged;
    public event Action DataCopiedChanged;


    public static bool InputAllowed => Instance == null || Instance.IsPlaying;

    private void Awake()
    {
        Lives = maxLives;
        LevelDatabase db = LevelDatabase.Instance;
        if (db != null) LevelIndex = db.IndexOfScene(SceneManager.GetActiveScene().name);
    }

    private void OnEnable()
    {
        Instance = this;
        SecurityEvents.PlayerCaught += OnPlayerCaught;
    }

    private void OnDisable()
    {
        if (Instance == this) Instance = null;
        SecurityEvents.PlayerCaught -= OnPlayerCaught;
    }

    private void Start()
    {
        Time.timeScale = 1f;


        if (FindFirstObjectByType<CheckpointManager>(FindObjectsInactive.Include) == null)
        {
            Debug.LogWarning("GameManager: sahnede CheckpointManager yoktu, otomatik eklendi.", this);
            new GameObject("Checkpoint Manager").AddComponent<CheckpointManager>();
        }

     
        if (FindAnyObjectByType<TutorialHints>() == null) new GameObject("Tutorial Hints").AddComponent<TutorialHints>();

        string scene = SceneManager.GetActiveScene().name;
        LevelDatabase.Level data = LevelData;
        if (data != null && !string.IsNullOrEmpty(data.briefing) && lastBriefedScene != scene)
        {
            lastBriefedScene = scene;
            if (ShouldPlayIntro && ElevatorEntrance.Instance != null)
                ElevatorEntrance.Instance.PrepareForIntro();
            SetState(GameState.Briefing);
            return;
        }

        if (ShouldPlayIntro && ElevatorEntrance.Instance != null)
        {
            BeginIntro();
        }
    }


    public void FinishBriefing()
    {
        if (State != GameState.Briefing) return;
        if (ShouldPlayIntro && ElevatorEntrance.Instance != null)
        {
            BeginIntro();
            return;
        }
        SetState(GameState.Playing);
    }

    public void BeginIntro()
    {
        lastIntroScene = SceneManager.GetActiveScene().name;
        SetState(GameState.Intro);
        if (ElevatorEntrance.Instance != null) ElevatorEntrance.Instance.PlayIntro();
        else SetState(GameState.Playing);
    }


    public void FinishIntro()
    {
        if (State == GameState.Intro) SetState(GameState.Playing);
    }

    public void BeginOutro()
    {
        if (State == GameState.Playing) SetState(GameState.Outro);
    }

    private void Update()
    {
        if (IsPlaying) LevelTime += Time.deltaTime;
    }

    public void SetState(GameState newState)
    {
        if (State == newState) return;
        State = newState;
        Time.timeScale = (newState == GameState.Playing || newState == GameState.Intro || newState == GameState.Outro) ? 1f : 0f;
        StateChanged?.Invoke(newState);
    }

    public void SetDataCopied()
    {
        if (DataCopied) return;
        DataCopied = true;
        DataCopiedChanged?.Invoke();
    }

    public void TogglePause()
    {
        if (State == GameState.Playing) SetState(GameState.Paused);
        else if (State == GameState.Paused) SetState(GameState.Playing);
    }

    public void CompleteLevel()
    {
        Debug.Log($"BÖLÜM TAMAMLANDI. Süre: {LevelTime:F1} sn");
        SaveData.MarkCompleted(LevelIndex, LevelTime);

        if (IsFinalLevel)
        {
            SetState(GameState.Ending);
            EndingScreen.Show();
            return;
        }
        SetState(GameState.LevelComplete);
    }

    private void OnPlayerCaught()
    {
        if (State != GameState.Playing) return;

        Lives = Mathf.Max(0, Lives - 1);
        if (Lives == 0)
        {
            Debug.Log("OYUN BİTTİ: yakalanma hakkı kalmadı.");
            SetState(GameState.GameOver);
            return;
        }

        SetState(GameState.Respawning);
        DeathScreen.Show(Lives, maxLives, FinishRespawn);
    }

    private void FinishRespawn()
    {
        if (State != GameState.Respawning) return;
        if (CheckpointManager.Instance != null) CheckpointManager.Instance.RespawnPlayer();
        SetState(GameState.Playing);
    }

    public void RestartLevel() => LoadScene(SceneManager.GetActiveScene().name);

    public void LoadNextLevel()
    {
        if (!HasNextLevel) return;
        LoadScene(LevelDatabase.Instance.levels[LevelIndex + 1].sceneName);
    }

    public void LoadMainMenu()
    {
        lastBriefedScene = null; 
        lastIntroScene = null;
        LoadScene(MainMenuScene);
    }

    public static void LoadScene(string sceneName)
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }
}
