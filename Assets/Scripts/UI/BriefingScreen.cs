using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Bölüm başında ZERO'nun brifingini terminal yazısı gibi harf harf gösterir.
/// E / Enter / Space ya da düğme: önce yazıyı tamamlar, ikinci basışta görevi başlatır.
/// </summary>
public class BriefingScreen : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text bodyText;
    [SerializeField] private TMP_Text hintText;
    [SerializeField] private Button startButton;
    [SerializeField, Min(1f)] private float charactersPerSecond = 45f;

    private float shownCharacters;
    private int totalCharacters;
    private bool wasVisible;

    public bool IsTyping => panel.activeSelf && shownCharacters < totalCharacters;

    private void Awake()
    {
        panel.SetActive(false);
        startButton.onClick.AddListener(Advance);
    }

    private void Update()
    {
        GameManager game = GameManager.Instance;
        bool visible = game != null && game.State == GameManager.GameState.Briefing;
        if (panel.activeSelf != visible) panel.SetActive(visible);
        if (!visible) { wasVisible = false; return; }

        if (!wasVisible) Begin(game);
        wasVisible = true;

        shownCharacters = Mathf.Min(totalCharacters, shownCharacters + charactersPerSecond * Time.unscaledDeltaTime);
        bodyText.maxVisibleCharacters = Mathf.FloorToInt(shownCharacters);
        hintText.text = IsTyping ? "[E] geç" : "[E] görevi başlat";

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && (keyboard.eKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame))
        {
            Advance();
        }
    }

    private void Begin(GameManager game)
    {
        LevelDatabase.Level data = game.LevelData;
        titleText.text = $"{game.LevelIndex + 1}. BÖLÜM — {game.LevelName}";
        bodyText.text = "<color=#8CFFB0>ZERO:</color> " + (data != null ? data.briefing : "");
        bodyText.ForceMeshUpdate();
        totalCharacters = bodyText.textInfo.characterCount;
        shownCharacters = 0f;
        bodyText.maxVisibleCharacters = 0;
    }

    /// <summary>Yazı sürüyorsa tamamlar; bittiyse görevi başlatır.</summary>
    public void Advance()
    {
        if (IsTyping)
        {
            shownCharacters = totalCharacters;
            return;
        }
        if (GameManager.Instance != null) GameManager.Instance.FinishBriefing();
    }
}
