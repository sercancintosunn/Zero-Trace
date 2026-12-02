using System.Collections.Generic;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

/// <summary>
/// Assets/Art/ altına gelen piksel sanatı otomatik ayarlar:
/// 32 piksel = 1 birim, keskin pikseller (Point), sıkıştırma yok.
/// 32 piksel yüksekliğinde ve daha geniş PNG'ler animasyon şeridi sayılır ve 32x32 karelere bölünür.
/// Böylece PixelLab'dan gelen yeni dosyaları elle ayarlamaya gerek kalmaz.
/// </summary>
public class ArtImportSettings : AssetPostprocessor
{
    private const int PixelsPerUnit = 32;
    private const int FrameSize = 32;

    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Art/") || !assetPath.EndsWith(".png")) return;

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
