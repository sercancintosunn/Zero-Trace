using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Bölüm 5 (GEMINI) Tangram bulmacası: 7 klasik parça, tek renk hedef silüet,
/// ızgara örnekleme tabanlı geometrik kapsam/çakışma kontrolü, ipucu sistemi ve
/// 3 bölgeli (Üst/Orta/Alt) taşmayan LayoutGroup arayüzü.
/// </summary>
public class TangramPuzzle : HackingPuzzle
{
    public override PuzzleType Kind => PuzzleType.Tangram;
    public override string Title => "Bölüm 5: NEBULA";
    public override string Instructions => "";
    public override bool UsesCustomLayout => true;

    private const float UnitScale = 64f;
    private const int SampleResolution = 42;

    [Header("Veri ve Zorluk (Inspector'dan Düzenlenebilir)")]
    [SerializeField] private TangramDatabase database;
    [SerializeField] private bool useDatabaseSettings = true;
    [SerializeField] private TangramDatabase.DifficultyPreset difficultyPreset = TangramDatabase.DifficultyPreset.OrtaZor;
    [SerializeField] private TangramDatabase.DifficultySettings customSettings = new TangramDatabase.DifficultySettings();
    [SerializeField, Min(0)] private int shapeIndex;

    private static readonly Color[] PieceColors =
    {
        new Color(0.28f, 0.78f, 0.96f, 0.94f), // BigTriangle1
        new Color(0.45f, 0.62f, 1.00f, 0.94f), // BigTriangle2
        new Color(0.68f, 0.48f, 0.98f, 0.94f), // MediumTriangle
        new Color(0.32f, 0.90f, 0.68f, 0.94f), // SmallTriangle1
        new Color(0.95f, 0.76f, 0.30f, 0.94f), // SmallTriangle2
        new Color(0.95f, 0.48f, 0.62f, 0.94f), // Square
        new Color(0.40f, 0.92f, 0.92f, 0.94f), // Parallelogram
    };

    private TangramDatabase.DifficultySettings activeSettings;
    private TangramDatabase.TangramShapeDefinition activeShape;
    private readonly List<TangramDatabase.PiecePlacement> activePlacements = new List<TangramDatabase.PiecePlacement>();
    private readonly List<TangramPieceView> pieces = new List<TangramPieceView>();
    private readonly List<Vector2> silhouetteSamples = new List<Vector2>();
    private readonly List<Vector2[]> silhouettePolys = new List<Vector2[]>();

    private RectTransform rootCard;
    private RectTransform playAreaRect;
    private TangramPolygonGraphic silhouetteGraphic;
    private TangramPolygonGraphic hintGraphic;
    private TextMeshProUGUI titleLabel;
    private TextMeshProUGUI statusLabel;
    private TextMeshProUGUI hintButtonLabel;
    private Button hintButton;

    private TangramPieceView selectedPiece;
    private TangramPieceView snappingPiece;
    private Vector2 snapStartPos;
    private Vector2 snapTargetPos;
    private float snapTimer;

    private int hintsRemaining;
    private float hintHideAt = -1f;
    private bool uiBuilt;

    [ContextMenu("Preset: Kolay Uygula")]
    private void ApplyEasyPreset() => ApplyPresetToCustom(TangramDatabase.DifficultyPreset.Kolay);

    [ContextMenu("Preset: Orta-Zor Uygula")]
    private void ApplyMediumHardPreset() => ApplyPresetToCustom(TangramDatabase.DifficultyPreset.OrtaZor);

    [ContextMenu("Preset: Zor Uygula")]
    private void ApplyHardPreset() => ApplyPresetToCustom(TangramDatabase.DifficultyPreset.Zor);

    private void ApplyPresetToCustom(TangramDatabase.DifficultyPreset preset)
    {
        useDatabaseSettings = false;
        difficultyPreset = preset;
        var temp = ScriptableObject.CreateInstance<TangramDatabase>();
        temp.ApplyPreset(preset);
        customSettings = temp.settings;
        DestroyImmediate(temp);
    }

    protected override void Build(string config)
    {
        ResolveData();
        EnsureUi();
        BuildLevel();

        ZeroComms.Instance?.Say("İkiz çekirdek kilitli. Parçaları silüete yerleştir, boşluk bırakma.", force: false);
    }

    private void ResolveData()
    {
        if (database == null) database = TangramDatabase.Instance;
        if (database == null)
        {
            database = ScriptableObject.CreateInstance<TangramDatabase>();
            database.ApplyPreset(difficultyPreset);
            database.PopulateDefaultsIfEmpty();
        }
        else
        {
            database.PopulateDefaultsIfEmpty();
        }

        activeSettings = useDatabaseSettings ? database.settings : customSettings;
        int idx = Mathf.Clamp(shapeIndex, 0, database.shapes.Count - 1);
        activeShape = database.shapes[idx];

        activePlacements.Clear();
        int count = Mathf.Clamp(activeSettings.pieceCount, 5, activeShape.pieces.Count);
        for (int i = 0; i < count; i++) activePlacements.Add(activeShape.pieces[i]);
    }

    private void BuildLevel()
    {
        foreach (TangramPieceView p in pieces)
        {
            if (p != null) Destroy(p.gameObject);
        }
        pieces.Clear();
        selectedPiece = null;
        snappingPiece = null;

        hintsRemaining = activeSettings.hintCount;
        hintHideAt = -1f;
        if (hintGraphic != null) hintGraphic.enabled = false;
        UpdateHintButton();

        // Silüet çokgenleri ve örnekleme noktaları
        silhouettePolys.Clear();
        Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
        Vector2 max = new Vector2(float.MinValue, float.MinValue);

        foreach (var pl in activePlacements)
        {
            Vector2[] poly = TangramDatabase.TransformVertices(pl.kind, pl.position, pl.rotation, pl.flipped);
            silhouettePolys.Add(poly);
            foreach (Vector2 v in poly)
            {
                min = Vector2.Min(min, v);
                max = Vector2.Max(max, v);
            }
        }

        Vector2 silOffset = SilhouetteOriginLogical();
        var displayPolys = new List<Vector2[]>(silhouettePolys.Count);
        foreach (Vector2[] poly in silhouettePolys)
        {
            var shifted = new Vector2[poly.Length];
            for (int i = 0; i < poly.Length; i++) shifted[i] = poly[i] + silOffset;
            displayPolys.Add(shifted);
        }
        silhouetteGraphic.SetPolygons(displayPolys, UnitScale);

        silhouetteSamples.Clear();
        for (int y = 0; y < SampleResolution; y++)
        {
            float py = Mathf.Lerp(min.y + 0.03f, max.y - 0.03f, (y + 0.5f) / SampleResolution);
            for (int x = 0; x < SampleResolution; x++)
            {
                float px = Mathf.Lerp(min.x + 0.03f, max.x - 0.03f, (x + 0.5f) / SampleResolution);
                Vector2 pt = new Vector2(px, py);
                if (IsInsidePolys(silhouettePolys, pt)) silhouetteSamples.Add(pt);
            }
        }

        // Parçaları sağdaki Parça Alanına 3 satırlı (2 + 3 + 2) düzenli ızgarada,
        // tüm ekran oranlarında PlayArea içinde kalacak şekilde karışık açıyla yerleştir.
        int steps = Mathf.Max(1, Mathf.RoundToInt(360f / activeSettings.rotationStep));
        Vector2 trayOrigin = TrayOriginLogical();
        float halfH = playAreaRect.rect.height > 10f ? (playAreaRect.rect.height / UnitScale) * 0.34f : 2.6f;
        Vector2[] traySlots =
        {
            new Vector2(-2.1f,  halfH * 0.85f),
            new Vector2( 2.1f,  halfH * 0.85f),
            new Vector2(-2.4f,  0f),
            new Vector2( 0.0f,  0f),
            new Vector2( 2.4f,  0f),
            new Vector2(-1.9f, -halfH * 0.85f),
            new Vector2( 1.9f, -halfH * 0.85f),
        };

        for (int i = 0; i < activePlacements.Count; i++)
        {
            var pl = activePlacements[i];
            var go = new GameObject($"Piece_{pl.kind}", typeof(RectTransform), typeof(TangramPieceView));
            go.transform.SetParent(playAreaRect, false);
            var view = go.GetComponent<TangramPieceView>();
            view.Init(this, playAreaRect, pl.kind, PieceColors[(int)pl.kind % PieceColors.Length], UnitScale);

            Vector2 slot = i < traySlots.Length ? traySlots[i] : Vector2.zero;
            Vector2 trayPos = trayOrigin + slot + new Vector2(Random.Range(-0.15f, 0.15f), Random.Range(-0.12f, 0.12f));
            float randRot = Random.Range(0, steps) * activeSettings.rotationStep;
            bool randFlip = activeSettings.allowFlip && pl.kind == TangramDatabase.PieceKind.Parallelogram && Random.value > 0.5f;
            view.SetTransformState(trayPos, randRot, randFlip, inTray: true);
            pieces.Add(view);
        }

        if (pieces.Count > 0) SelectPiece(pieces[0]);
        SetStatus($"{activeShape.shapeName} — Silüet %0 dolu", new Color(0.88f, 0.93f, 1f));
    }

    // ---------- Koordinat Dönüşümleri ----------

    private Vector2 SilhouetteOriginLogical()
    {
        float halfW = playAreaRect.rect.width > 10f ? playAreaRect.rect.width * 0.22f / UnitScale : 4.2f;
        return new Vector2(-halfW, 0f);
    }

    private Vector2 TrayOriginLogical()
    {
        float halfW = playAreaRect.rect.width > 10f ? playAreaRect.rect.width * 0.24f / UnitScale : 4.6f;
        return new Vector2(halfW, 0f);
    }

    public Vector2 LogicalToAnchored(Vector2 logical) => logical * UnitScale;
    public Vector2 AnchoredToLogical(Vector2 anchored) => anchored / UnitScale;

    public bool IsInTrayArea(Vector2 logicalPos) => logicalPos.x > 0.4f;

    // ---------- Etkileşim & Kontroller ----------

    public void SelectPiece(TangramPieceView piece)
    {
        if (selectedPiece == piece) return;
        if (selectedPiece != null) selectedPiece.SetSelected(false);
        selectedPiece = piece;
        if (selectedPiece != null) selectedPiece.SetSelected(true);
    }

    public void RotateSelected()
    {
        if (IsSolved || selectedPiece == null) return;
        selectedPiece.RotateBy(activeSettings.rotationStep);
        AudioManager.Play(SfxId.KeyPress, 0.4f, 1.15f);
        EvaluateLive(fromSnap: false);
    }

    public void FlipSelected()
    {
        if (IsSolved || !activeSettings.allowFlip || selectedPiece == null) return;
        if (selectedPiece.Kind != TangramDatabase.PieceKind.Parallelogram)
        {
            SetStatus("Yalnızca paralelkenar çevrilebilir (F).", new Color(0.88f, 0.93f, 1f));
            return;
        }
        selectedPiece.Flip();
        AudioManager.Play(SfxId.KeyPress, 0.4f, 0.95f);
        EvaluateLive(fromSnap: false);
    }

    public void SnapAndEvaluate(TangramPieceView piece)
    {
        if (piece == null) return;
        Vector2 pos = piece.LogicalPosition;

        if (!IsInTrayArea(pos))
        {
            Vector2 silOrigin = SilhouetteOriginLogical();
            Vector2 rel = pos - silOrigin;
            float g = activeSettings.snapGrid;
            rel.x = Mathf.Round(rel.x / g) * g;
            rel.y = Mathf.Round(rel.y / g) * g;

            snappingPiece = piece;
            snapStartPos = pos;
            snapTargetPos = silOrigin + rel;
            snapTimer = 0f;

            piece.TriggerSnapFlash();
            AudioManager.Play(SfxId.HackNode, 0.45f, 1.1f);
        }
        else
        {
            EvaluateLive(fromSnap: true);
        }
    }

    public void ShowHint()
    {
        if (IsSolved || hintsRemaining <= 0) return;

        // Henüz doğru yerinde olmayan ilk parçayı bul.
        TangramDatabase.PiecePlacement? candidate = null;
        foreach (var pl in activePlacements)
        {
            if (!IsPlacementSatisfied(pl))
            {
                candidate = pl;
                break;
            }
        }

        if (!candidate.HasValue)
        {
            SetStatus("Tüm parçalar hedef konumlarına yakın görünüyor.", new Color(0.88f, 0.93f, 1f));
            return;
        }

        hintsRemaining--;
        UpdateHintButton();

        var target = candidate.Value;
        Vector2[] poly = TangramDatabase.TransformVertices(target.kind, target.position + SilhouetteOriginLogical(), target.rotation, target.flipped);
        hintGraphic.SetPolygon(poly, UnitScale, outline: 4f, dashed: true);
        hintGraphic.color = new Color(0.3f, 1f, 0.55f, 0.95f);
        hintGraphic.enabled = true;
        hintHideAt = Time.unscaledTime + activeSettings.hintDuration;

        AudioManager.Play(SfxId.HackLine, 0.55f, 1.2f);
        SetStatus($"İpucu gösteriliyor ({activeSettings.hintDuration:0.#} sn).", new Color(0.55f, 1f, 0.72f));
    }

    public void ResetPuzzle()
    {
        if (IsSolved) return;
        AudioManager.Play(SfxId.KeyPress, 0.5f, 0.85f);
        BuildLevel();
    }

    public void ClosePuzzle()
    {
        if (HackingScreen.Instance != null && HackingScreen.Instance.CanCancel)
        {
            HackingScreen.Instance.Close();
        }
    }

    private void Update()
    {
        if (snappingPiece != null)
        {
            snapTimer += Time.unscaledDeltaTime * 14f;
            float t = Mathf.Clamp01(snapTimer);
            Vector2 p = Vector2.Lerp(snapStartPos, snapTargetPos, Mathf.SmoothStep(0f, 1f, t));
            snappingPiece.SetTransformState(p, snappingPiece.RotationDeg, snappingPiece.IsFlipped, inTray: false);
            if (t >= 1f)
            {
                snappingPiece = null;
                EvaluateLive(fromSnap: true);
            }
        }

        if (hintGraphic != null && hintGraphic.enabled && hintHideAt > 0f && Time.unscaledTime >= hintHideAt)
        {
            hintGraphic.enabled = false;
            hintHideAt = -1f;
        }

        if (IsSolved) return;

        Keyboard k = Keyboard.current;
        if (k != null)
        {
            if (k.rKey.wasPressedThisFrame) RotateSelected();
            if (k.fKey.wasPressedThisFrame) FlipSelected();
        }

        Mouse m = Mouse.current;
        if (m != null)
        {
            float scroll = m.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.1f && selectedPiece != null)
            {
                float dir = scroll > 0f ? 1f : -1f;
                selectedPiece.RotateBy(dir * activeSettings.rotationStep);
                AudioManager.Play(SfxId.KeyPress, 0.3f, 1.15f);
                EvaluateLive(fromSnap: false);
            }
        }
    }

    // ---------- Geometrik Kapsam ve Çakışma Kontrolü ----------

    public void EvaluateLive(bool fromSnap)
    {
        if (IsSolved || silhouetteSamples.Count == 0) return;

        Vector2 silOrigin = SilhouetteOriginLogical();
        var piecePolys = new List<Vector2[]>(pieces.Count);
        var overlapping = new bool[pieces.Count];

        for (int i = 0; i < pieces.Count; i++)
        {
            Vector2[] raw = pieces[i].GetWorldLogicalVertices();
            var rel = new Vector2[raw.Length];
            for (int v = 0; v < raw.Length; v++) rel[v] = raw[v] - silOrigin;
            piecePolys.Add(rel);
        }

        int coveredCount = 0;
        int overlapSamples = 0;
        var hitIndices = new List<int>(4);

        foreach (Vector2 pt in silhouetteSamples)
        {
            hitIndices.Clear();
            for (int i = 0; i < piecePolys.Count; i++)
            {
                if (TangramDatabase.ContainsPoint(piecePolys[i], pt)) hitIndices.Add(i);
            }

            if (hitIndices.Count >= 1) coveredCount++;
            if (hitIndices.Count >= 2)
            {
                overlapSamples++;
                foreach (int idx in hitIndices) overlapping[idx] = true;
            }
        }

        // Silüet dışındaki taşma ve parça-parça çakışma kontrolü
        int placedSamples = 0;
        int outsideSamples = 0;
        for (int i = 0; i < piecePolys.Count; i++)
        {
            if (pieces[i].IsInTray) continue;

            Vector2[] poly = piecePolys[i];
            Vector2 pMin = poly[0], pMax = poly[0];
            for (int v = 1; v < poly.Length; v++)
            {
                pMin = Vector2.Min(pMin, poly[v]);
                pMax = Vector2.Max(pMax, poly[v]);
            }

            const int pGrid = 10;
            for (int y = 0; y < pGrid; y++)
            {
                float py = Mathf.Lerp(pMin.y + 0.04f, pMax.y - 0.04f, (y + 0.5f) / pGrid);
                for (int x = 0; x < pGrid; x++)
                {
                    float px = Mathf.Lerp(pMin.x + 0.04f, pMax.x - 0.04f, (x + 0.5f) / pGrid);
                    Vector2 pt = new Vector2(px, py);
                    if (!TangramDatabase.ContainsPoint(poly, pt)) continue;

                    placedSamples++;
                    if (!IsInsidePolys(silhouettePolys, pt)) outsideSamples++;

                    for (int j = i + 1; j < piecePolys.Count; j++)
                    {
                        if (!pieces[j].IsInTray && TangramDatabase.ContainsPoint(piecePolys[j], pt))
                        {
                            overlapping[i] = true;
                            overlapping[j] = true;
                        }
                    }
                }
            }
        }

        bool anyOverlap = false;
        for (int i = 0; i < pieces.Count; i++)
        {
            pieces[i].SetOverlapping(overlapping[i]);
            if (overlapping[i]) anyOverlap = true;
        }

        float coverageRatio = (float)coveredCount / silhouetteSamples.Count;
        float overlapRatio = (float)overlapSamples / silhouetteSamples.Count;
        float outsideRatio = placedSamples > 0 ? (float)outsideSamples / placedSamples : 1f;
        int pct = Mathf.Clamp(Mathf.RoundToInt(coverageRatio * 100f), 0, 100);

        bool allPlaced = true;
        foreach (TangramPieceView p in pieces)
        {
            if (p.IsInTray) { allPlaced = false; break; }
        }

        if (allPlaced &&
            coverageRatio >= 1f - activeSettings.overlapTolerance &&
            overlapRatio <= activeSettings.overlapTolerance &&
            outsideRatio <= activeSettings.overlapTolerance)
        {
            SetStatus("ÇÖZÜLDÜ! Silüet %100 dolu — Erişim sağlanıyor.", new Color(0.3f, 1f, 0.55f));
            AudioManager.Play(SfxId.HackLine, 0.85f);
            MarkSolved();
            return;
        }

        if (anyOverlap && overlapRatio > activeSettings.overlapTolerance * 0.5f)
        {
            SetStatus($"Çakışma var! Kırmızı kenarlı parçaları ayır. · Silüet %{pct} dolu", new Color(1f, 0.35f, 0.38f));
            if (fromSnap) AudioManager.Play(SfxId.KeyPress, 0.35f, 0.65f);
        }
        else
        {
            SetStatus($"Silüet %{pct} dolu", new Color(0.88f, 0.93f, 1f));
        }
    }

    private bool IsPlacementSatisfied(TangramDatabase.PiecePlacement target)
    {
        Vector2 targetWorld = target.position + SilhouetteOriginLogical();
        foreach (TangramPieceView p in pieces)
        {
            if (p.IsInTray) continue;
            if (!AreCompatibleKinds(p.Kind, target.kind)) continue;
            if (Vector2.Distance(p.LogicalPosition, targetWorld) > activeSettings.positionTolerance) continue;

            float angleDiff = Mathf.Abs(Mathf.DeltaAngle(p.RotationDeg, target.rotation));
            if (p.Kind == TangramDatabase.PieceKind.Square) angleDiff %= 90f;
            if (angleDiff <= activeSettings.rotationTolerance && p.IsFlipped == target.flipped) return true;
        }
        return false;
    }

    private static bool AreCompatibleKinds(TangramDatabase.PieceKind a, TangramDatabase.PieceKind b)
    {
        if (a == b) return true;
        bool aBig = a == TangramDatabase.PieceKind.BigTriangle1 || a == TangramDatabase.PieceKind.BigTriangle2;
        bool bBig = b == TangramDatabase.PieceKind.BigTriangle1 || b == TangramDatabase.PieceKind.BigTriangle2;
        if (aBig && bBig) return true;
        bool aSmall = a == TangramDatabase.PieceKind.SmallTriangle1 || a == TangramDatabase.PieceKind.SmallTriangle2;
        bool bSmall = b == TangramDatabase.PieceKind.SmallTriangle1 || b == TangramDatabase.PieceKind.SmallTriangle2;
        return aSmall && bSmall;
    }

    private static bool IsInsidePolys(List<Vector2[]> polys, Vector2 pt)
    {
        foreach (Vector2[] poly in polys)
        {
            if (TangramDatabase.ContainsPoint(poly, pt)) return true;
        }
        return false;
    }

    // ---------- 3 Bölgeli Taşmayan Arayüz Kurulumu ----------

    private void EnsureUi()
    {
        if (uiBuilt) return;
        uiBuilt = true;

        var selfRt = (RectTransform)transform;
        selfRt.anchorMin = Vector2.zero;
        selfRt.anchorMax = Vector2.one;
        selfRt.offsetMin = Vector2.zero;
        selfRt.offsetMax = Vector2.zero;

        // Ana kart: altyazı bölgesini (ekranın alt %16'sı) asla kapatmaz.
        var cardGo = new GameObject("TangramCard", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
        cardGo.transform.SetParent(selfRt, false);
        rootCard = (RectTransform)cardGo.transform;
        rootCard.anchorMin = new Vector2(0.03f, 0.16f);
        rootCard.anchorMax = new Vector2(0.97f, 0.96f);
        rootCard.offsetMin = Vector2.zero;
        rootCard.offsetMax = Vector2.zero;
        cardGo.GetComponent<Image>().color = new Color(0.04f, 0.05f, 0.09f, 0.94f);

        var cardLayout = cardGo.GetComponent<VerticalLayoutGroup>();
        cardLayout.padding = new RectOffset(32, 32, 32, 32);
        cardLayout.spacing = 24f;
        cardLayout.childControlWidth = true;
        cardLayout.childControlHeight = true;
        cardLayout.childForceExpandWidth = true;
        cardLayout.childForceExpandHeight = false;

        BuildTopBar(rootCard);
        BuildPlayArea(rootCard);
        BuildBottomBar(rootCard);

        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(rootCard);
    }

    private void BuildTopBar(RectTransform parent)
    {
        var topGo = new GameObject("TopBar", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
        topGo.transform.SetParent(parent, false);
        var layout = topGo.GetComponent<VerticalLayoutGroup>();
        layout.spacing = 8f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        titleLabel = CreateTmp(topGo.transform, "Title", "Bölüm 5: NEBULA", 26f, 36f, FontStyles.Bold, new Color(0.78f, 0.86f, 1f));
        var titleLe = titleLabel.gameObject.AddComponent<LayoutElement>();
        titleLe.minHeight = 42f;
        titleLe.preferredHeight = 44f;

        // Sabit yükseklikte durum mesajı kutusu (2 satıra yetecek kadar, kayma yapmaz)
        var statusBg = new GameObject("StatusBar", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        statusBg.transform.SetParent(topGo.transform, false);
        statusBg.GetComponent<Image>().color = new Color(0.07f, 0.09f, 0.15f, 0.9f);
        var statusLe = statusBg.GetComponent<LayoutElement>();
        statusLe.minHeight = 68f;
        statusLe.preferredHeight = 68f;

        statusLabel = CreateTmp(statusBg.transform, "StatusText", "Silüet %0 dolu", 24f, 32f, FontStyles.Normal, new Color(0.88f, 0.93f, 1f));
        var srt = statusLabel.rectTransform;
        srt.anchorMin = Vector2.zero;
        srt.anchorMax = Vector2.one;
        srt.offsetMin = new Vector2(16f, 6f);
        srt.offsetMax = new Vector2(-16f, -6f);
    }

    private void BuildPlayArea(RectTransform parent)
    {
        var areaGo = new GameObject("PlayArea", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(LayoutElement));
        areaGo.transform.SetParent(parent, false);
        playAreaRect = (RectTransform)areaGo.transform;
        var areaImg = areaGo.GetComponent<Image>();
        areaImg.color = new Color(0.03f, 0.04f, 0.07f, 0.85f);
        areaImg.raycastTarget = false;

        var le = areaGo.GetComponent<LayoutElement>();
        le.flexibleHeight = 1f;
        le.flexibleWidth = 1f;
        le.minHeight = 320f;

        // Silüet katmanı
        var silGo = new GameObject("Silhouette", typeof(RectTransform), typeof(TangramPolygonGraphic));
        silGo.transform.SetParent(playAreaRect, false);
        var silRt = (RectTransform)silGo.transform;
        silRt.anchorMin = silRt.anchorMax = new Vector2(0.5f, 0.5f);
        silRt.sizeDelta = Vector2.zero;
        silhouetteGraphic = silGo.GetComponent<TangramPolygonGraphic>();
        silhouetteGraphic.color = new Color(0.16f, 0.19f, 0.29f, 1f);
        silhouetteGraphic.raycastTarget = false;

        // İpucu katmanı (kesikli yeşil çizgi)
        var hintGo = new GameObject("HintOverlay", typeof(RectTransform), typeof(TangramPolygonGraphic));
        hintGo.transform.SetParent(playAreaRect, false);
        var hintRt = (RectTransform)hintGo.transform;
        hintRt.anchorMin = hintRt.anchorMax = new Vector2(0.5f, 0.5f);
        hintRt.sizeDelta = Vector2.zero;
        hintGraphic = hintGo.GetComponent<TangramPolygonGraphic>();
        hintGraphic.raycastTarget = false;
        hintGraphic.enabled = false;
    }

    private void BuildBottomBar(RectTransform parent)
    {
        var bottomGo = new GameObject("BottomBar", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
        bottomGo.transform.SetParent(parent, false);
        var layout = bottomGo.GetComponent<VerticalLayoutGroup>();
        layout.spacing = 12f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        var rowGo = new GameObject("ButtonRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        rowGo.transform.SetParent(bottomGo.transform, false);
        var rowLayout = rowGo.GetComponent<HorizontalLayoutGroup>();
        rowLayout.spacing = 16f;
        rowLayout.childAlignment = TextAnchor.MiddleCenter;
        rowLayout.childControlWidth = true;
        rowLayout.childControlHeight = true;
        rowLayout.childForceExpandWidth = false;
        rowLayout.childForceExpandHeight = false;
        rowGo.GetComponent<LayoutElement>().minHeight = 48f;

        CreateButton(rowGo.transform, "Döndür", RotateSelected);
        CreateButton(rowGo.transform, "Çevir", FlipSelected);
        hintButton = CreateButton(rowGo.transform, "İpucu (3)", ShowHint, out hintButtonLabel);
        CreateButton(rowGo.transform, "Sıfırla", ResetPuzzle);
        CreateButton(rowGo.transform, "Çık", ClosePuzzle);

        var hintText = CreateTmp(
            bottomGo.transform,
            "ControlsHint",
            "Sürükle: Yerleştir  ·  R / Sağ Tık / Tekerlek: Döndür  ·  F: Çevir  ·  ESC: Çık",
            24f, 28f, FontStyles.Normal, new Color(0.68f, 0.76f, 0.9f));
        var hle = hintText.gameObject.AddComponent<LayoutElement>();
        hle.minHeight = 34f;
        hle.preferredHeight = 36f;
    }

    private Button CreateButton(Transform parent, string text, UnityEngine.Events.UnityAction onClick)
    {
        return CreateButton(parent, text, onClick, out _);
    }

    private Button CreateButton(Transform parent, string text, UnityEngine.Events.UnityAction onClick, out TextMeshProUGUI labelOut)
    {
        var go = new GameObject("Btn_" + text, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement), typeof(ContentSizeFitter));
        go.transform.SetParent(parent, false);
        go.GetComponent<Image>().color = new Color(0.14f, 0.18f, 0.28f, 1f);

        var le = go.GetComponent<LayoutElement>();
        le.minWidth = 128f;
        le.minHeight = 46f;

        var fitter = go.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var hlg = go.AddComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(20, 20, 8, 8);
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;

        labelOut = CreateTmp(go.transform, "Label", text, 24f, 28f, FontStyles.Bold, Color.white);
        var btn = go.GetComponent<Button>();
        btn.onClick.AddListener(onClick);
        return btn;
    }

    private static TextMeshProUGUI CreateTmp(Transform parent, string name, string text, float minSize, float maxSize, FontStyles style, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        if (TMP_Settings.defaultFontAsset != null) t.font = TMP_Settings.defaultFontAsset;
        t.text = text;
        t.fontStyle = style;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.overflowMode = TextOverflowModes.Ellipsis;
        t.enableAutoSizing = true;
        t.fontSizeMin = minSize;
        t.fontSizeMax = maxSize;
        t.raycastTarget = false;
        return t;
    }

    private void SetStatus(string message, Color color)
    {
        if (statusLabel == null) return;
        statusLabel.text = message;
        statusLabel.color = color;
    }

    private void UpdateHintButton()
    {
        if (hintButtonLabel != null) hintButtonLabel.text = $"İpucu ({hintsRemaining})";
        if (hintButton != null) hintButton.interactable = hintsRemaining > 0;
    }
}
