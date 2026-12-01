using System;
using UnityEngine;

/// <summary>
/// Oyundaki bölümlerin listesi (sıra, ad, sahne). Ana menü, HUD ve "Sonraki bölüm" bunu kullanır.
/// Assets/Resources/LevelDatabase.asset olarak durur; yeni bölüm eklemek için Inspector'dan düzenle.
/// </summary>
[CreateAssetMenu(fileName = "LevelDatabase", menuName = "Zero Trace/Level Database")]
public class LevelDatabase : ScriptableObject
{
    [Serializable]
    public class Level
    {
        [Tooltip("Build Settings'teki sahne adı. Boşsa bölüm henüz yapılmadı (\"Yakında\").")]
        public string sceneName;
        public string displayName;
        [Tooltip("Bölümün renk teması (HUD vurgusu).")]
        public Color accentColor = new Color(0.3f, 1f, 0.5f);
        [Tooltip("Bölüm başında ZERO'nun brifingi. Boşsa brifing gösterilmez.")]
        [TextArea(3, 8)] public string briefing;
        [Tooltip("Bölüm sonunda gösterilen hacker'ın kişisel kaydı.")]
        [TextArea(2, 5)] public string personalLog;
    }

    public Level[] levels = Array.Empty<Level>();

    private static LevelDatabase cached;

    public static LevelDatabase Instance
    {
        get
        {
            if (cached == null) cached = Resources.Load<LevelDatabase>("LevelDatabase");
            return cached;
        }
    }

    public int IndexOfScene(string sceneName)
    {
        for (int i = 0; i < levels.Length; i++)
        {
            if (levels[i].sceneName == sceneName) return i;
        }
        return -1;
    }

    public bool IsPlayable(int index) =>
        index >= 0 && index < levels.Length && !string.IsNullOrEmpty(levels[index].sceneName);
}
