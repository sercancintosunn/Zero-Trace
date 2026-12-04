using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// İkili desen bulmacası (Bölüm 3): 4 satır × 6 bit.
/// Her satırın sağında bir hedef sayı vardır (ör. "13,42,7,60").
/// Oyuncu bitlere tıklayarak ya da ok tuşları + Space ile 0/1 çevirir;
/// bütün satırların ikili değeri hedefe eşit olunca bulmaca çözülür.
/// </summary>
public class BinaryPuzzle : HackingPuzzle
{
    public override PuzzleType Kind => PuzzleType.Binary;
    public override string Title => "TERMİNAL // İKİLİ DESEN";
    public override string Instructions => "Her satırdaki bitleri (0/1) sağdaki hedef sayıya eşitle.\nTıkla ya da Ok tuşları + Space ile değiştir. ESC: çık";

    public const int Rows = 4;
    public const int Bits = 6;
    private static readonly int[] DefaultTargets = { 13, 42, 7, 60 };
    private static readonly int[] BitWeights = { 32, 16, 8, 4, 2, 1 };

    private static readonly Color BitOffColor = new Color(0.06f, 0.14f, 0.22f, 1f);
    private static readonly Color BitOnColor = new Color(0.11f, 0.42f, 0.52f, 1f);
    private static readonly Color BitSolvedOffColor = new Color(0.06f, 0.2f, 0.14f, 1f);
    private static readonly Color BitSolvedOnColor = new Color(0.16f, 0.62f, 0.34f, 1f);
    private static readonly Color CursorColor = new Color(0.45f, 0.95f, 1f, 0.95f);
    private static readonly Color HeaderColor = new Color(0.55f, 0.85f, 0.92f, 0.85f);
    private static readonly Color TextOffColor = new Color(0.55f, 0.72f, 0.82f, 1f);
    private static readonly Color TextOnColor = new Color(0.85f, 1f, 0.95f, 1f);
    private static readonly Color TargetPendingColor = new Color(0.65f, 0.9f, 1f, 1f);
    private static readonly Color TargetSolvedColor = new Color(0.35f, 1f, 0.58f, 1f);
    private static readonly Color RowBgNormal = new Color(0.05f, 0.09f, 0.15f, 0.75f);
    private static readonly Color RowBgSolved = new Color(0.06f, 0.22f, 0.14f, 0.85f);

    private readonly bool[,] bits = new bool[Rows, Bits];
    private readonly int[] targets = new int[Rows];
    private readonly bool[] rowSolved = new bool[Rows];

    private Image[] rowBackgrounds;
    private Image[,] bitImages;
    private Image[,] cursorFrames;
    private TMP_Text[,] bitLabels;
    private TMP_Text[] targetLabels;
    private TMP_Text[] currentLabels;

    private bool uiBuilt;
    private int cursorRow;
    private int cursorCol;

    public int RowValue(int row)
    {
        if (row < 0 || row >= Rows) return 0;
        int sum = 0;
        for (int c = 0; c < Bits; c++)
        {
            if (bits[row, c]) sum += BitWeights[c];
        }
        return sum;
    }

    public int TargetValue(int row) => row >= 0 && row < Rows ? targets[row] : 0;

    public bool IsRowSolved(int row) => row >= 0 && row < Rows && rowSolved[row];

    protected override void Build(string config)
    {
        ParseTargets(config);

        for (int r = 0; r < Rows; r++)
        {
            for (int c = 0; c < Bits; c++) bits[r, c] = false;
            rowSolved[r] = RowValue(r) == targets[r];
        }
        cursorRow = 0;
        cursorCol = 0;

        if (!uiBuilt) BuildUI();
        Refresh();
    }

    public void ToggleBit(int row, int col)
    {
        if (IsSolved || row < 0 || row >= Rows || col < 0 || col >= Bits) return;

        cursorRow = row;
        cursorCol = col;
        bits[row, col] = !bits[row, col];

        bool wasSolved = rowSolved[row];
        bool nowSolved = RowValue(row) == targets[row];
        rowSolved[row] = nowSolved;

        if (nowSolved && !wasSolved)
        {
            AudioManager.Play(SfxId.HackLine);
        }
        else
        {
            AudioManager.Play(SfxId.KeyPress, 0.9f, bits[row, col] ? 1.1f : 0.88f);
        }

        Refresh();
        if (AllRowsSolved()) MarkSolved();
    }

    private bool AllRowsSolved()
    {
        for (int r = 0; r < Rows; r++)
        {
            if (!rowSolved[r]) return false;
        }
        return true;
    }

    private void Update()
    {
        if (IsSolved || !uiBuilt) return;

        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        bool moved = false;
        if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame)
        {
            cursorRow = (cursorRow + Rows - 1) % Rows;
            moved = true;
        }
        else if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame)
        {
            cursorRow = (cursorRow + 1) % Rows;
            moved = true;
        }
        else if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame)
        {
            cursorCol = (cursorCol + Bits - 1) % Bits;
            moved = true;
        }
        else if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame)
        {
            cursorCol = (cursorCol + 1) % Bits;
            moved = true;
        }

        if (moved)
        {
            AudioManager.Play(SfxId.KeyPress, 0.35f, 0.75f);
            Refresh();
        }

        if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
        {
            ToggleBit(cursorRow, cursorCol);
        }
    }

    private void ParseTargets(string config)
    {
        for (int i = 0; i < Rows; i++) targets[i] = DefaultTargets[i];
        if (string.IsNullOrWhiteSpace(config)) return;

        string[] tokens = config.Split(new[] { ',', ';', '\n', '\r', ' ' }, StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < Rows && i < tokens.Length; i++)
        {
            if (int.TryParse(tokens[i].Trim(), out int val))
            {
                targets[i] = Mathf.Clamp(val, 1, 63);
            }
        }
    }

    private void BuildUI()
    {
        uiBuilt = true;

        var root = (RectTransform)transform;
        root.sizeDelta = new Vector2(740f, 440f);

        TMP_FontAsset font = ResolveFont();

        rowBackgrounds = new Image[Rows];
        bitImages = new Image[Rows, Bits];
        cursorFrames = new Image[Rows, Bits];
        bitLabels = new TMP_Text[Rows, Bits];
        targetLabels = new TMP_Text[Rows];
        currentLabels = new TMP_Text[Rows];

        const float cellSize = 68f;
        const float cellGap = 10f;
        const float rowStep = 82f;
        const float firstColX = -278f;
        const float headerY = 162f;
        const float firstRowY = 98f;
        const float readoutX = 242f;

        // Sütun başlıkları: bit değerleri (32 16 8 4 2 1) + hedef etiketi.
        for (int c = 0; c < Bits; c++)
        {
            float x = firstColX + c * (cellSize + cellGap);
            TMP_Text header = CreateText(root, $"Weight_{BitWeights[c]}", font, BitWeights[c].ToString(), 22, HeaderColor);
            var rt = header.rectTransform;
            rt.sizeDelta = new Vector2(cellSize, 32f);
            rt.anchoredPosition = new Vector2(x, headerY);
        }

        TMP_Text targetHeader = CreateText(root, "TargetHeader", font, "HEDEF", 20, HeaderColor);
        targetHeader.rectTransform.sizeDelta = new Vector2(180f, 32f);
        targetHeader.rectTransform.anchoredPosition = new Vector2(readoutX, headerY);

        // 4 satır × 6 bit + sağ tarafta hedef göstergesi.
        for (int r = 0; r < Rows; r++)
        {
            float y = firstRowY - r * rowStep;

            var bgGo = new GameObject($"Row_{r}", typeof(RectTransform), typeof(Image));
            var bgRt = (RectTransform)bgGo.transform;
            bgRt.SetParent(root, false);
            bgRt.sizeDelta = new Vector2(704f, 76f);
            bgRt.anchoredPosition = new Vector2(0f, y);
            var bgImg = bgGo.GetComponent<Image>();
            bgImg.color = RowBgNormal;
            bgImg.raycastTarget = false;
            rowBackgrounds[r] = bgImg;

            for (int c = 0; c < Bits; c++)
            {
                float x = firstColX + c * (cellSize + cellGap);
                CreateBitButton(root, font, r, c, x, y, cellSize);
            }

            // Sağda mevcut toplam (küçük) ve hedef sayı (büyük).
            TMP_Text curr = CreateText(root, $"Current_{r}", font, "0", 22, TextOffColor);
            curr.alignment = TextAlignmentOptions.Right;
            curr.rectTransform.sizeDelta = new Vector2(72f, 44f);
            curr.rectTransform.anchoredPosition = new Vector2(readoutX - 58f, y);
            currentLabels[r] = curr;

            TMP_Text target = CreateText(root, $"Target_{r}", font, "/ 0", 34, TargetPendingColor);
            target.alignment = TextAlignmentOptions.Left;
            target.rectTransform.sizeDelta = new Vector2(116f, 52f);
            target.rectTransform.anchoredPosition = new Vector2(readoutX + 42f, y);
            targetLabels[r] = target;
        }
    }

    private void CreateBitButton(RectTransform parent, TMP_FontAsset font, int row, int col, float x, float y, float size)
    {
        // Klavye imleci için dış çerçeve.
        var frameGo = new GameObject($"Cursor_{row}_{col}", typeof(RectTransform), typeof(Image));
        var frameRt = (RectTransform)frameGo.transform;
        frameRt.SetParent(parent, false);
        frameRt.sizeDelta = new Vector2(size + 6f, size + 6f);
        frameRt.anchoredPosition = new Vector2(x, y);
        var frameImg = frameGo.GetComponent<Image>();
        frameImg.color = CursorColor;
        frameImg.raycastTarget = false;
        cursorFrames[row, col] = frameImg;

        var btnGo = new GameObject($"Bit_{row}_{col}", typeof(RectTransform), typeof(Image), typeof(Button));
        var btnRt = (RectTransform)btnGo.transform;
        btnRt.SetParent(parent, false);
        btnRt.sizeDelta = new Vector2(size, size);
        btnRt.anchoredPosition = new Vector2(x, y);

        var img = btnGo.GetComponent<Image>();
        img.color = BitOffColor;
        bitImages[row, col] = img;

        TMP_Text label = CreateText(btnRt, "Label", font, "0", 36, TextOffColor);
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.sizeDelta = Vector2.zero;
        bitLabels[row, col] = label;

        var button = btnGo.GetComponent<Button>();
        // Tıklayınca EventSystem seçimi kalmasın: yoksa Space aynı düğmeyi iki kez çevirebilir.
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        int r = row, c = col;
        button.onClick.AddListener(() =>
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            ToggleBit(r, c);
        });
    }

    private TMP_FontAsset ResolveFont()
    {
        HackingScreen screen = GetComponentInParent<HackingScreen>();
        if (screen != null)
        {
            TMP_Text sample = screen.GetComponentInChildren<TMP_Text>(true);
            if (sample != null && sample.font != null) return sample.font;
        }
        return TMP_Settings.defaultFontAsset;
    }

    private static TMP_Text CreateText(Transform parent, string name, TMP_FontAsset font, string text, float fontSize, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        var tmp = go.GetComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;
        tmp.raycastTarget = false;
        return tmp;
    }

    private void Refresh()
    {
        if (!uiBuilt) return;

        for (int r = 0; r < Rows; r++)
        {
            bool solved = rowSolved[r];
            rowBackgrounds[r].color = solved ? RowBgSolved : RowBgNormal;

            for (int c = 0; c < Bits; c++)
            {
                bool on = bits[r, c];
                bitLabels[r, c].text = on ? "1" : "0";
                bitLabels[r, c].color = on ? TextOnColor : TextOffColor;
                bitImages[r, c].color = solved
                    ? (on ? BitSolvedOnColor : BitSolvedOffColor)
                    : (on ? BitOnColor : BitOffColor);

                bool selected = !IsSolved && r == cursorRow && c == cursorCol;
                cursorFrames[r, c].enabled = selected;
            }

            int sum = RowValue(r);
            currentLabels[r].text = sum.ToString();
            currentLabels[r].color = solved ? TargetSolvedColor : TextOffColor;

            targetLabels[r].text = solved ? $"= {targets[r]}" : $"/ {targets[r]}";
            targetLabels[r].color = solved ? TargetSolvedColor : TargetPendingColor;
        }
    }
}
