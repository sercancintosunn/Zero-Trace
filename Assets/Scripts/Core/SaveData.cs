using UnityEngine;

/// <summary>Kalıcı ilerleme: açılan bölümler, en iyi süreler ve ayarlar (PlayerPrefs'te tutulur).</summary>
public static class SaveData
{
    private const string UnlockedKey = "zt.unlockedLevel";
    private const string BestTimePrefix = "zt.bestTime.";
    private const string VolumeKey = "zt.volume";
    private const string FullscreenKey = "zt.fullscreen";
    private const string IntroSeenKey = "zt.introSeen";

    /// <summary>Başlangıç sinematiği daha önce izlendi ya da geçildi mi?</summary>
    public static bool IntroSeen
    {
        get => PlayerPrefs.GetInt(IntroSeenKey, 0) == 1;
        set { PlayerPrefs.SetInt(IntroSeenKey, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    /// <summary>Oynanabilir en yüksek bölüm sırası (0 = ilk bölüm).</summary>
    public static int UnlockedLevel
    {
        get => PlayerPrefs.GetInt(UnlockedKey, 0);
        private set => PlayerPrefs.SetInt(UnlockedKey, value);
    }

    public static void MarkCompleted(int levelIndex, float time)
    {
        if (levelIndex < 0) return;

        if (levelIndex + 1 > UnlockedLevel) UnlockedLevel = levelIndex + 1;

        string key = BestTimePrefix + levelIndex;
        float best = PlayerPrefs.GetFloat(key, float.MaxValue);
        if (time < best) PlayerPrefs.SetFloat(key, time);
        PlayerPrefs.Save();
    }

    /// <summary>En iyi süre; hiç bitirilmediyse null.</summary>
    public static float? BestTime(int levelIndex)
    {
        string key = BestTimePrefix + levelIndex;
        return PlayerPrefs.HasKey(key) ? PlayerPrefs.GetFloat(key) : (float?)null;
    }

    public static float Volume
    {
        get => PlayerPrefs.GetFloat(VolumeKey, 1f);
        set { PlayerPrefs.SetFloat(VolumeKey, Mathf.Clamp01(value)); AudioListener.volume = Mathf.Clamp01(value); }
    }

    public static bool Fullscreen
    {
        get => PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) == 1;
        set { PlayerPrefs.SetInt(FullscreenKey, value ? 1 : 0); Screen.fullScreen = value; }
    }

    /// <summary>Kayıtlı ayarları uygular (oyun açılınca bir kez).</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ApplySettings()
    {
        AudioListener.volume = Volume;
    }

    public static string FormatTime(float seconds)
    {
        int minutes = Mathf.FloorToInt(seconds / 60f);
        return $"{minutes:00}:{seconds % 60f:00.0}";
    }
}
