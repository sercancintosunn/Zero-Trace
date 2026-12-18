using System;
using UnityEngine;

/// <summary>Hack bulmaca türleri. Her bölümün kendi türü var.</summary>
public enum PuzzleType
{
    NodeLink,   // Bölüm 1: renkli düğüm bağlama
    Password,   // Bölüm 2: şifre parçaları
    Binary,     // Bölüm 3: ikili desen
    CodeOrder,  // Bölüm 4: kod satırlarını sıralama
    LogicCircuit, // Bölüm 5 (yedek / eski): mantık devresi
    SignalRoute,  // Bölüm 6: sinyal yolu (final)
    GeminiNodeLink, // Bölüm 5 (önceki yedek): ikiz düğüm matrisi
    Tangram,      // Bölüm 5 (aktif): klasik 7 parçalı tangram
}

/// <summary>
/// Bütün hack bulmacalarının ortak temeli. Terminal bulmacayı bir metin ayarıyla başlatır,
/// bulmaca çözülünce Solved olayını gönderir.
///
/// YENİ BULMACA EKLEMEK (GameUI.prefab'a ve HackingScreen.cs'e dokunmadan):
/// 1. PuzzleType'a tür ekle (yukarıda).
/// 2. Bu sınıftan türeyen bir sınıf yaz; Kind, Title, Instructions özelliklerini doldur.
/// 3. Arayüzünü kodla kur (ör. Build içinde, ilk çağrıda): bileşen, hack panelinde düğüm bağlama
///    bulmacasıyla aynı alanı kaplayan bir RectTransform üstünde oluşturulur; çocuk olarak
///    TextMeshProUGUI, Image, Button ekleyebilirsin.
/// HackingScreen açılışta, panelde bulunmayan her bulmaca sınıfını kendisi oluşturur.
/// </summary>
public abstract class HackingPuzzle : MonoBehaviour
{
    public event Action Solved;

    public bool IsSolved { get; private set; }

    /// <summary>Bu bulmacanın türü (Terminal'deki puzzleType ile eşleşir).</summary>
    public abstract PuzzleType Kind { get; }

    /// <summary>Hack ekranının başlığı, ör. "TERMİNAL // DÜĞÜM BAĞLAMA".</summary>
    public abstract string Title { get; }

    /// <summary>Başlığın altındaki nasıl oynanır yazısı.</summary>
    public abstract string Instructions { get; }

    /// <summary>Kendi tam-panel yerleşimini kuran bulmacalar için true (HackingScreen genel başlıklarını gizler).</summary>
    public virtual bool UsesCustomLayout => false;

    /// <summary>Bulmacayı verilen ayarla sıfırdan kurar.</summary>
    public void Begin(string config)
    {
        IsSolved = false;
        Build(config);
    }

    protected abstract void Build(string config);

    protected void MarkSolved()
    {
        if (IsSolved) return;
        IsSolved = true;
        Solved?.Invoke();
    }
}
