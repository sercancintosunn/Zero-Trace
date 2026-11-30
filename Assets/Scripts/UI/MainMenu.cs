using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Ana menü: Oyuna Başla (açık olan son bölüm), Bölüm Seçimi, Ayarlar, Oyundan Çık.
/// Bölüm listesi LevelDatabase'ten üretilir; bitirilmemiş bölümler kilitli, yapılmamışlar "Yakında".
/// </summary>
public class MainMenu : MonoBehaviour
{
    [Header("Paneller")]
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject levelSelectPanel;
    [SerializeField] private GameObject settingsPanel;

    [Header("Ana panel")]
    [SerializeField] private Button playButton;
    [SerializeField] private Button levelSelectButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button quitButton;

    [Header("Bölüm seçimi")]
    [SerializeField] private RectTransform levelList;
    [SerializeField] private Button levelButtonTemplate;
    [SerializeField] private Button levelBackButton;

    [Header("Ayarlar")]
    [SerializeField] private Slider volumeSlider;
    [SerializeField] private Toggle fullscreenToggle;
    [SerializeField] private Button settingsBackButton;

    private void Awake()
    {
        Time.timeScale = 1f;
        playButton.onClick.AddListener(Play);
        levelSelectButton.onClick.AddListener(() => Show(levelSelectPanel));
        settingsButton.onClick.AddListener(() => Show(settingsPanel));
        quitButton.onClick.AddListener(Quit);
        levelBackButton.onClick.AddListener(() => Show(mainPanel));
        settingsBackButton.onClick.AddListener(() => Show(mainPanel));

        volumeSlider.value = SaveData.Volume;
        volumeSlider.onValueChanged.AddListener(v => SaveData.Volume = v);
        fullscreenToggle.isOn = SaveData.Fullscreen;
        fullscreenToggle.onValueChanged.AddListener(v => SaveData.Fullscreen = v);

        BuildLevelList();
        Show(mainPanel);
    }

    private void Show(GameObject panel)
    {
        mainPanel.SetActive(panel == mainPanel);
        levelSelectPanel.SetActive(panel == levelSelectPanel);
        settingsPanel.SetActive(panel == settingsPanel);
    }

    /// <summary>Açık olan en son oynanabilir bölümü başlatır.</summary>
    public void Play()
    {
        LevelDatabase db = LevelDatabase.Instance;
        if (db == null || db.levels.Length == 0) return;

        int index = Mathf.Min(SaveData.UnlockedLevel, db.levels.Length - 1);
        while (index > 0 && !db.IsPlayable(index)) index--;
        if (db.IsPlayable(index)) GameManager.LoadScene(db.levels[index].sceneName);
    }

    private void BuildLevelList()
    {
        LevelDatabase db = LevelDatabase.Instance;
        levelButtonTemplate.gameObject.SetActive(false);
        if (db == null) return;

        for (int i = 0; i < db.levels.Length; i++)
        {
            LevelDatabase.Level level = db.levels[i];
            Button button = Instantiate(levelButtonTemplate, levelList);
            button.gameObject.SetActive(true);
            button.name = "Level " + (i + 1);

            bool built = db.IsPlayable(i);
            bool unlocked = i <= SaveData.UnlockedLevel;
            float? best = SaveData.BestTime(i);

            string status = !built ? "YAKINDA" : !unlocked ? "KİLİTLİ" : best.HasValue ? "EN İYİ " + SaveData.FormatTime(best.Value) : "";
            button.GetComponentInChildren<TMP_Text>().text = $"{i + 1}. {level.displayName}   <size=70%><color=#88AA99>{status}</color></size>";
            button.interactable = built && unlocked;

            string scene = level.sceneName;
            button.onClick.AddListener(() => GameManager.LoadScene(scene));
        }
    }

    private static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
