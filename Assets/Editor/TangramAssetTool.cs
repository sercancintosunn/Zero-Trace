using UnityEditor;
using UnityEngine;

/// <summary>
/// Assets/Resources/TangramDatabase.asset dosyasını oluşturur (yoksa) ve varsayılan
/// GEMINI şekilleri ile Orta-Zor zorluk presetini kaydeder.
/// </summary>
public static class TangramAssetTool
{
    private const string AssetPath = "Assets/Resources/TangramDatabase.asset";

    [MenuItem("Zero Trace/Tangram Veritabanı Oluştur")]
    public static void CreateDatabaseMenu()
    {
        CreateOrUpdate();
        Selection.activeObject = AssetDatabase.LoadAssetAtPath<TangramDatabase>(AssetPath);
    }

    public static void CreateDatabaseBatch()
    {
        CreateOrUpdate();
        Debug.Log("=== TANGRAM DATABASE HAZIR: " + AssetPath + " ===");
    }

    private static void CreateOrUpdate()
    {
        TangramDatabase db = AssetDatabase.LoadAssetAtPath<TangramDatabase>(AssetPath);
        if (db == null)
        {
            db = ScriptableObject.CreateInstance<TangramDatabase>();
            db.ApplyPreset(TangramDatabase.DifficultyPreset.OrtaZor);
            db.PopulateDefaultsIfEmpty();
            AssetDatabase.CreateAsset(db, AssetPath);
        }
        else
        {
            db.PopulateDefaultsIfEmpty();
            EditorUtility.SetDirty(db);
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }
}
