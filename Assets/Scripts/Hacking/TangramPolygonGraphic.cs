using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// UGUI üzerinde keskin kenarlı çokgenler, kenarlıklar ve kesikli ipucu çizgileri çizen bileşen.
/// Her çözünürlükte net vektörel görünüm sağlar.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class TangramPolygonGraphic : MaskableGraphic
{
    private readonly List<Vector2[]> polygons = new List<Vector2[]>();
    private float unitScale = 64f;
    private float outlineWidth;
    private bool dashedOutline;

    public void SetPolygon(Vector2[] vertices, float scale, float outline = 0f, bool dashed = false)
    {
        polygons.Clear();
        if (vertices != null && vertices.Length >= 3) polygons.Add(vertices);
        unitScale = scale;
        outlineWidth = outline;
        dashedOutline = dashed;
        SetVerticesDirty();
    }

    public void SetPolygons(List<Vector2[]> polys, float scale, float outline = 0f, bool dashed = false)
    {
        polygons.Clear();
        if (polys != null) polygons.AddRange(polys);
        unitScale = scale;
        outlineWidth = outline;
        dashedOutline = dashed;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Color32 c = color;

        foreach (Vector2[] poly in polygons)
        {
            if (poly == null || poly.Length < 3) continue;

            if (outlineWidth <= 0f)
            {
                int baseIdx = vh.currentVertCount;
                for (int i = 0; i < poly.Length; i++)
                {
                    vh.AddVert(poly[i] * unitScale, c, Vector2.zero);
                }
                for (int i = 1; i < poly.Length - 1; i++)
                {
                    vh.AddTriangle(baseIdx, baseIdx + i, baseIdx + i + 1);
                }
            }
            else
            {
                DrawOutline(vh, poly, c);
            }
        }
    }

    private void DrawOutline(VertexHelper vh, Vector2[] poly, Color32 c)
    {
        for (int i = 0; i < poly.Length; i++)
        {
            Vector2 a = poly[i] * unitScale;
            Vector2 b = poly[(i + 1) % poly.Length] * unitScale;

            if (!dashedOutline)
            {
                AddSegment(vh, a, b, outlineWidth, c);
                continue;
            }

            float len = Vector2.Distance(a, b);
            const float dashLen = 10f;
            const float gapLen = 7f;
            float dist = 0f;
            Vector2 dir = len > 0.001f ? (b - a) / len : Vector2.right;
            while (dist < len)
            {
                float end = Mathf.Min(len, dist + dashLen);
                AddSegment(vh, a + dir * dist, a + dir * end, outlineWidth, c);
                dist += dashLen + gapLen;
            }
        }
    }

    private static void AddSegment(VertexHelper vh, Vector2 a, Vector2 b, float width, Color32 c)
    {
        Vector2 dir = (b - a).normalized;
        Vector2 normal = new Vector2(-dir.y, dir.x) * (width * 0.5f);
        int idx = vh.currentVertCount;
        vh.AddVert(a - normal, c, Vector2.zero);
        vh.AddVert(a + normal, c, Vector2.zero);
        vh.AddVert(b + normal, c, Vector2.zero);
        vh.AddVert(b - normal, c, Vector2.zero);
        vh.AddTriangle(idx, idx + 1, idx + 2);
        vh.AddTriangle(idx, idx + 2, idx + 3);
    }
}
