using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// ESC'nin tek sahibi: hack ekranı açıksa onu kapatır, oyun sırasında duraklatır, duraklatılmışsa devam ettirir.
/// (ESC'yi tek yerde okumak, aynı tuşa iki sistemin birden tepki vermesini önler.)
/// </summary>
public class PauseMenu : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button menuButton;

    private void Awake()
    {
        panel.SetActive(false);
        resumeButton.onClick.AddListener(Resume);
        restartButton.onClick.AddListener(() => GameManager.Instance?.RestartLevel());
        menuButton.onClick.AddListener(() => GameManager.Instance?.LoadMainMenu());
    }

    private void Update()
    {
        GameManager game = GameManager.Instance;
        if (game == null) return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) HandleEscape(game);

        bool paused = game.State == GameManager.GameState.Paused;
        if (panel.activeSelf != paused) panel.SetActive(paused);
    }

    public static void HandleEscape(GameManager game)
    {
        HackingScreen hacking = HackingScreen.Instance;
        if (hacking != null && hacking.IsOpen)
        {
            if (hacking.CanCancel) hacking.Close();
            return;
        }
        game.TogglePause();
    }

    public void Resume()
    {
        GameManager game = GameManager.Instance;
        if (game != null && game.State == GameManager.GameState.Paused) game.SetState(GameManager.GameState.Playing);
    }
}
