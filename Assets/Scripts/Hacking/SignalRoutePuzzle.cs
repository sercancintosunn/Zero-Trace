using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Bölüm 6 final bulmacası: sinyal yolu. 6x6 ızgaradaki kablo parçalarını tıklayarak döndür;
/// soldaki kaynaktan çıkan sinyal altı tesis düğümünün hepsinden geçip sağdaki ZERO çekirdeğine ulaşsın.
/// ZERO bunu "birleşme protokolü" sanıyor. Arayüz kodla kurulur. Ayar dizesi: karıştırma tohumu (boş = 6).
/// </summary>
public class SignalRoutePuzzle : HackingPuzzle
{
    private const int N = 6;
    private const float Cell = 66f;

    public override PuzzleType Kind => PuzzleType.SignalRoute;
    public override string Title => "TERMİNAL // BİRLEŞME";
    public override string Instructions =>
        "Parçaları tıklayarak döndür (sağ tık: ters). Sinyal ALTI tesis düğümünden geçip ZERO'ya ulaşmalı.\n" +
        "Ok tuşları + Space de olur. ESC: çık";

    // Yön bitleri: 1 yukarı, 2 sağ, 4 aşağı, 8 sol (ızgarada y aşağı doğru artar).
    private static readonly Vector2Int[] Dir = { new Vector2Int(0, -1), new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(-1, 0) };
    private static readonly string[] NodeNames = { "OMNI", "OXYGEN", "KRIPTON", "AEGIS", "NEBULA", "SENTRA" };
    private static readonly int[] NodePathIndex = { 4, 9, 14, 19, 24, 29 };

    // Çözüm yolu: (0,2) hücresine soldan girer, (5,3) hücresinden sağa çıkar. 35 hücre.
    private static readonly Vector2Int[] Path =
    {
        V(0,2), V(1,2), V(2,2), V(3,2), V(3,3), V(3,4), V(2,4), V(1,4), V(1,3), V(0,3), V(0,4), V(0,5),
        V(1,5), V(2,5), V(3,5), V(4,5), V(5,5), V(5,4), V(4,4), V(4,3), V(4,2), V(4,1), V(3,1), V(2,1),
        V(1,1), V(0,1), V(0,0), V(1,0), V(2,0), V(3,0), V(4,0), V(5,0), V(5,1), V(5,2), V(5,3),
    };
    private static Vector2Int V(int x, int y) => new Vector2Int(x, y);
    private static readonly Vector2Int Source = V(0, 2), Core = V(5, 3);

    private readonly int[,] mask = new int[N, N];
    private readonly bool[,] powered = new bool[N, N];
    private readonly Dictionary<Vector2Int, int> nodeAt = new Dictionary<Vector2Int, int>();
    private readonly Image[,] backs = new Image[N, N];
    private readonly Image[,,] arms = new Image[N, N, 4];
    private readonly Image[,] hubs = new Image[N, N];
    private TextMeshProUGUI status;
    private Image coreBox;
    private Vector2Int cursor;
    private bool built;

    protected override void Build(string config)
    {
        if (!built) BuildUi();
        int seed = int.TryParse(config?.Trim(), out int s) ? s : 6;
        Setup(seed);
        Refresh();
    }

    private static int Bit(Vector2Int d)
    {
        for (int i = 0; i < 4; i++) if (Dir[i] == d) return 1 << i;
        return 0;
    }

    private static int RotateCw(int m) => ((m << 1) | (m >> 3)) & 15;

    private void Setup(int seed)
    {
        var rng = new System.Random(seed);
        var onPath = new HashSet<Vector2Int>(Path);
        for (int i = 0; i < Path.Length; i++)
        {
            int m = 0;
            m |= i == 0 ? 8 : Bit(Path[i - 1] - Path[i]);
            m |= i == Path.Length - 1 ? 2 : Bit(Path[i + 1] - Path[i]);
            mask[Path[i].x, Path[i].y] = m;
        }
        int[] decoys = { 5, 10, 3, 6, 7, 11 };
        for (int x = 0; x < N; x++) for (int y = 0; y < N; y++)
            if (!onPath.Contains(V(x, y))) mask[x, y] = decoys[rng.Next(decoys.Length)];

        nodeAt.Clear();
        for (int i = 0; i < NodePathIndex.Length; i++) nodeAt[Path[NodePathIndex[i]]] = i;

        // Karıştır: her parçayı 1-3 kez döndür (düz parçada 2 tur aynı kalır, 1 ya da 3 seç).
        for (int x = 0; x < N; x++) for (int y = 0; y < N; y++)
        {
            int m = mask[x, y];
            bool straight = m == 5 || m == 10;
            int turns = straight ? 1 : 1 + rng.Next(3);
            for (int t = 0; t < turns; t++) m = RotateCw(m);
            mask[x, y] = m;
        }
        ComputePower();
        if (Solved()) mask[Source.x, Source.y] = RotateCw(mask[Source.x, Source.y]);
        cursor = Source;
    }

    private void ComputePower()
    {
        System.Array.Clear(powered, 0, powered.Length);
        if ((mask[Source.x, Source.y] & 8) == 0) return;
        var q = new Queue<Vector2Int>();
        powered[Source.x, Source.y] = true; q.Enqueue(Source);
        while (q.Count > 0)
        {
            Vector2Int c = q.Dequeue();
            for (int i = 0; i < 4; i++)
            {
                if ((mask[c.x, c.y] & (1 << i)) == 0) continue;
                Vector2Int n = c + Dir[i];
                if (n.x < 0 || n.y < 0 || n.x >= N || n.y >= N || powered[n.x, n.y]) continue;
                if ((mask[n.x, n.y] & (1 << ((i + 2) % 4))) == 0) continue;
                powered[n.x, n.y] = true; q.Enqueue(n);
            }
        }
    }

    private int NodesPowered()
    {
        int k = 0;
        foreach (var kv in nodeAt) if (powered[kv.Key.x, kv.Key.y]) k++;
        return k;
    }

    private bool Solved() => powered[Core.x, Core.y] && (mask[Core.x, Core.y] & 2) != 0 && NodesPowered() == nodeAt.Count;

    private void Rotate(Vector2Int c, bool clockwise)
    {
        if (IsSolved) return;
        cursor = c;
        int before = NodesPowered();
        int m = mask[c.x, c.y];
        mask[c.x, c.y] = clockwise ? RotateCw(m) : RotateCw(RotateCw(RotateCw(m)));
        ComputePower();
        AudioManager.Play(NodesPowered() > before ? SfxId.HackLine : SfxId.HackNode, 0.6f, clockwise ? 1f : 0.9f);
        Refresh();
        if (Solved()) { status.text = "<color=#4BE38A>PROTOKOL HAZIR — ALTI PARÇA BAĞLANDI</color>"; MarkSolved(); }
    }

    private void Update()
    {
        if (IsSolved || !built) return;
        Keyboard k = Keyboard.current;
        if (k == null) return;
        Vector2Int move = Vector2Int.zero;
        if (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame) move = V(-1, 0);
        if (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame) move = V(1, 0);
        if (k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame) move = V(0, -1);
        if (k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame) move = V(0, 1);
        if (move != Vector2Int.zero) { cursor = new Vector2Int(Mathf.Clamp(cursor.x + move.x, 0, N - 1), Mathf.Clamp(cursor.y + move.y, 0, N - 1)); Refresh(); }
        if (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame) Rotate(cursor, true);
    }

    private void Refresh()
    {
        Color live = new Color(0.3f, 0.95f, 0.85f), dead = new Color(0.25f, 0.28f, 0.42f);
        for (int x = 0; x < N; x++) for (int y = 0; y < N; y++)
        {
            bool p = powered[x, y];
            for (int i = 0; i < 4; i++)
            {
                arms[x, y, i].enabled = (mask[x, y] & (1 << i)) != 0;
                arms[x, y, i].color = p ? live : dead;
            }
            hubs[x, y].color = p ? live : dead;
            bool node = nodeAt.ContainsKey(V(x, y));
            Color back = node ? (p ? new Color(0.28f, 0.18f, 0.5f) : new Color(0.18f, 0.12f, 0.32f)) : new Color(0.06f, 0.08f, 0.13f);
            if (V(x, y) == cursor) back += new Color(0.08f, 0.08f, 0.1f, 0f);
            backs[x, y].color = back;
        }
        bool coreLive = powered[Core.x, Core.y] && (mask[Core.x, Core.y] & 2) != 0;
        coreBox.color = coreLive ? new Color(0.3f, 0.95f, 0.85f) : new Color(0.25f, 0.1f, 0.12f);
        if (!IsSolved) status.text = $"Bağlı düğümler: {NodesPowered()}/{nodeAt.Count}" + (coreLive ? "  ·  ZERO'ya ulaşıldı" : "");
    }

    // ------------------------------------------------------------ arayüz
    private void BuildUi()
    {
        built = true;
        var rt = (RectTransform)transform;
        rt.sizeDelta = new Vector2(Cell * N + 260f, Cell * N + 70f);
        TMP_FontAsset font = TMP_Settings.defaultFontAsset;

        for (int x = 0; x < N; x++) for (int y = 0; y < N; y++)
        {
            Vector2 pos = new Vector2((x - (N - 1) / 2f) * Cell, ((N - 1) / 2f - y) * Cell + 20f);
            var cellGo = new GameObject($"Cell{x}{y}", typeof(RectTransform));
            cellGo.transform.SetParent(transform, false);
            var crt = (RectTransform)cellGo.transform;
            crt.sizeDelta = new Vector2(Cell - 4f, Cell - 4f); crt.anchoredPosition = pos;
            backs[x, y] = cellGo.AddComponent<Image>();
            var click = cellGo.AddComponent<UiClickHandler>();
            Vector2Int c = V(x, y);
            click.onClick = right => Rotate(c, !right);

            for (int i = 0; i < 4; i++)
            {
                var a = NewImage(cellGo.transform, "Arm");
                Vector2 d = new Vector2(Dir[i].x, -Dir[i].y);
                a.rectTransform.sizeDelta = Dir[i].x != 0 ? new Vector2(Cell / 2f, 12f) : new Vector2(12f, Cell / 2f);
                a.rectTransform.anchoredPosition = d * (Cell / 4f - 1f);
                arms[x, y, i] = a;
            }
            hubs[x, y] = NewImage(cellGo.transform, "Hub");
            hubs[x, y].rectTransform.sizeDelta = new Vector2(16f, 16f);

            if (nodeAt.Count == 0) { } // düğüm etiketleri Setup'tan sonra eklenir
        }
        // Düğüm etiketleri (yol sabit olduğu için konumları da sabit).
        for (int i = 0; i < NodePathIndex.Length; i++)
        {
            Vector2Int c = Path[NodePathIndex[i]];
            var t = NewText(backs[c.x, c.y].transform, NodeNames[i], 11f, font);
            t.rectTransform.anchoredPosition = new Vector2(0f, -Cell / 2f + 10f);
        }
        // Kaynak ve ZERO çekirdeği.
        float rowSource = ((N - 1) / 2f - Source.y) * Cell + 20f, rowCore = ((N - 1) / 2f - Core.y) * Cell + 20f;
        var src = NewImage(transform, "Source"); src.color = new Color(0.3f, 0.95f, 0.85f);
        src.rectTransform.sizeDelta = new Vector2(90f, 44f); src.rectTransform.anchoredPosition = new Vector2(-(N / 2f) * Cell - 60f, rowSource);
        NewText(src.transform, "KAYNAK", 16f, font).color = new Color(0.02f, 0.1f, 0.1f);
        coreBox = NewImage(transform, "Core");
        coreBox.rectTransform.sizeDelta = new Vector2(90f, 44f); coreBox.rectTransform.anchoredPosition = new Vector2((N / 2f) * Cell + 60f, rowCore);
        NewText(coreBox.transform, "ZERO", 18f, font).color = Color.white;

        status = NewText(transform, "", 20f, font);
        status.rectTransform.sizeDelta = new Vector2(Cell * N + 200f, 30f);
        status.rectTransform.anchoredPosition = new Vector2(0f, -(N / 2f) * Cell - 10f);
    }

    private static Image NewImage(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>(); img.raycastTarget = false;
        return img;
    }

    private static TextMeshProUGUI NewText(Transform parent, string text, float size, TMP_FontAsset font)
    {
        var go = new GameObject("Text", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text; t.fontSize = size; t.alignment = TextAlignmentOptions.Center; t.raycastTarget = false;
        t.rectTransform.sizeDelta = new Vector2(Cell * 1.4f, 24f);
        return t;
    }
}
