using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Renkli düğüm eşleştirme: aynı renkteki iki düğümü komşu kareler üzerinden bir hatla bağla.
/// Hatlar kesişemez; başka bir hattın üstünden geçersen o hat o noktadan kesilir.
/// Ayar metni: her satır bir ızgara satırı, harf = düğüm rengi, nokta = boş kare.
/// Örnek: "R.G.Y\n.....\n..B..\n.G...\nRB..Y"
/// </summary>
public class NodeLinkPuzzle : HackingPuzzle
{
    public override PuzzleType Kind => PuzzleType.NodeLink;
    public override string Title => "TERMİNAL // DÜĞÜM BAĞLAMA";
    public override string Instructions => "Aynı renkteki düğümleri fareyle sürükleyerek bağla. Hatlar kesişemez.\nESC: çık";

    [SerializeField] protected RectTransform gridRoot;
    [SerializeField] protected Sprite nodeSprite;
    [SerializeField, Min(20f)] protected float cellSize = 88f;
    [SerializeField, Min(0f)] protected float cellGap = 6f;
    [SerializeField] protected Color emptyColor = new Color(0.08f, 0.12f, 0.1f, 1f);

    protected static readonly Dictionary<char, Color> Palette = new Dictionary<char, Color>
    {
        { 'R', new Color(1f, 0.25f, 0.3f) }, { 'G', new Color(0.2f, 1f, 0.45f) },
        { 'B', new Color(0.25f, 0.55f, 1f) }, { 'Y', new Color(1f, 0.9f, 0.2f) },
        { 'C', new Color(0.2f, 0.95f, 1f) }, { 'M', new Color(0.95f, 0.3f, 1f) },
        { 'O', new Color(1f, 0.6f, 0.15f) }, { 'W', new Color(0.9f, 0.9f, 0.9f) }
    };

    protected int width;
    protected int height;
    protected char[,] nodes;                 // '\0' = düğüm yok
    protected readonly Dictionary<char, List<Vector2Int>> paths = new Dictionary<char, List<Vector2Int>>();
    protected Image[,] cellImages;
    protected Image[,] nodeImages;
    protected char activeColor;              // '\0' = çizim yok

    public int Width => width;
    public int Height => height;

    protected override void Build(string config)
    {
        foreach (Transform child in gridRoot) Destroy(child.gameObject);
        paths.Clear();
        activeColor = '\0';

        string[] rows = config.Replace("\r", "").Split('\n');
        var cleanRows = new List<string>();
        foreach (string row in rows)
        {
            string trimmed = row.Trim();
            if (trimmed.Length > 0) cleanRows.Add(trimmed);
        }

        height = cleanRows.Count;
        width = 0;
        foreach (string row in cleanRows) width = Mathf.Max(width, row.Length);

        nodes = new char[width, height];
        cellImages = new Image[width, height];
        nodeImages = new Image[width, height];

        float step = cellSize + cellGap;
        Vector2 origin = new Vector2(-(width - 1) * step * 0.5f, (height - 1) * step * 0.5f);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                char c = x < cleanRows[y].Length ? char.ToUpperInvariant(cleanRows[y][x]) : '.';
                if (c != '.' && Palette.ContainsKey(c))
                {
                    nodes[x, y] = c;
                    if (!paths.ContainsKey(c)) paths[c] = new List<Vector2Int>();
                }
                CreateCell(new Vector2Int(x, y), origin + new Vector2(x * step, -y * step));
            }
        }
        Refresh();
    }

    private void CreateCell(Vector2Int cell, Vector2 position)
    {
        var go = new GameObject($"Cell {cell.x},{cell.y}", typeof(RectTransform), typeof(Image), typeof(NodeLinkCell));
        var rect = (RectTransform)go.transform;
        rect.SetParent(gridRoot, false);
        rect.sizeDelta = new Vector2(cellSize, cellSize);
        rect.anchoredPosition = position;
        cellImages[cell.x, cell.y] = go.GetComponent<Image>();
        go.GetComponent<NodeLinkCell>().Init(this, cell);

        if (nodes[cell.x, cell.y] != '\0')
        {
            var node = new GameObject("Node", typeof(RectTransform), typeof(Image));
            var nodeRect = (RectTransform)node.transform;
            nodeRect.SetParent(rect, false);
            nodeRect.sizeDelta = new Vector2(cellSize * 0.62f, cellSize * 0.62f);
            var image = node.GetComponent<Image>();
            image.sprite = nodeSprite;
            image.raycastTarget = false;
            nodeImages[cell.x, cell.y] = image;
        }
    }

    // ---------- Çizim (fare olayları ve testler bu üç metodu kullanır) ----------

    /// <summary>Bir düğümden ya da mevcut bir hattın üstünden çizime başlar.</summary>
    public bool BeginPath(Vector2Int cell)
    {
        if (IsSolved || !InBounds(cell)) return false;

        char node = nodes[cell.x, cell.y];
        if (node != '\0')
        {
            activeColor = node;
            paths[node].Clear();
            paths[node].Add(cell);
            Refresh();
            AudioManager.Play(SfxId.HackNode, 0.6f);
            return true;
        }

        char owner = OwnerOf(cell);
        if (owner == '\0') return false;

        activeColor = owner;
        TruncateAfter(owner, cell);
        Refresh();
        return true;
    }

    /// <summary>Çizilen hattı komşu kareye uzatır.</summary>
    public virtual void ExtendPath(Vector2Int cell)
    {
        if (activeColor == '\0' || IsSolved || !InBounds(cell)) return;

        List<Vector2Int> path = paths[activeColor];
        if (path.Count == 0) return;

        Vector2Int last = path[path.Count - 1];
        if (Mathf.Abs(last.x - cell.x) + Mathf.Abs(last.y - cell.y) != 1) return;

        // Kendi hattına geri dönmek: o noktaya kadar geri sar.
        int index = path.IndexOf(cell);
        if (index >= 0)
        {
            path.RemoveRange(index + 1, path.Count - index - 1);
            Refresh();
            return;
        }

        if (IsConnected(activeColor)) return; // hat zaten tamam

        char node = nodes[cell.x, cell.y];
        if (node != '\0' && node != activeColor) return; // başka rengin düğümünden geçilmez

        char owner = OwnerOf(cell);
        if (owner != '\0' && owner != activeColor) TruncateFrom(owner, cell);

        path.Add(cell);
        Refresh();
        if (IsConnected(activeColor)) AudioManager.Play(SfxId.HackLine);
        else AudioManager.Play(SfxId.HackNode, 0.25f, 1f + path.Count * 0.03f);
    }

    public virtual void EndPath()
    {
        if (activeColor == '\0') return;
        activeColor = '\0';
        if (CanSolve()) MarkSolved();
    }

    protected virtual bool CanSolve() => AllConnected();

    public bool IsConnected(char color)
    {
        if (!paths.TryGetValue(color, out List<Vector2Int> path) || path.Count < 2) return false;
        Vector2Int a = path[0];
        Vector2Int b = path[path.Count - 1];
        return a != b && nodes[a.x, a.y] == color && nodes[b.x, b.y] == color;
    }

    public bool AllConnected()
    {
        foreach (char color in paths.Keys)
        {
            if (!IsConnected(color)) return false;
        }
        return paths.Count > 0;
    }

    protected virtual void Update()
    {
        Mouse mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.wasReleasedThisFrame) EndPath();
    }

    // ---------- Yardımcılar ----------

    private bool InBounds(Vector2Int c) => c.x >= 0 && c.y >= 0 && c.x < width && c.y < height;

    private char OwnerOf(Vector2Int cell)
    {
        foreach (var pair in paths)
        {
            if (pair.Value.Contains(cell)) return pair.Key;
        }
        return '\0';
    }

    private void TruncateAfter(char color, Vector2Int cell)
    {
        List<Vector2Int> path = paths[color];
        int index = path.IndexOf(cell);
        if (index >= 0) path.RemoveRange(index + 1, path.Count - index - 1);
    }

    private void TruncateFrom(char color, Vector2Int cell)
    {
        List<Vector2Int> path = paths[color];
        int index = path.IndexOf(cell);
        if (index >= 0) path.RemoveRange(index, path.Count - index);
    }

    protected virtual void Refresh()
    {
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                cellImages[x, y].color = emptyColor;
                if (nodeImages[x, y] != null) nodeImages[x, y].color = Palette[nodes[x, y]];
            }
        }

        foreach (var pair in paths)
        {
            Color color = Palette[pair.Key];
            Color fill = IsConnected(pair.Key) ? color * 0.75f : color * 0.5f;
            fill.a = 1f;
            foreach (Vector2Int cell in pair.Value) cellImages[cell.x, cell.y].color = fill;
        }
    }
}
