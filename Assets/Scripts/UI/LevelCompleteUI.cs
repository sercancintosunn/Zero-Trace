using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Bölüm bitince "BÖLÜM TAMAMLANDI" panelini, süreyi ve en iyi süreyi gösterir.</summary>
public class LevelCompleteUI : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text timeText;
    [SerializeField] private TMP_Text personalLogText;
    [SerializeField] private Button nextButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button menuButton;

    private void Awake()
    {
        panel.SetActive(false);
        nextButton.onClick.AddListener(() => GameManager.Instance?.LoadNextLevel());
        restartButton.onClick.AddListener(Restart);
        menuButton.onClick.AddListener(() => GameManager.Instance?.LoadMainMenu());
    }

    private void Update()
    {
        GameManager game = GameManager.Instance;
        bool complete = game != null && game.State == GameManager.GameState.LevelComplete;
        if (panel.activeSelf == complete) return;

        panel.SetActive(complete);
        if (!complete) return;

        float? best = SaveData.BestTime(game.LevelIndex);
        timeText.text = $"Süre: {SaveData.FormatTime(game.LevelTime)}" +
                        (best.HasValue ? $"\nEn iyi: {SaveData.FormatTime(best.Value)}" : "");
        nextButton.gameObject.SetActive(game.HasNextLevel);

        if (personalLogText != null)
        {
            string log = game.LevelData != null ? game.LevelData.personalLog : "";
            personalLogText.text = string.IsNullOrEmpty(log) ? "" : $"<color=#8899AA>KİŞİSEL KAYIT //</color> <i>{log}</i>";
        }
    }

    public void Restart()
    {
        if (GameManager.Instance != null) GameManager.Instance.RestartLevel();
    }
}
