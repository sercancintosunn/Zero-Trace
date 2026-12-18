using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Bölüm 5 (GEMINI) bulmacası: 1. bölümdeki düğüm bağlama mekaniğini temel alır.
/// İkiz/çift temasına uygun olarak daha büyük bir matriste (6x6, 5 çift) tüm ikiz düğümleri
/// kesişmeden bağlamayı ve hiçbir boş kare bırakmamayı (tam devre doluluğu) gerektirir.
/// Eski LogicCircuitPuzzle yedek olarak korunur (Terminal'de puzzleType değiştirilerek geri dönülebilir).
/// </summary>
public class GeminiNodeLinkPuzzle : NodeLinkPuzzle
{
    public override PuzzleType Kind => PuzzleType.GeminiNodeLink;
    public override string Title => "TERMİNAL // GEMINI İKİZ MATRİSİ";
    public override string Instructions =>
        "Aynı renkteki ikiz düğümleri bağla ve TÜM kareleri doldur (boş kare kalmasın).\n" +
        "Hatlar kesişemez. Sıfırla: [R]  ·  Çık: [ESC]";

    [Header("GEMINI Bulmaca Ayarları (Inspector'dan Düzenlenebilir)")]
    [Tooltip("Terminaldeki puzzleConfig boşsa bu ızgara düzeni kullanılır. Her satır bir ızgara satırıdır.")]
    [SerializeField, TextArea(5, 8)] private string defaultLayout =
        "R...B.\n" +
        ".G....\n" +
        ".YRY..\n" +
        "....CB\n" +
        ".G....\n" +
        "C.....";

    [Tooltip("Aktifse tüm ikizler bağlansa bile ızgaradaki bütün kareler dolmadan çözüm tamamlanmaz.")]
    [SerializeField] private bool requireFullGrid = true;

    [SerializeField] private string themeBadge = "GEMINI // ÇİFT PROTOKOLÜ";

    private string activeConfig;
    private bool uiInitialized;
    private TextMeshProUGUI progressLabel;
    private TextMeshProUGUI feedbackLabel;
    private float feedbackUntil;

    private static Sprite generatedCircleSprite;

    protected override void Build(string config)
    {
        EnsureUi();

        cellSize = 62f;
        cellGap = 5f;
        emptyColor = new Color(0.08f, 0.08f, 0.14f, 1f);

        activeConfig = string.IsNullOrWhiteSpace(config) ? defaultLayout : config;
        base.Build(activeConfig);

        // GEMINI teması: ikiz düğüm çiftlerini hafifçe vurgula (düğüm kareleri koyu mor/lacivert zemin).
        ShowFeedback(themeBadge + " — İkizleri bağla, boş kare bırakma.", new Color(0.72f, 0.65f, 1f));
    }

    public override void ExtendPath(Vector2Int cell)
    {
        if (activeColor != '\0' && !IsSolved && cell.x >= 0 && cell.y >= 0 && cell.x < width && cell.y < height)
        {
            List<Vector2Int> path = paths[activeColor];
            if (path.Count > 0)
            {
                Vector2Int last = path[path.Count - 1];
                if (Mathf.Abs(last.x - cell.x) + Mathf.Abs(last.y - cell.y) == 1)
                {
                    char targetNode = nodes[cell.x, cell.y];
                    if (targetNode != '\0' && targetNode != activeColor)
                    {
                        ShowFeedback("Yanlış bağlantı! Yalnızca aynı renkteki ikiziyle bağla.", new Color(1f, 0.45f, 0.45f), 1.8f);
                        AudioManager.Play(SfxId.KeyPress, 0.35f, 0.65f);
                        return;
                    }
                }
            }
        }

        base.ExtendPath(cell);
    }

    public override void EndPath()
    {
        if (activeColor == '\0') return;
        activeColor = '\0';

        if (CanSolve())
        {
            ShowFeedback("İKİZ SENKRONİZASYONU TAMAMLANDI!", new Color(0.35f, 1f, 0.6f), 2f);
            MarkSolved();
        }
        else if (AllConnected() && requireFullGrid)
        {
            int filled = CountFilledCells();
            int total = width * height;
            ShowFeedback($"Çiftler bağlı ama {total - filled} boş kare kaldı! Tüm devre karelerini doldur.", new Color(1f, 0.78f, 0.3f), 3f);
            AudioManager.Play(SfxId.KeyPress, 0.4f, 0.7f);
        }
    }

    protected override bool CanSolve()
    {
        if (!AllConnected()) return false;
        return !requireFullGrid || CountFilledCells() == width * height;
    }

    protected override void Update()
    {
        base.Update();
        if (IsSolved) return;

        Keyboard k = Keyboard.current;
        if (k != null && k.rKey.wasPressedThisFrame) ResetPuzzle();

        if (feedbackLabel != null && feedbackUntil > 0f && Time.unscaledTime > feedbackUntil)
        {
            feedbackUntil = -1f;
            feedbackLabel.text = themeBadge;
            feedbackLabel.color = new Color(0.68f, 0.62f, 0.96f);
        }
    }

    public void ResetPuzzle()
    {
        if (IsSolved || string.IsNullOrEmpty(activeConfig)) return;
        AudioManager.Play(SfxId.KeyPress, 0.5f, 0.85f);
        base.Build(activeConfig);
        ShowFeedback("Matris sıfırlandı.", new Color(0.75f, 0.85f, 1f), 1.5f);
    }

    protected override void Refresh()
    {
        base.Refresh();
        if (progressLabel == null || width <= 0 || height <= 0) return;

        int connectedPairs = 0;
        foreach (char c in paths.Keys)
        {
            if (IsConnected(c)) connectedPairs++;
        }
        int filled = CountFilledCells();
        int total = width * height;

        string fullColor = filled == total ? "#66FF99" : "#C8B8FF";
        progressLabel.text = $"İKİZ ÇİFT: <b>{connectedPairs}/{paths.Count}</b>    ·    DEVRE ALANI: <color={fullColor}><b>{filled}/{total}</b></color>";
    }

    private int CountFilledCells()
    {
        var occupied = new HashSet<Vector2Int>();
        foreach (var pair in paths)
        {
            foreach (Vector2Int c in pair.Value) occupied.Add(c);
        }
        return occupied.Count;
    }

    private void ShowFeedback(string message, Color color, float duration = -1f)
    {
        if (feedbackLabel == null) return;
        feedbackLabel.text = message;
        feedbackLabel.color = color;
        feedbackUntil = duration > 0f ? Time.unscaledTime + duration : -1f;
    }

    private void EnsureUi()
    {
        if (uiInitialized) return;
        uiInitialized = true;

        if (nodeSprite == null) nodeSprite = GetOrCreateCircleSprite();

        // Üst bilgi çubuğu: ilerleme ve Sıfırla düğmesi
        var topBar = new GameObject("GeminiTopBar", typeof(RectTransform));
        topBar.transform.SetParent(transform, false);
        var topRt = (RectTransform)topBar.transform;
        topRt.anchorMin = new Vector2(0.05f, 0.88f);
        topRt.anchorMax = new Vector2(0.95f, 0.99f);
        topRt.offsetMin = topRt.offsetMax = Vector2.zero;

        var progGo = new GameObject("Progress", typeof(RectTransform));
        progGo.transform.SetParent(topRt, false);
        var progRt = (RectTransform)progGo.transform;
        progRt.anchorMin = new Vector2(0f, 0f);
        progRt.anchorMax = new Vector2(0.76f, 1f);
        progRt.offsetMin = progRt.offsetMax = Vector2.zero;
        progressLabel = progGo.AddComponent<TextMeshProUGUI>();
        if (TMP_Settings.defaultFontAsset != null) progressLabel.font = TMP_Settings.defaultFontAsset;
        progressLabel.fontSize = 20f;
        progressLabel.color = new Color(0.85f, 0.82f, 1f);
        progressLabel.alignment = TextAlignmentOptions.MidlineLeft;
        progressLabel.raycastTarget = false;

        var resetGo = new GameObject("ResetButton", typeof(RectTransform), typeof(Image), typeof(Button));
        resetGo.transform.SetParent(topRt, false);
        var resetRt = (RectTransform)resetGo.transform;
        resetRt.anchorMin = new Vector2(0.78f, 0.1f);
        resetRt.anchorMax = new Vector2(1f, 0.9f);
        resetRt.offsetMin = resetRt.offsetMax = Vector2.zero;
        var resetImg = resetGo.GetComponent<Image>();
        resetImg.color = new Color(0.22f, 0.16f, 0.36f, 1f);
        resetGo.GetComponent<Button>().onClick.AddListener(ResetPuzzle);

        var resetTextGo = new GameObject("Label", typeof(RectTransform));
        resetTextGo.transform.SetParent(resetRt, false);
        var rtrt = (RectTransform)resetTextGo.transform;
        rtrt.anchorMin = Vector2.zero;
        rtrt.anchorMax = Vector2.one;
        rtrt.offsetMin = rtrt.offsetMax = Vector2.zero;
        var resetTmp = resetTextGo.AddComponent<TextMeshProUGUI>();
        if (TMP_Settings.defaultFontAsset != null) resetTmp.font = TMP_Settings.defaultFontAsset;
        resetTmp.text = "SIFIRLA [R]";
        resetTmp.fontSize = 16f;
        resetTmp.color = Color.white;
        resetTmp.alignment = TextAlignmentOptions.Center;
        resetTmp.raycastTarget = false;

        // Izgara kökü
        if (gridRoot == null)
        {
            var gridGo = new GameObject("GeminiGrid", typeof(RectTransform));
            gridGo.transform.SetParent(transform, false);
            gridRoot = (RectTransform)gridGo.transform;
            gridRoot.anchorMin = new Vector2(0f, 0.1f);
            gridRoot.anchorMax = new Vector2(1f, 0.86f);
            gridRoot.offsetMin = gridRoot.offsetMax = Vector2.zero;
        }

        // Alt geri bildirim satırı
        var fbGo = new GameObject("Feedback", typeof(RectTransform));
        fbGo.transform.SetParent(transform, false);
        var fbRt = (RectTransform)fbGo.transform;
        fbRt.anchorMin = new Vector2(0.05f, 0f);
        fbRt.anchorMax = new Vector2(0.95f, 0.09f);
        fbRt.offsetMin = fbRt.offsetMax = Vector2.zero;
        feedbackLabel = fbGo.AddComponent<TextMeshProUGUI>();
        if (TMP_Settings.defaultFontAsset != null) feedbackLabel.font = TMP_Settings.defaultFontAsset;
        feedbackLabel.fontSize = 17f;
        feedbackLabel.alignment = TextAlignmentOptions.Center;
        feedbackLabel.raycastTarget = false;
    }

    private static Sprite GetOrCreateCircleSprite()
    {
        if (generatedCircleSprite != null) return generatedCircleSprite;

        const int size = 32;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        float center = (size - 1) * 0.5f;
        float radius = size * 0.44f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                tex.SetPixel(x, y, d <= radius ? Color.white : Color.clear);
            }
        }
        tex.Apply();
        generatedCircleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
        return generatedCircleSprite;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetCircleSprite() => generatedCircleSprite = null;
}
