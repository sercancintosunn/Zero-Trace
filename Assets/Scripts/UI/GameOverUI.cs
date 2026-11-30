using UnityEngine;
using UnityEngine.UI;

/// <summary>Yakalanma hakkı bitince "OYUN BİTTİ" panelini gösterir.</summary>
public class GameOverUI : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private Button retryButton;
    [SerializeField] private Button menuButton;

    private void Awake()
    {
        panel.SetActive(false);
        retryButton.onClick.AddListener(() => GameManager.Instance?.RestartLevel());
        menuButton.onClick.AddListener(() => GameManager.Instance?.LoadMainMenu());
    }

    private void Update()
    {
        GameManager game = GameManager.Instance;
        bool over = game != null && game.State == GameManager.GameState.GameOver;
        if (panel.activeSelf != over) panel.SetActive(over);
    }
}
