using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Bölüm 5 (GEMINI) Tangram bulmacası için ScriptableObject veri tabanı.
/// Zorluk presetleri, tolerans ayarları ve hedef silüet şekilleri Inspector'dan düzenlenebilir.
/// </summary>
[CreateAssetMenu(fileName = "TangramDatabase", menuName = "Zero Trace/Tangram Database")]
public class TangramDatabase : ScriptableObject
{
    public enum PieceKind
    {
        BigTriangle1,
        BigTriangle2,
        MediumTriangle,
        SmallTriangle1,
        SmallTriangle2,
        Square,
        Parallelogram
    }

    public enum DifficultyPreset
    {
        Kolay,
        OrtaZor,
        Zor
    }

    [Serializable]
    public struct PiecePlacement
    {
        public PieceKind kind;
        [Tooltip("Silüet merkezine göre 0.5 birimlik koordinat.")]
        public Vector2 position;
        [Tooltip("Derece cinsinden döndürme (saat yönünün tersi).")]
        public float rotation;
        [Tooltip("Yalnızca paralelkenar için yatay çevirme.")]
        public bool flipped;
    }

    [Serializable]
    public class TangramShapeDefinition
    {
        public string shapeName = "NEBULA // İkiz Çekirdek";
        [Tooltip("Hedef şekli oluşturan parça yerleşimleri (silüet bu parçaların birleşimidir).")]
        public List<PiecePlacement> pieces = new List<PiecePlacement>();
    }

    [Serializable]
    public class DifficultySettings
    {
        [Range(5, 7)] public int pieceCount = 7;
        [Min(15f)] public float rotationStep = 45f;
        [Min(0.1f)] public float snapGrid = 0.5f;
        [Min(0.05f)] public float positionTolerance = 0.25f;
        [Min(1f)] public float rotationTolerance = 10f;
        [Range(0.005f, 0.1f)] public float overlapTolerance = 0.015f;
        [Min(0)] public int hintCount = 3;
        [Min(0.5f)] public float hintDuration = 3f;
        public bool allowFlip = true;
    }

    [Header("Zorluk Ayarları (Varsayılan: Orta-Zor)")]
    public DifficultyPreset activePreset = DifficultyPreset.OrtaZor;
    public DifficultySettings settings = new DifficultySettings();

    [Header("Hedef Şekiller (GEMINI İkiz/Simetri Temalı)")]
    public List<TangramShapeDefinition> shapes = new List<TangramShapeDefinition>();

    private static TangramDatabase cached;

    public static TangramDatabase Instance
    {
        get
        {
            if (cached == null) cached = Resources.Load<TangramDatabase>("TangramDatabase");
            return cached;
        }
    }

    /// <summary>Seçili zorluk presetini settings alanına uygular.</summary>
    public void ApplyPreset(DifficultyPreset preset)
    {
        activePreset = preset;
        switch (preset)
        {
            case DifficultyPreset.Kolay:
                settings.pieceCount = 5;
                settings.rotationStep = 90f;
                settings.snapGrid = 0.5f;
                settings.positionTolerance = 0.45f;
                settings.rotationTolerance = 18f;
                settings.overlapTolerance = 0.04f;
                settings.hintCount = 5;
                settings.hintDuration = 3f;
                settings.allowFlip = true;
                break;
            case DifficultyPreset.Zor:
                settings.pieceCount = 7;
                settings.rotationStep = 45f;
                settings.snapGrid = 0.25f;
                settings.positionTolerance = 0.15f;
                settings.rotationTolerance = 5f;
                settings.overlapTolerance = 0.01f;
                settings.hintCount = 1;
                settings.hintDuration = 2.5f;
                settings.allowFlip = true;
                break;
            default: // OrtaZor
                settings.pieceCount = 7;
                settings.rotationStep = 45f;
                settings.snapGrid = 0.5f;
                settings.positionTolerance = 0.25f;
                settings.rotationTolerance = 10f;
                settings.overlapTolerance = 0.015f;
                settings.hintCount = 3;
                settings.hintDuration = 3f;
                settings.allowFlip = true;
                break;
        }
    }

    /// <summary>Varsayılan GEMINI şekillerini ve Orta-Zor presetini oluşturur (asset boşsa).</summary>
    public void PopulateDefaultsIfEmpty()
    {
        if (shapes != null && shapes.Count > 0) return;

        shapes = new List<TangramShapeDefinition>
        {
            new TangramShapeDefinition
            {
                shapeName = "NEBULA // İkiz Çekirdek",
                pieces = new List<PiecePlacement>
                {
                    // Alt büyük üçgen: (-2,-2), (2,-2), (0,0)
                    new PiecePlacement { kind = PieceKind.BigTriangle1, position = new Vector2(0f, -1f), rotation = 0f },
                    // Sol büyük üçgen: (-2,-2), (-2,2), (0,0)
                    new PiecePlacement { kind = PieceKind.BigTriangle2, position = new Vector2(-1f, 0f), rotation = 270f },
                    // Üst sağ orta üçgen: (2,2), (0,2), (2,0)
                    new PiecePlacement { kind = PieceKind.MediumTriangle, position = new Vector2(1.5f, 1.5f), rotation = 180f },
                    // Merkez küçük üçgen: (-1,1), (1,1), (0,0)
                    new PiecePlacement { kind = PieceKind.SmallTriangle1, position = new Vector2(0f, 0.5f), rotation = 180f },
                    // Sağ alt küçük üçgen: (2,-2), (2,0), (1,-1)
                    new PiecePlacement { kind = PieceKind.SmallTriangle2, position = new Vector2(1.5f, -1f), rotation = 90f },
                    // Sağ orta kare: (0,0), (1,1), (2,0), (1,-1)
                    new PiecePlacement { kind = PieceKind.Square, position = new Vector2(1f, 0f), rotation = 45f },
                    // Sol üst paralelkenar: (-2,2), (0,2), (1,1), (-1,1)
                    new PiecePlacement { kind = PieceKind.Parallelogram, position = new Vector2(-0.5f, 1.5f), rotation = 0f, flipped = true },
                }
            },
            new TangramShapeDefinition
            {
                shapeName = "NEBULA // İkiz Kule",
                pieces = new List<PiecePlacement>
                {
                    new PiecePlacement { kind = PieceKind.BigTriangle1, position = new Vector2(0f, -1f), rotation = 0f },
                    new PiecePlacement { kind = PieceKind.BigTriangle2, position = new Vector2(-1f, 0f), rotation = 270f },
                    new PiecePlacement { kind = PieceKind.MediumTriangle, position = new Vector2(0.5f, 2.5f), rotation = 0f },
                    new PiecePlacement { kind = PieceKind.SmallTriangle1, position = new Vector2(0f, 0.5f), rotation = 180f },
                    new PiecePlacement { kind = PieceKind.SmallTriangle2, position = new Vector2(1.5f, -1f), rotation = 90f },
                    new PiecePlacement { kind = PieceKind.Square, position = new Vector2(1f, 0f), rotation = 45f },
                    new PiecePlacement { kind = PieceKind.Parallelogram, position = new Vector2(-0.5f, 1.5f), rotation = 0f, flipped = true },
                }
            }
        };
    }

    /// <summary>
    /// Bir tangram parçasının yerel (merkezi ortalama noktasında) çokgen köşelerini döndürür.
    /// Tüm parçalar 4x4 birimlik klasik tangram karesi ölçeğindedir.
    /// </summary>
    public static Vector2[] GetLocalVertices(PieceKind kind)
    {
        switch (kind)
        {
            case PieceKind.BigTriangle1:
            case PieceKind.BigTriangle2:
                // Taban = 4, yükseklik = 2 (dik açı üstte, hipotenüs altta)
                return new[]
                {
                    new Vector2(-2f, -1f),
                    new Vector2(2f, -1f),
                    new Vector2(0f, 1f)
                };
            case PieceKind.MediumTriangle:
                // Dik kenarlar = 2, dik açı (-0.5, -0.5)
                return new[]
                {
                    new Vector2(-0.5f, -0.5f),
                    new Vector2(1.5f, -0.5f),
                    new Vector2(-0.5f, 1.5f)
                };
            case PieceKind.SmallTriangle1:
            case PieceKind.SmallTriangle2:
                // Taban = 2, yükseklik = 1
                return new[]
                {
                    new Vector2(-1f, -0.5f),
                    new Vector2(1f, -0.5f),
                    new Vector2(0f, 0.5f)
                };
            case PieceKind.Square:
                // Kenar = sqrt(2), 0°'de eksene paralel
                float h = Mathf.Sqrt(2f) * 0.5f;
                return new[]
                {
                    new Vector2(-h, -h),
                    new Vector2(h, -h),
                    new Vector2(h, h),
                    new Vector2(-h, h)
                };
            case PieceKind.Parallelogram:
                // Taban = 2, yükseklik = 1
                return new[]
                {
                    new Vector2(-1.5f, -0.5f),
                    new Vector2(0.5f, -0.5f),
                    new Vector2(1.5f, 0.5f),
                    new Vector2(-0.5f, 0.5f)
                };
            default:
                return Array.Empty<Vector2>();
        }
    }

    /// <summary>Verilen konum, açı ve çevirme ile parçanın dünya/oyun-alanı köşelerini hesaplar.</summary>
    public static Vector2[] TransformVertices(PieceKind kind, Vector2 position, float rotationDeg, bool flipped)
    {
        Vector2[] local = GetLocalVertices(kind);
        Vector2[] result = new Vector2[local.Length];
        float rad = rotationDeg * Mathf.Deg2Rad;
        float cos = Mathf.Cos(rad);
        float sin = Mathf.Sin(rad);

        for (int i = 0; i < local.Length; i++)
        {
            Vector2 p = local[i];
            if (flipped) p.x = -p.x;
            int outIdx = flipped ? (local.Length - 1 - i) : i;
            result[outIdx] = new Vector2(p.x * cos - p.y * sin, p.x * sin + p.y * cos) + position;
        }
        return result;
    }

    /// <summary>Noktanın çokgen içinde olup olmadığını kontrol eder (konveks üçgen/dörtgenler için).</summary>
    public static bool ContainsPoint(Vector2[] poly, Vector2 point)
    {
        if (poly == null || poly.Length < 3) return false;
        bool inside = false;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
        {
            Vector2 a = poly[i];
            Vector2 b = poly[j];
            if ((a.y > point.y) != (b.y > point.y) &&
                point.x < (b.x - a.x) * (point.y - a.y) / (b.y - a.y + 1e-6f) + a.x)
            {
                inside = !inside;
            }
        }
        return inside;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetCache() => cached = null;
}
