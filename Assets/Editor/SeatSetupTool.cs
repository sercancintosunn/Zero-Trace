using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Tüm sahnelerdeki koltuk ve kanepe nesnelerine Seat bileşeni, etkileşim trigger collider'ı ve
/// InteractableHighlight ekler; Player.prefab üzerinde PlayerSitting bileşenini güvenceye alır.
/// </summary>
public static class SeatSetupTool
{
    private const string ScenesFolder = "Assets/Scenes";
    private const string PlayerPrefabPath = "Assets/PreFabs/Player.prefab";
    private const float TriggerPadding = 0.55f;

    private static readonly string[] SeatKeywords =
    {
        "chair", "sofa", "koltuk", "seat", "couch", "sandalye", "stool", "bench", "armchair"
    };

    private static readonly string[] ExcludedKeywords =
    {
        "fallen"
    };

    [MenuItem("Zero Trace/Tüm Sahnelerdeki Koltuklara Seat Ekle")]
    public static void ApplyToAllScenesMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        string activeScenePath = SceneManager.GetActiveScene().path;
        string report = ApplyToAllScenesInternal();

        if (!string.IsNullOrEmpty(activeScenePath) && File.Exists(activeScenePath))
        {
            EditorSceneManager.OpenScene(activeScenePath, OpenSceneMode.Single);
        }

        EditorUtility.DisplayDialog("Seat Kurulum Raporu", report, "Tamam");
    }

    /// <summary>Unity batchmode için giriş noktası (-executeMethod SeatSetupTool.ApplyToAllScenesBatch).</summary>
    public static void ApplyToAllScenesBatch()
    {
        string report = ApplyToAllScenesInternal();
        Debug.Log("=== SEAT KURULUM RAPORU ===\n" + report);
    }

    private static string ApplyToAllScenesInternal()
    {
        var sb = new StringBuilder();
        bool playerUpdated = EnsurePlayerSittingOnPrefab();
        sb.AppendLine($"Player.prefab PlayerSitting: {(playerUpdated ? "eklendi" : "zaten mevcut")}");

        string[] guids = AssetDatabase.FindAssets("t:Scene", new[] { ScenesFolder });
        var scenePaths = new List<string>();
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!string.IsNullOrEmpty(path)) scenePaths.Add(path);
        }
        scenePaths.Sort(StringComparer.OrdinalIgnoreCase);

        int totalModifiedSeats = 0;
        foreach (string scenePath in scenePaths)
        {
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            int foundCount = 0;
            int modifiedCount = 0;

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (SpriteRenderer sr in root.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (!IsSeatCandidate(sr.gameObject)) continue;
                    foundCount++;
                    if (ConfigureSeatObject(sr.gameObject, sr)) modifiedCount++;
                }
            }

            if (foundCount == 0)
            {
                sb.AppendLine($"- {Path.GetFileName(scenePath)}: koltuk yok, atlandı.");
                continue;
            }

            if (modifiedCount > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            totalModifiedSeats += modifiedCount;
            sb.AppendLine($"- {Path.GetFileName(scenePath)}: {foundCount} koltuk bulundu ({modifiedCount} güncellendi).");
        }

        AssetDatabase.SaveAssets();
        sb.AppendLine($"Toplam güncellenen koltuk: {totalModifiedSeats}");
        return sb.ToString();
    }

    private static bool EnsurePlayerSittingOnPrefab()
    {
        if (!File.Exists(PlayerPrefabPath)) return false;

        GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
        bool added = false;
        try
        {
            if (root.GetComponent<PlayerSitting>() == null)
            {
                root.AddComponent<PlayerSitting>();
                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
                added = true;
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        return added;
    }

    private static bool IsSeatCandidate(GameObject go)
    {
        string lower = go.name.ToLowerInvariant();
        foreach (string excluded in ExcludedKeywords)
        {
            if (lower.Contains(excluded)) return false;
        }
        foreach (string kw in SeatKeywords)
        {
            if (lower.Contains(kw)) return true;
        }
        return false;
    }

    private static bool ConfigureSeatObject(GameObject go, SpriteRenderer sr)
    {
        bool changed = false;

        if (go.GetComponent<Seat>() == null)
        {
            go.AddComponent<Seat>();
            changed = true;
        }

        if (go.GetComponent<InteractableHighlight>() == null)
        {
            go.AddComponent<InteractableHighlight>();
            changed = true;
        }

        // PlayerInteraction etkileşimi için aynı GameObject üzerinde isTrigger = true bir Collider2D gerekir.
        bool hasTrigger = false;
        foreach (Collider2D col in go.GetComponents<Collider2D>())
        {
            if (col.isTrigger)
            {
                hasTrigger = true;
                break;
            }
        }

        if (!hasTrigger)
        {
            BoxCollider2D trigger = go.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            Vector2 baseSize = sr != null && sr.sprite != null ? sr.sprite.bounds.size : Vector2.one;
            trigger.size = new Vector2(
                Mathf.Max(1.1f, baseSize.x + TriggerPadding),
                Mathf.Max(1.1f, baseSize.y + TriggerPadding));
            changed = true;
        }

        return changed;
    }
}
