using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Bölüm 5 bulmacası: mantık devresi. Soldaki dört girişi (A, B, C, D) 0/1 yaparak sağdaki iki çıkış
/// lambasını birlikte yak. Kapılar: VE, VEYA, ÖZEL VEYA, DEĞİL. Teller 1 taşıyınca parlar.
/// Arayüz kodla kurulur. Ayar dizesi kullanılmaz (devre sabit), boş bırakılabilir.
/// </summary>
public class LogicCircuitPuzzle : HackingPuzzle
{
    public override PuzzleType Kind => PuzzleType.LogicCircuit;
    public override string Title => "TERMİNAL // MANTIK DEVRESİ";
    public override string Instructions =>
        "Girişlere tıklayarak 0/1 yap. İki çıkış lambasını AYNI ANDA yak.\n" +
        "VE: ikisi de 1 · VEYA: biri 1 · ÖZEL VEYA: yalnız biri 1 · DEĞİL: tersi. 1-4 tuşları da olur. ESC: çık";

    private enum Op { And, Or, Xor, Not }

    // Kapı: tür + iki giriş (düğüm adı). Düğümler: A B C D, G1..G6.
    private class Gate { public string name; public Op op; public string a, b; public Vector2 pos; }
    private readonly List<Gate> gates = new List<Gate>
    {
        new Gate { name = "G1", op = Op.And, a = "A", b = "B", pos = new Vector2(250, 150) },
        new Gate { name = "G2", op = Op.Not, a = "D", b = null, pos = new Vector2(250, 50) },
        new Gate { name = "G3", op = Op.Xor, a = "B", b = "C", pos = new Vector2(250, -60) },
        new Gate { name = "G4", op = Op.Not, a = "A", b = null, pos = new Vector2(250, -160) },
        new Gate { name = "G5", op = Op.And, a = "C", b = "G2", pos = new Vector2(450, 70) },
        new Gate { name = "O1", op = Op.Or, a = "G1", b = "G5", pos = new Vector2(620, 110) },
        new Gate { name = "O2", op = Op.And, a = "G3", b = "G4", pos = new Vector2(620, -110) },
    };
    private static readonly string[] Inputs = { "A", "B", "C", "D" };
    private static readonly float[] InputY = { 170, 70, -40, -150 };

    private readonly Dictionary<string, bool> value = new Dictionary<string, bool>();
    private readonly Dictionary<string, Vector2> outPort = new Dictionary<string, Vector2>();
    private readonly List<(Image img, string node)> wires = new List<(Image, string)>();
    private readonly Dictionary<string, Image> boxes = new Dictionary<string, Image>();
    private readonly Dictionary<string, TextMeshProUGUI> labels = new Dictionary<string, TextMeshProUGUI>();
    private RectTransform canvasRoot;
    private bool built;

    protected override void Build(string config)
    {
        if (!built) BuildUi();
        foreach (string i in Inputs) value[i] = false;
        Evaluate();
    }

    private void Toggle(string input)
    {
        if (IsSolved) return;
        value[input] = !value[input];
        AudioManager.Play(SfxId.KeyPress);
        Evaluate();
        if (value["O1"] && value["O2"]) MarkSolved();
    }

    private void Update()
    {
        if (IsSolved) return;
        Keyboard k = Keyboard.current;
        if (k == null) return;
        if (k.digit1Key.wasPressedThisFrame) Toggle("A");
        if (k.digit2Key.wasPressedThisFrame) Toggle("B");
        if (k.digit3Key.wasPressedThisFrame) Toggle("C");
        if (k.digit4Key.wasPressedThisFrame) Toggle("D");
    }

    private bool Eval(Op op, bool a, bool b)
    {
        switch (op)
        {
            case Op.And: return a && b;
            case Op.Or: return a || b;
            case Op.Xor: return a ^ b;
            default: return !a;
        }
    }

    private void Evaluate()
    {
        bool before = value.TryGetValue("O1", out bool o1) && o1;
        bool before2 = value.TryGetValue("O2", out bool o2) && o2;
        foreach (Gate g in gates) value[g.name] = Eval(g.op, value[g.a], g.b != null && value[g.b]);
        if ((value["O1"] && !before) || (value["O2"] && !before2)) AudioManager.Play(SfxId.HackLine, 0.7f);

        Color on = new Color(0.45f, 1f, 0.6f), off = new Color(0.18f, 0.22f, 0.35f);
        foreach (var (img, node) in wires) img.color = value[node] ? on : off;
        foreach (var kv in boxes)
        {
            bool v = value[kv.Key];
            bool isOut = kv.Key.StartsWith("O");
            kv.Value.color = isOut ? (v ? new Color(0.35f, 1f, 0.55f) : new Color(0.25f, 0.12f, 0.15f)) : (v ? new Color(0.12f, 0.35f, 0.25f) : new Color(0.08f, 0.1f, 0.18f));
        }
        foreach (string i in Inputs) labels[i].text = $"{i}\n<size=140%>{(value[i] ? 1 : 0)}</size>";
    }

    // ------------------------------------------------------------ arayüz
    private void BuildUi()
    {
        built = true;
        var rt = (RectTransform)transform;
        rt.sizeDelta = new Vector2(800, 460);
        canvasRoot = rt;

        // Önce teller (kutuların altında kalsın).
        foreach (string i in Inputs) outPort[i] = new Vector2(-330 + 40, InputY[System.Array.IndexOf(Inputs, i)]);
        foreach (Gate g in gates) outPort[g.name] = g.pos + new Vector2(-400 + 45, 0);
        foreach (Gate g in gates)
        {
            Vector2 boxLeft = g.pos + new Vector2(-400 - 45, 0);
            Wire(g.a, outPort[g.a], boxLeft + new Vector2(0, g.b != null ? 14 : 0));
            if (g.b != null) Wire(g.b, outPort[g.b], boxLeft + new Vector2(0, -14));
        }

        // Girişler (tıklanır).
        for (int i = 0; i < Inputs.Length; i++)
        {
            string name = Inputs[i];
            var box = Box(name, new Vector2(-330, InputY[i]), new Vector2(80, 70));
            var btn = box.gameObject.AddComponent<Button>();
            btn.onClick.AddListener(() => Toggle(name));
            labels[name] = Label(box.transform, "", 22, Color.white);
        }
        // Kapılar ve çıkışlar.
        foreach (Gate g in gates)
        {
            bool isOut = g.name.StartsWith("O");
            var box = Box(g.name, g.pos + new Vector2(-400, 0), new Vector2(90, isOut ? 80 : 60));
            string op = g.op == Op.And ? "VE" : g.op == Op.Or ? "VEYA" : g.op == Op.Xor ? "ÖZEL\nVEYA" : "DEĞİL";
            Label(box.transform, isOut ? $"{op}\n<size=80%>ÇIKIŞ {g.name[1]}</size>" : op, isOut ? 18 : 18, new Color(0.9f, 0.95f, 1f));
        }
    }

    private void Wire(string node, Vector2 from, Vector2 to)
    {
        float midX = (from.x + to.x) / 2f;
        Segment(node, from, new Vector2(midX, from.y));
        Segment(node, new Vector2(midX, from.y), new Vector2(midX, to.y));
        Segment(node, new Vector2(midX, to.y), to);
    }

    private void Segment(string node, Vector2 a, Vector2 b)
    {
        var go = new GameObject("Wire", typeof(RectTransform));
        go.transform.SetParent(canvasRoot, false);
        var r = (RectTransform)go.transform;
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        Vector2 min = Vector2.Min(a, b), max = Vector2.Max(a, b);
        r.sizeDelta = new Vector2(Mathf.Max(4f, max.x - min.x + 4f), Mathf.Max(4f, max.y - min.y + 4f));
        r.anchoredPosition = (min + max) / 2f;
        var img = go.AddComponent<Image>(); img.raycastTarget = false;
        wires.Add((img, node));
    }

    private Image Box(string name, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(canvasRoot, false);
        var r = (RectTransform)go.transform;
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.sizeDelta = size; r.anchoredPosition = pos;
        var img = go.AddComponent<Image>();
        go.AddComponent<Outline>().effectColor = new Color(0.5f, 0.7f, 1f, 0.6f);
        boxes[name] = img;
        return img;
    }

    private static TextMeshProUGUI Label(Transform parent, string text, float size, Color color)
    {
        var go = new GameObject("Label", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var r = (RectTransform)go.transform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
        var t = go.AddComponent<TextMeshProUGUI>();
        if (TMP_Settings.defaultFontAsset != null) t.font = TMP_Settings.defaultFontAsset;
        t.text = text; t.fontSize = size; t.color = color; t.alignment = TextAlignmentOptions.Center; t.raycastTarget = false;
        return t;
    }
}
