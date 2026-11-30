using System;
using UnityEngine;

/// <summary>Güvenlik sistemlerinin oyunun geri kalanına duyurduğu olaylar.</summary>
public static class SecurityEvents
{
    /// <summary>Oyuncu yakalandı. Kontrol noktası, muhafızlar ve ileride HUD/müzik bunu dinler.</summary>
    public static event Action PlayerCaught;

    private static int lastCaughtFrame = -1;

    public static void RaisePlayerCaught()
    {
        // Aynı karede iki muhafız yakalarsa olay bir kez gitsin.
        if (Time.frameCount == lastCaughtFrame) return;
        lastCaughtFrame = Time.frameCount;
        PlayerCaught?.Invoke();
    }

    // Projede "Reload Domain" kapalı: static olaylar oyun oturumları arasında elle sıfırlanmalı.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        PlayerCaught = null;
        lastCaughtFrame = -1;
    }
}
