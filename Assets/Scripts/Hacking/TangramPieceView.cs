using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Sürüklenebilir, döndürülebilir ve (paralelkenar için) çevrilebilir tek bir Tangram parçası.
/// ICanvasRaycastFilter ile yalnızca gerçek çokgen sınırları içindeki tıklamaları yakalar.
/// </summary>
[RequireComponent(typeof(Image))]
public class TangramPieceView : MonoBehaviour,
    IPointerDownHandler, IDragHandler, IPointerUpHandler, ICanvasRaycastFilter
{
    private TangramPuzzle owner;
    private RectTransform rect;
    private RectTransform playAreaRect;
    private TangramPolygonGraphic fillGraphic;
    private TangramPolygonGraphic outlineGraphic;

    private Vector2[] localVertices;
    private Color baseColor;
    private float unitScale;
    private Vector2 dragOffset;
    private bool isDragging;
    private bool isSelected;
    private bool isOverlapping;
    private float flashTimer;

    public TangramDatabase.PieceKind Kind { get; private set; }
    public Vector2 LogicalPosition { get; private set; }
    public float RotationDeg { get; private set; }
    public bool IsFlipped { get; private set; }
    public bool IsInTray { get; private set; }

    public void Init(
        TangramPuzzle puzzle,
        RectTransform playArea,
        TangramDatabase.PieceKind kind,
        Color color,
        float scale)
    {
        owner = puzzle;
        playAreaRect = playArea;
        Kind = kind;
        baseColor = color;
        unitScale = scale;
        rect = (RectTransform)transform;
        rect.sizeDelta = new Vector2(scale * 5f, scale * 5f);

        // GraphicRaycaster'ın parçayı algılayabilmesi için şeffaf bir Graphic (Image) gerekir.
        Image hitTarget = GetComponent<Image>();
        hitTarget.color = new Color(1f, 1f, 1f, 0f);
        hitTarget.raycastTarget = true;

        localVertices = TangramDatabase.GetLocalVertices(kind);

        var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(TangramPolygonGraphic));
        fillGo.transform.SetParent(rect, false);
        var fillRt = (RectTransform)fillGo.transform;
        fillRt.anchorMin = fillRt.anchorMax = new Vector2(0.5f, 0.5f);
        fillRt.sizeDelta = Vector2.zero;
        fillGraphic = fillGo.GetComponent<TangramPolygonGraphic>();
        fillGraphic.raycastTarget = false;

        var outGo = new GameObject("Outline", typeof(RectTransform), typeof(TangramPolygonGraphic));
        outGo.transform.SetParent(rect, false);
        var outRt = (RectTransform)outGo.transform;
        outRt.anchorMin = outRt.anchorMax = new Vector2(0.5f, 0.5f);
        outRt.sizeDelta = Vector2.zero;
        outlineGraphic = outGo.GetComponent<TangramPolygonGraphic>();
        outlineGraphic.raycastTarget = false;

        RefreshGeometry();
        RefreshVisuals();
    }

    public void SetTransformState(Vector2 logicalPos, float rotationDeg, bool flipped, bool inTray)
    {
        LogicalPosition = logicalPos;
        RotationDeg = Mathf.Repeat(rotationDeg, 360f);
        IsFlipped = flipped;
        IsInTray = inTray;
        rect.anchoredPosition = owner.LogicalToAnchored(logicalPos);
        RefreshGeometry();
    }

    public void RotateBy(float deltaDeg)
    {
        RotationDeg = Mathf.Repeat(RotationDeg + deltaDeg, 360f);
        RefreshGeometry();
    }

    public void Flip()
    {
        if (Kind != TangramDatabase.PieceKind.Parallelogram) return;
        IsFlipped = !IsFlipped;
        RefreshGeometry();
    }

    public void SetSelected(bool selected)
    {
        isSelected = selected;
        RefreshVisuals();
    }

    public void SetOverlapping(bool overlapping)
    {
        isOverlapping = overlapping;
        RefreshVisuals();
    }

    public void TriggerSnapFlash()
    {
        flashTimer = 0.22f;
    }

    public Vector2[] GetWorldLogicalVertices()
    {
        return TangramDatabase.TransformVertices(Kind, LogicalPosition, RotationDeg, IsFlipped);
    }

    private void Update()
    {
        if (flashTimer > 0f)
        {
            flashTimer = Mathf.Max(0f, flashTimer - Time.unscaledDeltaTime);
            RefreshVisuals();
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (owner == null || owner.IsSolved) return;

        owner.SelectPiece(this);
        transform.SetAsLastSibling();

        if (eventData.button == PointerEventData.InputButton.Right)
        {
            owner.RotateSelected();
            return;
        }

        if (eventData.button == PointerEventData.InputButton.Left &&
            RectTransformUtility.ScreenPointToLocalPointInRectangle(playAreaRect, eventData.position, eventData.pressEventCamera, out Vector2 local))
        {
            isDragging = true;
            dragOffset = rect.anchoredPosition - local;
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isDragging || owner == null || owner.IsSolved) return;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(playAreaRect, eventData.position, eventData.pressEventCamera, out Vector2 local))
        {
            Vector2 targetAnchored = ClampToPlayArea(local + dragOffset);
            rect.anchoredPosition = targetAnchored;
            LogicalPosition = owner.AnchoredToLogical(targetAnchored);
            IsInTray = owner.IsInTrayArea(LogicalPosition);
            owner.EvaluateLive(fromSnap: false);
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!isDragging || owner == null) return;
        isDragging = false;
        owner.SnapAndEvaluate(this);
    }

    public bool IsRaycastLocationValid(Vector2 sp, Camera eventCamera)
    {
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, sp, eventCamera, out Vector2 local))
            return false;

        Vector2[] transformed = TangramDatabase.TransformVertices(Kind, Vector2.zero, RotationDeg, IsFlipped);
        return TangramDatabase.ContainsPoint(transformed, local / unitScale);
    }

    private Vector2 ClampToPlayArea(Vector2 anchored)
    {
        Rect r = playAreaRect.rect;
        float margin = unitScale * 0.6f;
        anchored.x = Mathf.Clamp(anchored.x, r.xMin + margin, r.xMax - margin);
        anchored.y = Mathf.Clamp(anchored.y, r.yMin + margin, r.yMax - margin);
        return anchored;
    }

    private void RefreshGeometry()
    {
        Vector2[] poly = TangramDatabase.TransformVertices(Kind, Vector2.zero, RotationDeg, IsFlipped);
        fillGraphic.SetPolygon(poly, unitScale);
        outlineGraphic.SetPolygon(poly, unitScale, isOverlapping ? 4f : (isSelected ? 3f : 2f));
    }

    private void RefreshVisuals()
    {
        if (fillGraphic == null || outlineGraphic == null) return;

        float flash = flashTimer > 0f ? flashTimer / 0.22f : 0f;
        fillGraphic.color = Color.Lerp(baseColor, Color.white, flash * 0.45f);

        if (isOverlapping)
        {
            outlineGraphic.color = new Color(1f, 0.25f, 0.28f, 1f);
        }
        else if (isSelected)
        {
            outlineGraphic.color = new Color(0.95f, 1f, 1f, 1f);
        }
        else
        {
            outlineGraphic.color = new Color(0.08f, 0.1f, 0.15f, 0.9f);
        }

        Vector2[] poly = TangramDatabase.TransformVertices(Kind, Vector2.zero, RotationDeg, IsFlipped);
        outlineGraphic.SetPolygon(poly, unitScale, isOverlapping ? 4f : (isSelected ? 3f : 2f));
    }
}
