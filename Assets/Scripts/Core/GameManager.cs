using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Bölümün genel durumu: oynanıyor, hack ekranı, duraklatıldı, bölüm bitti ya da oyun bitti.
/// Oynanmıyorken oyun zamanı durur (Time.timeScale = 0): muhafızlar ve kameralar bekler.
/// Her bölümde sınırlı yakalanma hakkı vardır; bitince "Oyun Bitti".
/// </summary>
public class GameManager : MonoBehaviour
{
    public enum GameState { Playing, Hacking, Paused, LevelComplete, GameOver, Briefing }

    public const string MainMenuScene = "MainMenu";

    public static GameManager Instance { get; private set; }

    [SerializeField, Min(1)] private int maxLives = 3;

    public GameState State { get; private set; } = GameState.Playing;
    public bool IsPlaying => State == GameState.Playing;
    public bool DataCopied { get; private set; }
    public float LevelTime { get; private set; }
    public int Lives { get; private set; }
    public int MaxLives => maxLives;

    /// <summary>Bu bölümün LevelDatabase'teki sırası (-1 = listede yok).</summary>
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

    // Aynı bölüm yeniden başlatılınca (Tekrar Dene) brifing tekrar gösterilmesin.
    private static string lastBriefedScene;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => lastBriefedScene = null;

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

    /// <summary>Sahnede GameManager yoksa her şey "oynanıyor" kabul edilir.</summary>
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

        string scene = SceneManager.GetActiveScene().name;
        LevelDatabase.Level data = LevelData;
        if (data != null && !string.IsNullOrEmpty(data.briefing) && lastBriefedScene != scene)
        {
            lastBriefedScene = scene;
            SetState(GameState.Briefing);
        }
    }

    /// <summary>Brifing ekranındaki "Görevi Başlat".</summary>
    public void FinishBriefing()
    {
        if (State == GameState.Briefing) SetState(GameState.Playing);
    }

    private void Update()
    {
        if (IsPlaying) LevelTime += Time.deltaTime;
    }

    public void SetState(GameState newState)
    {
        if (State == newState) return;
        State = newState;
        Time.timeScale = newState == GameState.Playing ? 1f : 0f;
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

        ScreenMessage.Show($"TESPİT EDİLDİN! Kontrol noktasına dönülüyor. Kalan hak: {Lives}", new Color(1f, 0.3f, 0.3f));
    }

    public void RestartLevel() => LoadScene(SceneManager.GetActiveScene().name);

    public void LoadNextLevel()
    {
        if (!HasNextLevel) return;
        LoadScene(LevelDatabase.Instance.levels[LevelIndex + 1].sceneName);
    }

    public void LoadMainMenu()
    {
        lastBriefedScene = null; // menüden tekrar girilince brifing yeniden gösterilsin
        LoadScene(MainMenuScene);
    }

    public static void LoadScene(string sceneName)
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }
}
