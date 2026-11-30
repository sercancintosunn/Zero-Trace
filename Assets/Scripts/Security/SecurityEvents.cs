using System;
using UnityEngine;

/// <summary>Güvenlik sistemlerinin oyunun geri kalanına duyurduğu olaylar.</summary>
public static class SecurityEvents
{
    /// <summary>Oyuncu yakalandı. Kontrol noktası, muhafızlar ve ileride HUD/müzik bunu dinler.</summary>
    public static event Action PlayerCaught;

    /// <summary>Bir kamera alarm verdi; konum oyuncunun görüldüğü yer. Yakındaki muhafızlar oraya koşar.</summary>
    public static event Action<Vector2> AlarmRaised;

    private static int lastCaughtFrame = -1;

    public static void RaiseAlarm(Vector2 position)
    {
        Debug.Log("ALARM! Oyuncu görüldü: " + position);
        AlarmRaised?.Invoke(position);
    }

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
        AlarmRaised = null;
        lastCaughtFrame = -1;
    }
}
