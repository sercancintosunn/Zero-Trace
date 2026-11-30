using UnityEngine;
using UnityEngine.UI;

/// <summary>Bölüm bitince "BÖLÜM TAMAMLANDI" panelini ve süreyi gösterir.</summary>
public class LevelCompleteUI : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private Text timeText;
    [SerializeField] private Button restartButton;

    private void Awake()
    {
        panel.SetActive(false);
        if (restartButton != null) restartButton.onClick.AddListener(Restart);
    }

    private void Update()
    {
        GameManager game = GameManager.Instance;
        bool complete = game != null && game.State == GameManager.GameState.LevelComplete;
        if (panel.activeSelf == complete) return;

        panel.SetActive(complete);
        if (complete)
        {
            int minutes = Mathf.FloorToInt(game.LevelTime / 60f);
            float seconds = game.LevelTime % 60f;
            timeText.text = $"Süre: {minutes:00}:{seconds:00.0}";
        }
    }

    public void Restart()
    {
        if (GameManager.Instance != null) GameManager.Instance.RestartLevel();
    }
}
