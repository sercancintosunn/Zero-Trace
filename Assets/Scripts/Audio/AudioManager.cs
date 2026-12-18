using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Oyunun bütün sesini yönetir: efekt havuzu, düğme tıklamaları ve üç katmanlı müzik.
/// Resources/AudioManager prefab'ından oyun başında kendiliğinden oluşur ve sahneler arasında yaşar.
///
/// Müzik: taban katman hep çalar; bir muhafız/kamera şüphelenince gerilim katmanı, kovalama ya da
/// alarm olunca kovalama katmanı açılır. Katmanlar aynı anda başlatılır, böylece hep senkron kalır.
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [SerializeField] private SoundBank bank;
    [SerializeField, Min(1)] private int voices = 14;
    [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.9f;
    [SerializeField, Range(0f, 1f)] private float musicVolume = 0.55f;

    [Header("Müzik katman sesleri")]
    [SerializeField, Range(0f, 1f)] private float baseLevel = 0.7f;
    [SerializeField, Range(0f, 1f)] private float tensionLevel = 0.6f;
    [SerializeField, Range(0f, 1f)] private float chaseLevel = 0.9f;
    [SerializeField, Min(0.1f)] private float layerFadeIn = 2.5f;
    [SerializeField, Min(0.1f)] private float layerFadeOut = 0.6f;
    [Tooltip("Kovalama katmanı fark edilince hemen girsin.")]
    [SerializeField, Min(0.05f)] private float chaseFadeIn = 0.3f;

    [Header("Kalp atışı (kovalayan muhafız yaklaştıkça)")]
    [SerializeField, Min(0.5f)] private float heartbeatFar = 10f;
    [SerializeField, Min(0.1f)] private float heartbeatNear = 2.5f;
    [SerializeField, Range(0f, 1f)] private float heartbeatMaxVolume = 0.85f;
    [SerializeField] private Vector2 heartbeatPitch = new Vector2(0.95f, 1.6f);

    [Header("Konumlu sesler")]
    [SerializeField, Min(0f)] private float fullVolumeDistance = 6f;
    [SerializeField, Min(0.1f)] private float silentDistance = 16f;

    // Serileştirilir: oyun açıkken betik yeniden derlenirse (domain yenilenir) kaynaklar kaybolmasın.
    [SerializeField, HideInInspector] private List<AudioSource> pool = new List<AudioSource>();
    [SerializeField, HideInInspector] private AudioSource musicBaseSrc, musicTensionSrc, musicChaseSrc, alarmSrc, heartbeatSrc;
    private readonly Dictionary<SfxId, float> lastPlayed = new Dictionary<SfxId, float>();
    private bool subscribed;
    private float alarmUntil;
    private float duckStart = -10f;

    [Header("Yakalanınca müzik çekilir")]
    [SerializeField, Range(0f, 1f)] private float duckLevel = 0.12f;
    [SerializeField, Min(0f)] private float duckHold = 1.6f;
    [SerializeField, Min(0.1f)] private float duckRecover = 2.5f;
    private int nextVoice;
    private float tensionVol, chaseVol, baseVol;
    private readonly List<IDetector> detectors = new List<IDetector>();
#if UNITY_WEBGL && !UNITY_EDITOR
    private bool webAudioUnlocked;
#endif

    private static bool cinematicAudioActive;
    private static float cinematicMusicScale = 1f;
    private static float cinematicTensionLevel;

    /// <summary>Giriş sinematiği sırasında taban ve gerilim müzik katmanlarını sahneye göre harmanlar.</summary>
    public static void SetCinematicAudio(bool active, float volumeScale, float tension)
    {
        cinematicAudioActive = active;
        cinematicMusicScale = Mathf.Clamp01(volumeScale);
        cinematicTensionLevel = Mathf.Clamp01(tension);
    }

    /// <summary>0 sakin, 1 şüphe, 2 kovalama/alarm.</summary>
    public int Threat { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance != null) return;
        var prefab = Resources.Load<GameObject>("AudioManager");
        if (prefab == null) { Debug.LogWarning("AudioManager: Resources/AudioManager prefab'ı bulunamadı, ses kapalı."); return; }
        Instantiate(prefab).name = "AudioManager";
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (pool.Count == 0) for (int i = 0; i < voices; i++) pool.Add(NewSource());
        if (musicBaseSrc == null) musicBaseSrc = NewSource(true);
        if (musicTensionSrc == null) musicTensionSrc = NewSource(true);
        if (musicChaseSrc == null) musicChaseSrc = NewSource(true);
        if (alarmSrc == null) alarmSrc = NewSource(true);
        if (heartbeatSrc == null) heartbeatSrc = NewSource(true);
        // Kalp atışı Resources/Audio/heartbeat.wav'dan gelir (Tools/audio/zt_audio.py üretir).
        heartbeatSrc.clip = Resources.Load<AudioClip>("Audio/heartbeat");
        heartbeatSrc.volume = 0f;
#if !UNITY_WEBGL || UNITY_EDITOR
        if (heartbeatSrc.clip != null) heartbeatSrc.Play();
        StartMusic();
#endif
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    // Tekil örnek ve olay abonelikleri OnEnable'da: domain yenilenince statikler sıfırlanır,
    // Awake yeniden çalışmaz ama OnEnable çalışır.
    private void OnEnable()
    {
        if (Instance != null && Instance != this) return;
        Instance = this;
        if (subscribed) return;
        subscribed = true;
        SceneManager.sceneLoaded += OnSceneLoaded;
        SecurityEvents.PlayerCaught += OnCaught;
        SecurityEvents.AlarmRaised += OnAlarm;
    }

    private void OnDisable()
    {
        if (!subscribed) return;
        subscribed = false;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SecurityEvents.PlayerCaught -= OnCaught;
        SecurityEvents.AlarmRaised -= OnAlarm;
    }

    private AudioSource NewSource(bool loop = false)
    {
        var src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.loop = loop;
        src.spatialBlend = 0f;
        src.ignoreListenerPause = false;
        return src;
    }

    // ------------------------------------------------------------ efektler

    /// <summary>Sesi oyuncudan bağımsız (arayüz gibi) çalar.</summary>
    public static void Play(SfxId id, float volume = 1f, float pitch = 1f)
    {
        if (Instance != null) Instance.PlayInternal(id, volume, pitch);
    }

    /// <summary>Resources'tan yüklenmiş özel bir klibi efekt havuzundan çalar.</summary>
    public static void PlayClip(AudioClip clip, float volume = 1f, float pitch = 1f)
    {
        if (Instance == null || clip == null || Instance.pool.Count == 0) return;
        AudioSource src = Instance.pool[Instance.nextVoice];
        Instance.nextVoice = (Instance.nextVoice + 1) % Instance.pool.Count;
        src.clip = clip;
        src.volume = Mathf.Clamp01(volume * Instance.sfxVolume);
        src.pitch = pitch;
        src.Play();
    }

    /// <summary>Sesi dünyadaki bir noktadan çalar: oyuncudan uzaklaştıkça kısılır.</summary>
    public static void PlayAt(SfxId id, Vector2 position, float volume = 1f, float pitch = 1f)
    {
        if (Instance == null) return;
        float distance = Vector2.Distance(position, Instance.ListenerPosition());
        float falloff = 1f - Mathf.InverseLerp(Instance.fullVolumeDistance, Instance.silentDistance, distance);
        if (falloff <= 0.01f) return;
        Instance.PlayInternal(id, volume * falloff, pitch);
    }

    private Vector2 ListenerPosition()
    {
        GameObject player = GameObject.FindWithTag("Player");
        if (player != null) return player.transform.position;
        return Camera.main != null ? (Vector2)Camera.main.transform.position : Vector2.zero;
    }

    private void PlayInternal(SfxId id, float volume, float pitch)
    {
        SoundBank.Entry e = bank != null ? bank.Find(id) : null;
        if (e == null || e.clips == null || e.clips.Length == 0) return;

        float now = Time.unscaledTime;
        if (lastPlayed.TryGetValue(id, out float last) && now - last < e.minInterval) return;
        lastPlayed[id] = now;

        AudioSource src = pool[nextVoice];
        nextVoice = (nextVoice + 1) % pool.Count;
        src.clip = e.clips[Random.Range(0, e.clips.Length)];
        src.volume = Mathf.Clamp01(e.volume * volume * sfxVolume);
        src.pitch = pitch * (1f + Random.Range(-e.pitchJitter, e.pitchJitter));
        src.Play();
    }

    // ------------------------------------------------------------ olaylar

    private void OnCaught()
    {
        Play(SfxId.Caught);
        duckStart = Time.unscaledTime;   // müzik çekilsin, gerilim akoru tek başına duyulsun
        alarmSrc.Stop();
        alarmUntil = 0f;
    }

    /// <summary>Yakalanınca müzik hızla çekilir, bir süre bekler, sonra yavaşça geri gelir.</summary>
    private float DuckFactor()
    {
        float e = Time.unscaledTime - duckStart;
        if (e < 0f || e > duckHold + duckRecover) return 1f;
        if (e < 0.08f) return Mathf.Lerp(1f, duckLevel, e / 0.08f);
        if (e < duckHold) return duckLevel;
        return Mathf.Lerp(duckLevel, 1f, (e - duckHold) / duckRecover);
    }

    private void OnAlarm(Vector2 position)
    {
        SoundBank.Entry e = bank != null ? bank.Find(SfxId.Alarm) : null;
        if (e == null || e.clips == null || e.clips.Length == 0) return;
        alarmUntil = Time.unscaledTime + 3.6f;
        if (!alarmSrc.isPlaying)
        {
            alarmSrc.clip = e.clips[0];
            alarmSrc.volume = e.volume * sfxVolume;
            alarmSrc.Play();
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        alarmSrc.Stop();
        alarmUntil = 0f;
        foreach (Button b in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            b.onClick.RemoveListener(ClickSound);
            b.onClick.AddListener(ClickSound);
        }
        if (GameManager.Instance != null)
        {
            GameManager.Instance.StateChanged -= OnStateChanged;
            GameManager.Instance.StateChanged += OnStateChanged;
        }
        RefreshDetectors();
#if UNITY_WEBGL && !UNITY_EDITOR
        if (webAudioUnlocked && !musicBaseSrc.isPlaying) StartMusic();
#else
        if (!musicBaseSrc.isPlaying) StartMusic();
#endif
    }

    private void ClickSound()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        UnlockWebAudio();
#endif
        Play(SfxId.UiClick, 0.7f);
    }

    private void OnStateChanged(GameManager.GameState state)
    {
        if (state == GameManager.GameState.LevelComplete) Play(SfxId.LevelComplete);
        else if (state == GameManager.GameState.GameOver) Play(SfxId.GameOver);
    }

    private void RefreshDetectors()
    {
        detectors.Clear();
        foreach (MonoBehaviour mb in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            if (mb is IDetector d) detectors.Add(d);
    }

    // ------------------------------------------------------------ müzik

    private void StartMusic()
    {
        if (bank == null || bank.musicBase == null) return;
#if UNITY_WEBGL && !UNITY_EDITOR
        PlayWebLayer(musicBaseSrc, bank.musicBase);
        PlayWebLayer(musicTensionSrc, bank.musicTension);
        PlayWebLayer(musicChaseSrc, bank.musicChase);
#else
        double start = AudioSettings.dspTime + 0.1;
        Schedule(musicBaseSrc, bank.musicBase, start);
        Schedule(musicTensionSrc, bank.musicTension, start);
        Schedule(musicChaseSrc, bank.musicChase, start);
#endif
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    private static void PlayWebLayer(AudioSource src, AudioClip clip)
    {
        if (clip == null) return;
        src.Stop();
        src.clip = clip;
        src.volume = 0f;
        src.Play();
    }

    private void UnlockWebAudio()
    {
        if (webAudioUnlocked) return;
        webAudioUnlocked = true;
        if (heartbeatSrc != null && heartbeatSrc.clip != null && !heartbeatSrc.isPlaying)
            heartbeatSrc.Play();
        StartMusic();
    }
#endif

    private static void Schedule(AudioSource src, AudioClip clip, double start)
    {
        if (clip == null) return;
        src.clip = clip;
        src.volume = 0f;
        src.PlayScheduled(start);
    }

    private void Update()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (!webAudioUnlocked)
        {
            bool interacted =
                (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) ||
                (Mouse.current != null && (Mouse.current.leftButton.wasPressedThisFrame || Mouse.current.rightButton.wasPressedThisFrame)) ||
                (Pointer.current != null && Pointer.current.press.wasPressedThisFrame);
            if (interacted) UnlockWebAudio();
        }
#endif
        if (alarmSrc.isPlaying && Time.unscaledTime > alarmUntil) alarmSrc.Stop();

        float dt = Time.unscaledDeltaTime;
        if (cinematicAudioActive)
        {
            float masterCin = musicVolume * cinematicMusicScale;
            baseVol = Approach(baseVol, masterCin * baseLevel, dt);
            tensionVol = Approach(tensionVol, masterCin * tensionLevel * cinematicTensionLevel, dt);
            chaseVol = Approach(chaseVol, 0f, dt);
            UpdateHeartbeat(false, dt);
            musicBaseSrc.volume = baseVol;
            musicTensionSrc.volume = tensionVol;
            musicChaseSrc.volume = chaseVol;
            return;
        }

        Threat = ComputeThreat();
        GameManager game = GameManager.Instance;
        bool inLevel = game != null;
        bool ended = inLevel && (game.State == GameManager.GameState.LevelComplete || game.State == GameManager.GameState.GameOver || game.State == GameManager.GameState.Ending);
        bool dimmed = inLevel && (game.State == GameManager.GameState.Paused || game.State == GameManager.GameState.Hacking || game.State == GameManager.GameState.Briefing);

        float master = ended ? 0f : musicVolume * (dimmed ? 0.55f : 1f) * (inLevel ? 1f : 0.7f);
        float duck = DuckFactor();
        baseVol = Approach(baseVol, master * baseLevel * (Threat >= 2 ? 0.6f : 1f), dt); // kovalamada taban geri çekilir
        tensionVol = Approach(tensionVol, Threat >= 1 && !dimmed ? master * tensionLevel : 0f, dt);
        float chaseTarget = Threat >= 2 && !dimmed ? master * chaseLevel : 0f;
        chaseVol = chaseTarget > chaseVol ? Mathf.MoveTowards(chaseVol, chaseTarget, dt / chaseFadeIn) : Approach(chaseVol, chaseTarget, dt);
        UpdateHeartbeat(inLevel && !ended && !dimmed, dt);
        musicBaseSrc.volume = baseVol * duck;
        musicTensionSrc.volume = tensionVol * duck;
        musicChaseSrc.volume = chaseVol * duck;
    }

    /// <summary>Seni kovalayan en yakın muhafız yaklaştıkça kalp atışı yükselir ve hızlanır.</summary>
    private void UpdateHeartbeat(bool active, float dt)
    {
        if (heartbeatSrc == null || heartbeatSrc.clip == null) return;
        float closeness = 0f;
        if (active)
        {
            Vector2 listener = ListenerPosition();
            foreach (GuardAI guard in GuardAI.Active)
            {
                if (guard == null || !guard.IsAlerted) continue;
                float d = Vector2.Distance(guard.transform.position, listener);
                closeness = Mathf.Max(closeness, Mathf.InverseLerp(heartbeatFar, heartbeatNear, d));
            }
        }
        float target = closeness * heartbeatMaxVolume * sfxVolume * DuckFactor();
        heartbeatSrc.volume = Mathf.MoveTowards(heartbeatSrc.volume, target, dt * (target > heartbeatSrc.volume ? 2.5f : 1.2f));
        heartbeatSrc.pitch = Mathf.Lerp(heartbeatPitch.x, heartbeatPitch.y, closeness);
    }

    private float Approach(float current, float target, float dt)
    {
        float speed = target > current ? 1f / layerFadeIn : 1f / layerFadeOut;
        return Mathf.MoveTowards(current, target, speed * dt);
    }

    private int ComputeThreat()
    {
        if (GameManager.Instance == null) return 0;
        if (Time.unscaledTime < alarmUntil) return 2;
        int threat = 0;
        for (int i = detectors.Count - 1; i >= 0; i--)
        {
            IDetector d = detectors[i];
            if (d == null || (d is Object o && o == null)) { detectors.RemoveAt(i); continue; }
            if (d.IsAlerted) return 2;
            if (d.IsSearching || d.Detection > 0.15f) threat = 1;
        }
        return threat;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
        cinematicAudioActive = false;
        cinematicMusicScale = 1f;
        cinematicTensionLevel = 0f;
    }
}
