using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Varsayılan LiberationSans SDF fontunda eksik olan Türkçe karakterler (Ğ, ğ, İ, ı, Ş, ş) için
/// çalışma zamanında dinamik bir yedek (fallback) TMP fontu ekler.
/// </summary>
public static class TurkishFontFallback
{
    private static TMP_FontAsset fallbackAsset;
    private static Font osFont;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        if (fallbackAsset != null) return;

        osFont = Font.CreateDynamicFontFromOSFont(
            new[] { "Segoe UI", "Arial", "Liberation Sans", "DejaVu Sans", "Noto Sans" },
            36);
        if (osFont == null) return;

        fallbackAsset = TMP_FontAsset.CreateFontAsset(osFont);
        if (fallbackAsset == null) return;

        fallbackAsset.name = "TurkishDynamicFallback SDF";
        Object.DontDestroyOnLoad(osFont);
        Object.DontDestroyOnLoad(fallbackAsset);

        List<TMP_FontAsset> fallbacks = TMP_Settings.fallbackFontAssets;
        if (fallbacks == null)
        {
            fallbacks = new List<TMP_FontAsset>();
            TMP_Settings.fallbackFontAssets = fallbacks;
        }
        if (!fallbacks.Contains(fallbackAsset))
        {
            fallbacks.Add(fallbackAsset);
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        fallbackAsset = null;
        osFont = null;
    }
}
