using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;

/// <summary>
/// Oyun içi bilgi ekranı: bölüm adı, kalan yakalanma hakkı, eşyalar, mevcut hedef
/// ve yakındaki objenin "E — ..." ipucu.
/// </summary>
public class HUD : MonoBehaviour
{
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private TMP_Text livesText;
    [SerializeField] private TMP_Text inventoryText;
    [SerializeField] private TMP_Text objectiveText;
    [SerializeField] private GameObject promptRoot;
    [SerializeField] private TMP_Text promptText;

    // Türkçe büyük harf: "i" -> "İ" (ToUpperInvariant "I" yapardı).
    private static readonly CultureInfo Turkish = new CultureInfo("tr-TR");

    private readonly StringBuilder builder = new StringBuilder();
    private PlayerInventory inventory;
    private PlayerInteraction interaction;
    private PlayerHiding hiding;
    private PlayerSitting sitting;
    private Terminal terminal;

    private void Start()
    {
        GameObject player = GameObject.FindWithTag("Player");
        if (player != null)
        {
            inventory = player.GetComponent<PlayerInventory>();
            interaction = player.GetComponent<PlayerInteraction>();
            hiding = player.GetComponent<PlayerHiding>();
            sitting = player.GetComponent<PlayerSitting>();
        }
        terminal = FindAnyObjectByType<Terminal>();

        GameManager game = GameManager.Instance;
        if (levelText != null) levelText.text = game != null ? game.LevelName : "";
    }

    private void Update()
    {
        GameManager game = GameManager.Instance;
        bool playing = game == null || game.IsPlaying;

        UpdateLives(game);
        UpdateInventory();
        if (objectiveText != null) objectiveText.text = "HEDEF: " + CurrentObjective(game);
        UpdatePrompt(playing);
    }

    private void UpdateLives(GameManager game)
    {
        if (livesText == null || game == null) return;

        livesText.text = $"YAKALANMA HAKKI: {game.Lives} / {game.MaxLives}";
        livesText.color = game.Lives <= 1 ? new Color(1f, 0.35f, 0.35f) : Color.white;
    }

    private void UpdateInventory()
    {
        if (inventoryText == null || inventory == null) return;

        builder.Clear();
        AppendItem(ItemType.Key, alwaysShow: true);
        AppendItem(ItemType.AccessCard, alwaysShow: false);
        AppendItem(ItemType.DataFragment, alwaysShow: false);
        if (inventory.Has(ItemType.ExitKey)) builder.Append("ÇIKIŞ ANAHTARI: VAR");

        if (terminal != null && terminal.UsesFragments && terminal.CurrentPhase == Terminal.Phase.Locked)
        {
            builder.Append("\nŞİFRE: ");
            string[] fragments = terminal.Fragments;
            for (int i = 0; i < fragments.Length; i++)
                builder.Append(terminal.IsFragmentRevealed(i) ? $"<color=#66E6FF>[{fragments[i]}]</color> " : "[??] ");
        }
        inventoryText.text = builder.ToString();
    }

    private void AppendItem(ItemType item, bool alwaysShow)
    {
        int count = inventory.GetCount(item);
        if (count == 0 && !alwaysShow) return;
        builder.Append(item.DisplayName().ToUpper(Turkish)).Append(" ×").Append(count).Append("    ");
    }

    private string CurrentObjective(GameManager game)
    {
        if (game == null) return "";
        if (!game.DataCopied)
        {
            if (terminal != null && terminal.CurrentPhase == Terminal.Phase.Extracting)
                return "Veri kopyalanıyor — terminalin yakınında kal";
            if (terminal != null && terminal.UsesFragments)
            {
                int found = 0, total = terminal.Fragments.Length;
                for (int i = 0; i < total; i++) if (terminal.IsFragmentRevealed(i)) found++;
                if (found < total) return $"Şifre parçalarını bul ({found}/{total}), sonra terminali hackle";
            }
            return "Ana terminale ulaş ve hackle";
        }
        if (inventory != null && !inventory.Has(ItemType.ExitKey)) return "Çıkış anahtarını bul";
        return "Çıkış kapısına git";
    }

    private void UpdatePrompt(bool playing)
    {
        if (promptRoot == null) return;

        string prompt = null;
        if (playing)
        {
            if (hiding != null && hiding.IsHidden) prompt = "Dolaptan çık";
            else if (sitting != null && sitting.IsSitting) prompt = "Kalk";
            else if (interaction != null && interaction.Focused != null) prompt = interaction.Focused.Prompt;
        }

        bool visible = !string.IsNullOrEmpty(prompt);
        if (promptRoot.activeSelf != visible) promptRoot.SetActive(visible);
        if (visible) promptText.text = $"<b>[E]</b>  {prompt}";
    }
}
