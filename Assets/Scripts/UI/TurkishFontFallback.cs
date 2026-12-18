using System.Collections.Generic;
using TMPro;
using UnityEngine;


public static class TurkishFontFallback
{
    private const string BundledFontPath = "Fonts/LiberationSans";
    private const string PrewarmChars = "ĞğİıŞşÖöÜüÇçÂâÎîÛû—…»·";

    private static TMP_FontAsset fallbackAsset;
    private static Font runtimeFont;
    private static bool ownsFont;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        if (fallbackAsset != null) return;

        runtimeFont = Resources.Load<Font>(BundledFontPath);
        ownsFont = false;

#if !UNITY_WEBGL || UNITY_EDITOR
        if (runtimeFont == null)
        {
            runtimeFont = Font.CreateDynamicFontFromOSFont(
                new[] { "Segoe UI", "Arial", "Liberation Sans", "DejaVu Sans", "Noto Sans" },
                36);
            ownsFont = runtimeFont != null;
        }
#endif

        if (runtimeFont == null) return;

        fallbackAsset = TMP_FontAsset.CreateFontAsset(runtimeFont);
        if (fallbackAsset == null) return;

        fallbackAsset.name = "TurkishDynamicFallback SDF";
        fallbackAsset.TryAddCharacters(PrewarmChars);

        if (ownsFont) Object.DontDestroyOnLoad(runtimeFont);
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
        runtimeFont = null;
        ownsFont = false;
    }
}
