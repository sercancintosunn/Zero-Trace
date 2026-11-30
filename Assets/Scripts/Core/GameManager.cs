using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Bölümün genel durumu: oynanıyor, hack ekranı açık ya da bölüm bitti.
/// Oynanmıyorken oyun zamanı durur (Time.timeScale = 0): muhafızlar ve kameralar bekler.
/// </summary>
public class GameManager : MonoBehaviour
{
    public enum GameState { Playing, Hacking, LevelComplete }

    public static GameManager Instance { get; private set; }

    public GameState State { get; private set; } = GameState.Playing;
    public bool IsPlaying => State == GameState.Playing;
    public bool DataCopied { get; private set; }
    public float LevelTime { get; private set; }

    public event Action<GameState> StateChanged;
    public event Action DataCopiedChanged;

    /// <summary>Sahnede GameManager yoksa her şey "oynanıyor" kabul edilir.</summary>
    public static bool InputAllowed => Instance == null || Instance.IsPlaying;

    private void OnEnable() => Instance = this;

    private void OnDisable()
    {
        if (Instance == this) Instance = null;
    }

    private void Start() => Time.timeScale = 1f;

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

    public void CompleteLevel()
    {
        Debug.Log($"BÖLÜM TAMAMLANDI. Süre: {LevelTime:F1} sn");
        SetState(GameState.LevelComplete);
    }

    public void RestartLevel()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex >= 0
            ? SceneManager.GetActiveScene().name
            : SceneManager.GetActiveScene().path);
    }
}
