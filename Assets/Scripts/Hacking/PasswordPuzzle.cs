using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Şifre girişi: haritadaki bilgisayarlardan toplanan parçaları doğru sırayla tuşla.
/// Ayar: "7F|4C|9A#101" — parçalar ve hangilerinin bulunduğu (1 = bulundu). Bulunanlar ipucu olarak görünür.
/// Fareyle tuş takımına tıklanabilir ya da klavyeden 0-9 / A-F yazılabilir. Yanlış şifrenin cezası yok.
/// </summary>
public class PasswordPuzzle : HackingPuzzle
{
    public override PuzzleType Kind => PuzzleType.Password;
    public override string Title => "TERMİNAL // ŞİFRE GİRİŞİ";
    public override string Instructions => "Haritadaki bilgisayarlardan topladığın şifre parçalarını sırayla gir.\nKlavyeden 0-9 / A-F yazabilirsin. Enter: gir, ESC: çık";

    private const string Symbols = "0123456789ABCDEF";

    [SerializeField] private RectTransform keypadRoot;
    [SerializeField] private TMP_Text displayText;
    [SerializeField] private TMP_Text hintText;
    [SerializeField] private TMP_FontAsset font;

    private readonly StringBuilder entered = new StringBuilder();
    private string password = "";
    private string[] fragments = new string[0];
    private bool[] revealed = new bool[0];
    private float errorUntil;

    public string Entered => entered.ToString();

    protected override void Build(string config)
    {
        string[] parts = config.Split('#');
        fragments = parts[0].Trim().Split('|');
        revealed = new bool[fragments.Length];
        if (parts.Length > 1)
        {
            for (int i = 0; i < fragments.Length && i < parts[1].Length; i++) revealed[i] = parts[1][i] == '1';
        }
        password = string.Concat(fragments).ToUpperInvariant();
        entered.Clear();
        errorUntil = 0f;

        if (keypadRoot.childCount == 0) CreateKeypad();
        Refresh();
    }

    // ---------- Giriş (düğmeler, klavye ve testler bunları kullanır) ----------

    public void Type(char symbol)
    {
        if (IsSolved) return;
        symbol = char.ToUpperInvariant(symbol);
        if (Symbols.IndexOf(symbol) < 0 || entered.Length >= password.Length) return;
        entered.Append(symbol);
        Refresh();
        AudioManager.Play(SfxId.KeyPress);
    }

    public void Backspace()
    {
        if (IsSolved || entered.Length == 0) return;
        entered.Length--;
        Refresh();
        AudioManager.Play(SfxId.KeyPress, 0.7f, 0.85f);
    }

    public void Submit()
    {
        if (IsSolved) return;
        if (entered.ToString() == password)
        {
            Refresh();
            MarkSolved();
            return;
        }
        entered.Clear();
        errorUntil = Time.unscaledTime + 1.2f;
        AudioManager.Play(SfxId.HackWrong);
        Refresh();
    }

    private void Update()
    {
        if (IsSolved) return;
        if (errorUntil > 0f && Time.unscaledTime > errorUntil) { errorUntil = 0f; Refresh(); }

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;
        for (int i = 0; i < 10; i++)
        {
            if (keyboard[Key.Digit0 + i].wasPressedThisFrame || keyboard[Key.Numpad0 + i].wasPressedThisFrame) Type((char)('0' + i));
        }
        for (int i = 0; i < 6; i++)
        {
            if (keyboard[Key.A + i].wasPressedThisFrame) Type((char)('A' + i));
        }
        if (keyboard.backspaceKey.wasPressedThisFrame) Backspace();
        if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame) Submit();
    }

    // ---------- Görünüm ----------

    private void Refresh()
    {
        var display = new StringBuilder();
        for (int i = 0; i < password.Length; i++)
        {
            display.Append(i < entered.Length ? entered[i] : '_');
            if (i % 2 == 1 && i < password.Length - 1) display.Append("  ");
        }

        if (errorUntil > 0f)
        {
            displayText.text = "<color=#FF5555>ERİŞİM REDDEDİLDİ</color>";
        }
        else
        {
            displayText.text = IsSolved ? $"<color=#55FF88>{display}</color>" : display.ToString();
        }

        var hint = new StringBuilder("Bulunan parçalar:  ");
        for (int i = 0; i < fragments.Length; i++)
        {
            hint.Append(revealed[i] ? $"<color=#66E6FF>[{fragments[i]}]</color>" : "<color=#556677>[??]</color>");
            hint.Append(' ');
        }
        int found = 0;
        foreach (bool r in revealed) if (r) found++;
        if (found < fragments.Length) hint.Append($"\n<size=80%>Eksik parçalar haritadaki bilgisayarlarda ({found}/{fragments.Length}).</size>");
        hintText.text = hint.ToString();
    }

    private void CreateKeypad()
    {
        const int columns = 4;
        const float size = 84f, gap = 8f;
        var labels = new List<string>();
        foreach (char c in Symbols) labels.Add(c.ToString());
        labels.Add("SİL");
        labels.Add("GİR");

        int rows = Mathf.CeilToInt(labels.Count / (float)columns);
        for (int i = 0; i < labels.Count; i++)
        {
            int row = i / columns, col = i % columns;
            string label = labels[i];
            bool wide = label.Length > 1;
            float x = (col - (columns - 1) * 0.5f) * (size + gap);
            float y = ((rows - 1) * 0.5f - row) * (size + gap);
            if (wide) x = (label == "SİL" ? -1f : 1f) * (size + gap);

            var go = new GameObject("Key " + label, typeof(RectTransform), typeof(Image), typeof(Button));
            var rt = (RectTransform)go.transform;
            rt.SetParent(keypadRoot, false);
            rt.sizeDelta = new Vector2(wide ? size * 2f + gap : size, size);
            rt.anchoredPosition = new Vector2(x, y);
            var image = go.GetComponent<Image>();
            image.color = label == "GİR" ? new Color(0.12f, 0.45f, 0.25f) : new Color(0.06f, 0.18f, 0.12f);

            var textGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            var textRt = (RectTransform)textGo.transform;
            textRt.SetParent(rt, false);
            textRt.anchorMin = Vector2.zero; textRt.anchorMax = Vector2.one; textRt.sizeDelta = Vector2.zero;
            var tmp = textGo.GetComponent<TextMeshProUGUI>();
            tmp.font = font; tmp.text = label; tmp.fontSize = 34; tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(0.7f, 1f, 0.8f); tmp.raycastTarget = false;

            var button = go.GetComponent<Button>();
            if (label == "SİL") button.onClick.AddListener(Backspace);
            else if (label == "GİR") button.onClick.AddListener(Submit);
            else { char c = label[0]; button.onClick.AddListener(() => Type(c)); }
        }
    }
}
