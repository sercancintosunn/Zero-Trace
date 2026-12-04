using System.Collections.Generic;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

/// <summary>
/// Assets/Art/ altına gelen piksel sanatı otomatik ayarlar:
/// 32 piksel = 1 birim, keskin pikseller (Point), sıkıştırma yok.
/// 32 piksel yüksekliğinde ve daha geniş PNG'ler animasyon şeridi sayılır ve 32x32 karelere bölünür.
/// Böylece PixelLab'dan gelen yeni dosyaları elle ayarlamaya gerek kalmaz.
///
/// Palet kuralı: karakterler dışındaki her görsel içe aktarılırken Assets/Art/Palette/zt_palette.png
/// içindeki renklere çekilir (en yakın renk, algısal OKLab uzayında). PNG dosyası değişmez,
/// yalnız Unity'nin kullandığı doku değişir. Palet dosyası değişirse görseller kendiliğinden yeniden işlenir.
/// </summary>
public class ArtImportSettings : AssetPostprocessor
{
    private const int PixelsPerUnit = 32;
    private const int FrameSize = 32;
    public const string PalettePath = "Assets/Art/Palette/zt_palette.png";

    // Sürüm artınca bütün görseller yeniden içe aktarılır.
    public override uint GetVersion() => 2;

    private static bool IsArtPng(string path) =>
        path.EndsWith(".png") &&
        (path.StartsWith("Assets/Art/") || path.StartsWith("Assets/Resources/Art/"));

    private static bool UsesPalette(string path) =>
        IsArtPng(path) &&
        !path.Contains("/Characters/") && !path.StartsWith("Assets/Art/Palette/");

    private void OnPostprocessTexture(Texture2D texture)
    {
        if (!UsesPalette(assetPath)) return;

        context.DependsOnSourceAsset(PalettePath);
        Vector3[] palette = LoadPalette(out Color32[] colors);
        if (palette == null) return;

        var cache = new Dictionary<int, Color32>();
        Color32[] pixels = texture.GetPixels32();
        for (int i = 0; i < pixels.Length; i++)
        {
            Color32 p = pixels[i];
            if (p.a == 0) continue;
            int key = (p.r << 16) | (p.g << 8) | p.b;
            if (!cache.TryGetValue(key, out Color32 mapped))
            {
                mapped = colors[Nearest(palette, OkLab(p))];
                cache[key] = mapped;
            }
            mapped.a = p.a;
            pixels[i] = mapped;
        }
        texture.SetPixels32(pixels);
        texture.Apply(false);
    }

    private static Vector3[] LoadPalette(out Color32[] colors)
    {
        colors = null;
        if (!System.IO.File.Exists(PalettePath)) return null;

        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        tex.LoadImage(System.IO.File.ReadAllBytes(PalettePath));
        var list = new List<Color32>();
        foreach (Color32 c in tex.GetPixels32())
            if (c.a > 0 && !list.Exists(x => x.r == c.r && x.g == c.g && x.b == c.b)) list.Add(c);
        Object.DestroyImmediate(tex);

        colors = list.ToArray();
        var labs = new Vector3[colors.Length];
        for (int i = 0; i < colors.Length; i++) labs[i] = OkLab(colors[i]);
        return labs;
    }

    private static int Nearest(Vector3[] palette, Vector3 lab)
    {
        int best = 0;
        float bestDist = float.MaxValue;
        for (int i = 0; i < palette.Length; i++)
        {
            float d = (palette[i] - lab).sqrMagnitude;
            if (d < bestDist) { bestDist = d; best = i; }
        }
        return best;
    }

    /// <summary>sRGB rengi OKLab'a çevirir: bu uzayda uzaklık, gözün gördüğü farka yakındır.</summary>
    private static Vector3 OkLab(Color32 c)
    {
        float r = ToLinear(c.r), g = ToLinear(c.g), b = ToLinear(c.b);
        float l = Cbrt(0.4122214708f * r + 0.5363325363f * g + 0.0514459929f * b);
        float m = Cbrt(0.2119034982f * r + 0.6806995451f * g + 0.1073969566f * b);
        float s = Cbrt(0.0883024619f * r + 0.2817188376f * g + 0.6299787005f * b);
        return new Vector3(
            0.2104542553f * l + 0.7936177850f * m - 0.0040720468f * s,
            1.9779984951f * l - 2.4285922050f * m + 0.4505937099f * s,
            0.0259040371f * l + 0.7827717662f * m - 0.8086757660f * s);
    }

    private static float ToLinear(byte v)
    {
        float c = v / 255f;
        return c <= 0.04045f ? c / 12.92f : Mathf.Pow((c + 0.055f) / 1.055f, 2.4f);
    }

    private static float Cbrt(float x) => Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), 1f / 3f);

    private static bool IsCinematicArt(string path) =>
        path.StartsWith("Assets/Resources/Cinematic/") &&
        (path.EndsWith(".jpg") || path.EndsWith(".jpeg") || path.EndsWith(".png"));

    private void OnPreprocessTexture()
    {
        if (IsCinematicArt(assetPath))
        {
            var cinImporter = (TextureImporter)assetImporter;
            cinImporter.textureType = TextureImporterType.Default;
            cinImporter.npotScale = TextureImporterNPOTScale.None;
            cinImporter.mipmapEnabled = false;
            cinImporter.wrapMode = TextureWrapMode.Clamp;
            cinImporter.filterMode = FilterMode.Bilinear;
            cinImporter.maxTextureSize = 2048;
            return;
        }

        if (!IsArtPng(assetPath)) return;

        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spritePixelsPerUnit = PixelsPerUnit;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;

        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect; // döşeme (Tiled) için gerekli
        settings.spriteAlignment = (int)SpriteAlignment.Center;
        importer.SetTextureSettings(settings);

        importer.GetSourceTextureWidthAndHeight(out int width, out int height);
        bool isStrip = height == FrameSize && width > FrameSize && width % FrameSize == 0 && assetPath.Contains("/Characters/");
        importer.spriteImportMode = isStrip ? SpriteImportMode.Multiple : SpriteImportMode.Single;
        if (isStrip) SliceStrip(importer, width);
    }

    private static void SliceStrip(TextureImporter importer, int width)
    {
        var factory = new SpriteDataProviderFactories();
        factory.Init();
        ISpriteEditorDataProvider provider = factory.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();

        string baseName = System.IO.Path.GetFileNameWithoutExtension(importer.assetPath);
        var existing = provider.GetSpriteRects();
        var rects = new List<SpriteRect>();
        int frames = width / FrameSize;
        for (int i = 0; i < frames; i++)
        {
            string name = $"{baseName}_{i}";
            SpriteRect rect = System.Array.Find(existing, r => r.name == name) ?? new SpriteRect();
            rect.name = name;
            rect.rect = new Rect(i * FrameSize, 0, FrameSize, FrameSize);
            rect.alignment = SpriteAlignment.Center;
            rect.pivot = new Vector2(0.5f, 0.5f);
            if (rect.spriteID == default) rect.spriteID = GUID.Generate();
            rects.Add(rect);
        }
        provider.SetSpriteRects(rects.ToArray());

        // Sprite adları kalıcı kimliklerle eşleşsin (yeniden içe aktarınca referanslar kopmasın).
        var nameProvider = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
        if (nameProvider != null)
        {
            var pairs = new List<SpriteNameFileIdPair>();
            foreach (SpriteRect r in rects) pairs.Add(new SpriteNameFileIdPair(r.name, r.spriteID));
            nameProvider.SetNameFileIdPairs(pairs);
        }
        provider.Apply();
    }
}
