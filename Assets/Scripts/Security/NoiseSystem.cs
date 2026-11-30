using System;
using UnityEngine;

/// <summary>Ses olayları: oyuncunun adımları (ileride kapı, alarm gibi sesler de).</summary>
public static class NoiseSystem
{
    /// <summary>(konum, duyulma yarıçapı)</summary>
    public static event Action<Vector2, float> NoiseMade;

    public static void Emit(Vector2 position, float radius) => NoiseMade?.Invoke(position, radius);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => NoiseMade = null;
}
