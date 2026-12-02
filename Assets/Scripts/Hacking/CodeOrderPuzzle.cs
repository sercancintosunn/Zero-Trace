using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Bölüm 4 bulmacası: karışık kod satırlarını doğru sıraya diz.
/// Bir satıra, sonra başka bir satıra tıklayınca yer değiştirirler (klavye: yukarı/aşağı + Space/Enter).
/// Doğru yerindeki satırın solunda yeşil çizgi yanar. Ayar: satırlar alt alta, doğru sırada.
/// Arayüz kodla kurulur (GameUI.prefab'a dokunmaz).
/// </summary>
public class CodeOrderPuzzle : HackingPuzzle
{
    private const float RowHeight = 54f;
    private const float Width = 760f;

    public override PuzzleType Kind => PuzzleType.CodeOrder;
    public override string Title => "TERMİNAL // KOD SIRALAMA";
    public override string Instructions =>
        "Satırları doğru sıraya diz: tıkla, sonra yerini değiştireceğin satıra tıkla.\n" +
        "İpucu: her satır bir öncekinin değişkenini kullanır. Yukarı/aşağı + Space de olur. ESC: çık";

    private readonly List<string> solution = new List<string>();
    private readonly List<int> order = new List<int>();     // order[satır] = solution içindeki dizin
    private readonly List<Row> rows = new List<Row>();
    private int selected = -1, cursor;
    private bool built;

    private class Row
    {
        public Image back, bar;
        public TextMeshProUGUI text;
    }

    protected override void Build(string config)
    {
        solution.Clear();
        foreach (string line in config.Replace("\r", "").Split('\n'))
            if (line.Trim().Length > 0) solution.Add(line.TrimEnd());

        if (!built) BuildUi();
        Shuffle();
        selected = -1;
        cursor = 0;
        Refresh();
    }

    private void Shuffle()
    {
        order.Clear();
        for (int i = 0; i < solution.Count; i++) order.Add(i);
        // Karıştır: en çok bir satır doğru yerde kalsın (bulmaca baştan çözülmüş gibi durmasın).
        for (int attempt = 0; attempt < 50; attempt++)
        {
            for (int i = order.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }
            if (CorrectCount() <= 1) break;
        }
    }

    private int CorrectCount()
    {
        int n = 0;
        for (int i = 0; i < order.Count; i++) if (order[i] == i) n++;
        return n;
    }

    private void Select(int index)
    {
        if (IsSolved || index < 0 || index >= order.Count) return;
        cursor = index;
        if (selected < 0)
        {
            selected = index;
            AudioManager.Play(SfxId.HackNode, 0.6f);
        }
        else if (selected == index)
        {
            selected = -1;
        }
        else
        {
            int before = CorrectCount();
            (order[selected], order[index]) = (order[index], order[selected]);
            selected = -1;
            bool gained = CorrectCount() > before;
            AudioManager.Play(gained ? SfxId.HackLine : SfxId.KeyPress, gained ? 1f : 0.7f);
            if (CorrectCount() == order.Count) { Refresh(); MarkSolved(); return; }
        }
        Refresh();
    }

    private void Update()
    {
        if (IsSolved || order.Count == 0) return;
        Keyboard k = Keyboard.current;
        if (k == null) return;
        if (k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame) { cursor = (cursor - 1 + order.Count) % order.Count; Refresh(); }
        if (k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame) { cursor = (cursor + 1) % order.Count; Refresh(); }
        if (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame) Select(cursor);
    }

    private void Refresh()
    {
        for (int i = 0; i < rows.Count; i++)
        {
            Row r = rows[i];
            bool visible = i < order.Count;
            r.back.gameObject.SetActive(visible);
            if (!visible) continue;

            bool correct = order[i] == i;
            r.text.text = $"<color=#5F708C>{i + 1,2}</color>  <mspace=0.5em>{Highlight(solution[order[i]])}</mspace>";
            r.bar.color = correct ? new Color(0.3f, 1f, 0.5f) : new Color(0.25f, 0.27f, 0.35f);
            Color back = new Color(0.07f, 0.08f, 0.12f, 0.95f);
            if (i == cursor) back = new Color(0.12f, 0.14f, 0.2f, 0.95f);
            if (i == selected) back = new Color(0.45f, 0.3f, 0.08f, 0.95f);
            r.back.color = back;
        }
    }

    /// <summary>Basit sözdizimi renklendirme: anahtar sözcükler turuncu, metinler yeşil.</summary>
    private static string Highlight(string line)
    {
        string s = line;
        foreach (string kw in new[] { "fonksiyon", "dondur", "eger", "degilse" })
            s = s.Replace(kw + " ", $"<color=#FB800B>{kw}</color> ");
        int q = s.IndexOf('"');
        if (q >= 0)
        {
            int q2 = s.IndexOf('"', q + 1);
            if (q2 > q) s = s.Substring(0, q) + "<color=#7DAD2F>" + s.Substring(q, q2 - q + 1) + "</color>" + s.Substring(q2 + 1);
        }
        return s;
    }

    private void BuildUi()
    {
        built = true;
        var rt = (RectTransform)transform;
        rt.sizeDelta = new Vector2(Width, RowHeight * 8 + 20f);

        TMP_FontAsset font = TMP_Settings.defaultFontAsset;
        for (int i = 0; i < 8; i++)
        {
            int index = i;
            var rowGo = new GameObject($"Row{i}", typeof(RectTransform));
            rowGo.transform.SetParent(transform, false);
            var rrt = (RectTransform)rowGo.transform;
            rrt.anchorMin = rrt.anchorMax = new Vector2(0.5f, 1f);
            rrt.pivot = new Vector2(0.5f, 1f);
            rrt.sizeDelta = new Vector2(Width, RowHeight - 6f);
            rrt.anchoredPosition = new Vector2(0f, -10f - i * RowHeight);

            var row = new Row { back = rowGo.AddComponent<Image>() };
            var button = rowGo.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => Select(index));

            var barGo = new GameObject("Bar", typeof(RectTransform));
            barGo.transform.SetParent(rowGo.transform, false);
            var brt = (RectTransform)barGo.transform;
            brt.anchorMin = new Vector2(0f, 0f); brt.anchorMax = new Vector2(0f, 1f);
            brt.pivot = new Vector2(0f, 0.5f);
            brt.sizeDelta = new Vector2(8f, 0f);
            row.bar = barGo.AddComponent<Image>();
            row.bar.raycastTarget = false;

            var textGo = new GameObject("Text", typeof(RectTransform));
            textGo.transform.SetParent(rowGo.transform, false);
            var trt = (RectTransform)textGo.transform;
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(22f, 0f); trt.offsetMax = new Vector2(-12f, 0f);
            row.text = textGo.AddComponent<TextMeshProUGUI>();
            if (font != null) row.text.font = font;
            row.text.fontSize = 24f;
            row.text.color = new Color(0.85f, 0.9f, 0.92f);
            row.text.alignment = TextAlignmentOptions.MidlineLeft;
            row.text.textWrappingMode = TextWrappingModes.NoWrap;
            row.text.raycastTarget = false;

            rows.Add(row);
        }
    }
}
