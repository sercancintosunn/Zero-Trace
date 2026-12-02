using System;
using UnityEngine;

/// <summary>Oyundaki ses efektlerinin kimlikleri.</summary>
public enum SfxId
{
    Step, Pickup, DoorOpen, DoorLocked, LockerIn, LockerOut,
    AlertSuspicious, AlertSpotted, DetectTick, Alarm, Caught, Checkpoint,
    HackOpen, HackNode, HackLine, HackSuccess, HackWrong, KeyPress,
    ExtractTick, DataCopied, FragmentRead, MotionTick, UiClick,
    LevelComplete, GameOver,
}

/// <summary>
/// Her ses kimliğine bir ya da daha çok klip ve ses ayarı bağlar.
/// Birden çok klip varsa her çalışta biri rastgele seçilir (ör. adım sesleri).
/// </summary>
[CreateAssetMenu(menuName = "Zero Trace/Sound Bank")]
public class SoundBank : ScriptableObject
{
    [Serializable]
    public class Entry
    {
        public SfxId id;
        public AudioClip[] clips;
        [Range(0f, 1f)] public float volume = 0.8f;
        [Range(0f, 0.5f)] public float pitchJitter = 0.03f;
        [Tooltip("Aynı ses bu süreden sık çalınmaz (ses yığılmasın).")]
        [Min(0f)] public float minInterval = 0.03f;
    }

    public Entry[] entries;

    [Header("Müzik katmanları (aynı uzunlukta, birlikte döner)")]
    public AudioClip musicBase;
    public AudioClip musicTension;
    public AudioClip musicChase;

    public Entry Find(SfxId id)
    {
        if (entries == null) return null;
        foreach (Entry e in entries) if (e != null && e.id == id) return e;
        return null;
    }
}
