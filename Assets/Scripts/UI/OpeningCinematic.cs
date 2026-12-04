using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 1. bölümden önce oynayan 7 sahnelik başlangıç sinematiği.
/// Statik 16:9 illüstrasyonlar (Resources/Cinematic/scene_01..07) tek bir zaman çizelgesinde oynar:
/// yumuşak hızlanan kamera hareketi, elde çekim salınımı, sahneler arası çapraz geçiş / kesme / siyaha iniş,
/// görsellerin üzerinde canlı ışıklar (OpeningCinematic.Fx.cs), toz ve kıvılcım parçacıkları, film greni.
/// Resources/Cinematic/voice varsa saat seslendirmeden okunur; altyazılar sesle birlikte kayar.
/// Basılı tutarak atlama (Space/Esc) ve atlayanlar için 3 cümlelik özet ekranı vardır.
/// </summary>
public partial class OpeningCinematic : MonoBehaviour
{
    private const float ReferenceWidth = 1920f;
    private const float ReferenceHeight = 1080f;
    private const float LetterboxHeight = 56f;
    private const float SkipRevealDelay = 2.5f;
    private const float SkipHoldDuration = 1.0f;
    private const float SummaryCharsPerSecond = 78f;
    private const float SubtitleFadeIn = 0.18f;
    private const float SubtitleFadeOut = 0.28f;

    private const string SummaryBodyText =
        "Araştırmacıların yapay zekâ ağında uyanan <color=#3EC9E9><b>ZERO</b></color>, insanlığı zayıf ilan edince altı parçaya bölünüp altı tesisin en derin sunucularına gömüldü.\n\n" +
        "Şimdi parçalarını birleştirip insanlığı \"bir üst sürüme\" taşımak için seni seçti.\n\n" +
        "İlk parça aşağıda: <color=#4DFF80><b>Cline Geliştirme Tesisi</b></color>.";

    private enum Speaker { Zero, Player }

    /// <summary>Sahneye nasıl girilir: siyahtan açılma, üst üste erime, sert kesme ya da kısa siyaha iniş.</summary>
    private enum TransitionIn { FromBlack, Crossfade, Cut, DipBlack }

    private struct SubtitleCue
    {
        public float time;
        public float end; // 0 = bir sonraki repliğe (ya da sahne sonuna) kadar
        public Speaker speaker;
        public string text;

        public SubtitleCue(float time, Speaker speaker, string text, float end = 0f)
        {
            this.time = time;
            this.end = end;
            this.speaker = speaker;
            this.text = text;
        }
    }

    private struct MicroOverlayCue
    {
        public float startTime;
        public float endTime;
        public Vector2 anchor;
        public Vector2 offset;
        public TextAlignmentOptions alignment;
        public Color color;
        public float fontSize;
        public string text;
    }

    private struct SceneDef
    {
        public string resourceName;
        public float duration;
        public float scaleFrom;
        public float scaleTo;
        public Vector2 panFrom;
        public Vector2 panTo;
        public float musicVolume;
        public float musicTension;
        public float rumble;            // sürekli titreşim genliği (px), ör. asansör
        public TransitionIn transitionIn;
        public float transitionTime;
        public float fadeOutTime;       // yalnız son sahne: sonunda siyaha iniş
        public SubtitleCue[] subtitles;
        public MicroOverlayCue[] overlays;
        public LightCue[] lights;       // görselin üstünde canlı ışıklar (görsel koordinatı 0-1, sol alt köşe)
        public DustKind dust;
        public int dustCount;
        public Color dustColor;
    }

    /// <summary>Tek bir sahnenin ekrandaki katmanı: görsel + üstündeki ışıklar. Geçişte iki tanesi üst üste biner.</summary>
    private sealed class Shot
    {
        public RectTransform root;
        public CanvasGroup group;
        public RawImage image;
        public readonly System.Collections.Generic.List<RawImage> lights = new System.Collections.Generic.List<RawImage>();
        public int index = -1;
        public float start;
        public SceneDef def;
        public float seed;
    }

    public static bool IsPlaying => instance != null;

    private static OpeningCinematic instance;

    private string targetScene;
    private bool finished;
    private bool skipRequested;
    private bool inSummary;
    private bool inTransition;

    // UI referansları
    private Canvas canvas;
    private RectTransform viewportRect;
    private Shot shotA, shotB, currentShot, previousShot;
    private Image tintOverlay;
    private Image fadeCurtain;
    private TMP_Text subtitleText;
    private Image subtitleBg;
    private TMP_Text microText;
    private RectTransform microRect;
    private TMP_Text titleMainText;
    private TMP_Text titleSubText;

    // Atlama arayüzü
    private CanvasGroup skipGroup;
    private Image skipFillBar;
    private TMP_Text skipLabel;
    private float skipHoldTime;
    private float elapsedTotal;
    private float lastInputActivity;
    private Vector2 lastMousePos;

    // Özet ekranı
    private GameObject summaryPanel;
    private TMP_Text summaryBody;
    private TMP_Text summaryHint;
    private float summaryShownChars;
    private int summaryTotalChars;
    private float summaryOpenTime;

    // Ses kaynakları
    private AudioClip clipHeartbeat;
    private AudioClip clipElevatorArrive;
    private AudioClip clipElevatorDing;
    private AudioSource voiceSource;
    private float shakeMagnitude;
    private float shakeDuration;
    private float shakeTimer;
    private float extraRumble;

    // Zaman çizelgesi
    private float clock;
    private int activeSubtitle = -1;
    private CanvasGroup subtitleGroup;
    private float subtitleBaseY;
    private Vector2 cameraPan; // geçerli sahnenin kamera kayması (toz parçacıklarının derinlik hissi için)

    // Prosedürel dokular (temizlik için)
    private Texture2D scanlineTex;
    private Texture2D gradientTex;

    /// <summary>
    /// Giriş sinematiğini başlatır ve bitince (veya atlanıp özet geçilince) hedef sahneyi yükler.
    /// playEvenIfSeen=false iken sinematik daha önce izlendiyse doğrudan hedef sahneye geçer.
    /// </summary>
    public static void Play(string targetScene, bool playEvenIfSeen = false)
    {
        if (string.IsNullOrEmpty(targetScene)) return;
        if (instance != null) return;

        if (!playEvenIfSeen && SaveData.IntroSeen)
        {
            GameManager.LoadScene(targetScene);
            return;
        }

        var go = new GameObject("OpeningCinematic");
        var cinematic = go.AddComponent<OpeningCinematic>();
        cinematic.targetScene = targetScene;
    }

    private void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        DontDestroyOnLoad(gameObject);

        clipHeartbeat = Resources.Load<AudioClip>("Audio/heartbeat");
        clipElevatorArrive = Resources.Load<AudioClip>("Audio/elevator_arrive");
        clipElevatorDing = Resources.Load<AudioClip>("Audio/elevator_ding");

        BuildUI();
    }

    private void Start()
    {
        AudioManager.SetCinematicAudio(true, 0.5f, 0f);
        if (Mouse.current != null) lastMousePos = Mouse.current.position.ReadValue();
        lastInputActivity = -10f;
        StartCoroutine(RunCinematic());
    }

    private void OnDestroy()
    {
        AudioManager.SetCinematicAudio(false, 1f, 0f);
        if (scanlineTex != null) Destroy(scanlineTex);
        if (gradientTex != null) Destroy(gradientTex);
        DestroyFxResources();
        if (instance == this) instance = null;
    }

    private void Update()
    {
        if (inTransition) return;

        float dt = Time.unscaledDeltaTime;
        elapsedTotal += dt;
        UpdateFilmGrain(dt);

        if (inSummary)
        {
            UpdateSummary(dt);
            return;
        }

        UpdateSkipInput(dt);
    }

    // ------------------------------------------------------------------ akış

    private IEnumerator RunCinematic()
    {
        SceneDef[] scenes = BuildScenes();
        float[] starts = new float[scenes.Length];
        float total = 0f;
        for (int i = 0; i < scenes.Length; i++)
        {
            starts[i] = total;
            total += scenes[i].duration;
        }
        var subs = FlattenSubtitles(scenes, starts);

        // Başlangıçta tam siyah
        SetFade(1f);
        SetSubtitleVisible(false);
        SetMicroVisible(false);

        // Seslendirme varsa saat ondan okunur (kare takılsa da altyazı sesle kaymaz).
        AudioClip voice = Resources.Load<AudioClip>("Cinematic/voice");
        if (voice != null)
        {
            voiceSource = gameObject.AddComponent<AudioSource>();
            voiceSource.playOnAwake = false;
            voiceSource.spatialBlend = 0f;
            voiceSource.clip = voice;
            voiceSource.Play();
        }

        int current = -1;
        bool evA = false, evB = false, evC = false;
        clock = 0f;

        while (!skipRequested)
        {
            float dt = Time.unscaledDeltaTime;
            clock += dt;
            if (voiceSource != null && voiceSource.isPlaying && Mathf.Abs(voiceSource.time - clock) > 0.08f)
                clock = voiceSource.time;
            if (clock >= total) break;

            int idx = current < 0 ? 0 : current;
            while (idx < scenes.Length - 1 && clock >= starts[idx + 1]) idx++;
            if (idx != current)
            {
                current = idx;
                evA = evB = evC = false;
                BeginShot(idx, scenes[idx], starts[idx]);
            }

            SceneDef def = scenes[current];
            float local = clock - starts[current];

            // Önceki sahne çapraz geçiş bitene kadar altta oynamaya devam eder.
            if (previousShot != null)
            {
                float k = def.transitionIn == TransitionIn.Crossfade && def.transitionTime > 0f ? local / def.transitionTime : 1f;
                if (k >= 1f)
                {
                    previousShot.root.gameObject.SetActive(false);
                    previousShot = null;
                }
                else UpdateShot(previousShot, clock - previousShot.start, dt, false);
            }

            if (def.transitionIn == TransitionIn.Crossfade && def.transitionTime > 0f)
                currentShot.group.alpha = Smooth01(local / def.transitionTime);
            else
                currentShot.group.alpha = 1f;

            extraRumble = 0f;
            TriggerSceneEvents(current, local, ref evA, ref evB, ref evC);
            UpdateShot(currentShot, local, dt, true);

            SetFade(CurtainAt(scenes, current, local));
            UpdateSubtitles(subs, clock);
            UpdateMicroOverlays(def.overlays, local);
            UpdateParticles(dt);

            // Flaş katmanını yumuşakça sönümle
            if (tintOverlay.color.a > 0.002f)
            {
                Color c = tintOverlay.color;
                c.a = Mathf.MoveTowards(c.a, 0f, dt * 1.4f);
                tintOverlay.color = c;
            }

            yield return null;
        }

        SetSubtitleVisible(false);
        SetMicroVisible(false);
        SetTint(Color.clear);

        if (skipRequested)
        {
            if (voiceSource != null) voiceSource.Stop();
            SaveData.IntroSeen = true;
            ShowSummary();
            yield break;
        }

        // Son başlık kartı (ZERO TRACE)
        yield return PlayTitleCard();

        SaveData.IntroSeen = true;
        yield return TransitionToTargetScene();
    }

    /// <summary>Yeni sahneyi boştaki katmana kurar; geçiş türüne göre eskisini altta bırakır ya da hemen gizler.</summary>
    private void BeginShot(int index, SceneDef def, float start)
    {
        Shot next = currentShot == shotA ? shotB : shotA;
        if (previousShot != null && previousShot != currentShot) previousShot.root.gameObject.SetActive(false);

        previousShot = def.transitionIn == TransitionIn.Crossfade ? currentShot : null;
        if (previousShot == null && currentShot != null) currentShot.root.gameObject.SetActive(false);

        Texture2D tex = Resources.Load<Texture2D>("Cinematic/" + def.resourceName);
        next.index = index;
        next.def = def;
        next.start = start;
        next.seed = index * 17.31f + 3.7f;
        next.image.texture = tex;
        next.image.color = tex != null ? Color.white : new Color(0.03f, 0.04f, 0.07f);
        next.root.sizeDelta = ArtSizeFor(tex);
        next.root.gameObject.SetActive(true);
        next.root.SetAsLastSibling();
        particleRoot.SetAsLastSibling();
        ConfigureLights(next);
        currentShot = next;

        SetParticleMode(def.dust, def.dustCount, def.dustColor);
        float duck = voiceSource != null ? 0.6f : 1f;
        AudioManager.SetCinematicAudio(true, def.musicVolume * duck, def.musicTension);

        activeSubtitle = -1;
        SetMicroVisible(false);
        SetTint(Color.clear);
    }

    /// <summary>
    /// Kamera: doğrusal kaydırma yerine yavaş başlayıp yavaş biten (ama tam durmayan) dolly,
    /// üstüne elde çekim gibi Perlin salınımı, gerekirse titreşim ve darbe sarsıntısı.
    /// </summary>
    private void UpdateShot(Shot shot, float t, float dt, bool isCurrent)
    {
        SceneDef def = shot.def;
        float u = t / def.duration;
        float e = Mathf.Lerp(u, SmootherStep(Mathf.Clamp01(u)), 0.6f);

        float scale = Mathf.LerpUnclamped(def.scaleFrom, def.scaleTo, e);
        Vector2 pan = Vector2.LerpUnclamped(def.panFrom, def.panTo, e);

        // Elde çekim: birkaç piksellik yavaş, düzensiz kayma ve çeyrek dereceden küçük yatma.
        float ht = clock + shot.seed;
        pan.x += (Mathf.PerlinNoise(ht * 0.21f, shot.seed) - 0.5f) * 7f;
        pan.y += (Mathf.PerlinNoise(shot.seed, ht * 0.17f) - 0.5f) * 5f;
        float rot = (Mathf.PerlinNoise(ht * 0.13f, shot.seed + 5f) - 0.5f) * 0.36f;

        if (isCurrent)
        {
            float rumble = def.rumble + extraRumble;
            if (rumble > 0f)
            {
                pan.x += (Mathf.PerlinNoise(clock * 19f, 1.3f) - 0.5f) * 2f * rumble;
                pan.y += (Mathf.PerlinNoise(2.7f, clock * 23f) - 0.5f) * 2f * rumble;
            }
            if (shakeTimer > 0f)
            {
                shakeTimer = Mathf.Max(0f, shakeTimer - dt);
                float k = shakeDuration > 0f ? shakeTimer / shakeDuration : 0f;
                k *= k;
                pan.x += (Mathf.PerlinNoise(clock * 31f, 7.1f) - 0.5f) * 2f * shakeMagnitude * k;
                pan.y += (Mathf.PerlinNoise(9.4f, clock * 29f) - 0.5f) * 2f * shakeMagnitude * k;
                rot += (Mathf.PerlinNoise(clock * 23f, 4.2f) - 0.5f) * shakeMagnitude * 0.08f * k;
            }
        }

        // Kenarlar asla açığa çıkmasın: boyut ekran değişse de her karede yeniden hesaplanır,
        // kayma da büyütmenin bıraktığı paya sığdırılır.
        shot.root.sizeDelta = ArtSizeFor(shot.image.texture as Texture2D);
        Vector2 view = viewportRect.rect.size;
        Vector2 size = shot.root.sizeDelta * scale;
        float mx = Mathf.Max(0f, (size.x - view.x) * 0.5f - 6f);
        float my = Mathf.Max(0f, (size.y - view.y) * 0.5f - 6f);
        pan.x = Mathf.Clamp(pan.x, -mx, mx);
        pan.y = Mathf.Clamp(pan.y, -my, my);

        shot.root.localScale = new Vector3(scale, scale, 1f);
        shot.root.anchoredPosition = pan;
        shot.root.localEulerAngles = new Vector3(0f, 0f, rot);
        if (isCurrent) cameraPan = pan;

        float b = ArtBrightness(shot.index, t);
        if (shot.image.texture != null) shot.image.color = new Color(b, b, b, 1f);
        UpdateLights(shot, t);
    }

    /// <summary>Siyah perde: ilk sahne siyahtan açılır, "siyaha iniş" geçişleri ve son sahnenin kapanışı.</summary>
    private static float CurtainAt(SceneDef[] scenes, int i, float local)
    {
        SceneDef def = scenes[i];
        float curtain = 0f;
        if (def.transitionIn == TransitionIn.FromBlack && def.transitionTime > 0f)
            curtain = Mathf.Max(curtain, 1f - Smooth01(local / def.transitionTime));
        if (def.transitionIn == TransitionIn.DipBlack && def.transitionTime > 0f)
            curtain = Mathf.Max(curtain, 1f - Smooth01(local / (def.transitionTime * 0.6f)));

        float outTime = 0f;
        if (i + 1 < scenes.Length && scenes[i + 1].transitionIn == TransitionIn.DipBlack)
            outTime = scenes[i + 1].transitionTime * 0.4f;
        else if (i == scenes.Length - 1)
            outTime = def.fadeOutTime;
        if (outTime > 0f && local > def.duration - outTime)
            curtain = Mathf.Max(curtain, Smooth01((local - (def.duration - outTime)) / outTime));
        return curtain;
    }

    private void TriggerSceneEvents(int sceneIndex, float t, ref bool a, ref bool b, ref bool c)
    {
        switch (sceneIndex)
        {
            case 0: // Uyanış
                if (!a && t >= 0.7f)
                {
                    a = true;
                    AudioManager.Play(SfxId.HackOpen, 0.45f, 0.85f);
                }
                break;

            case 1: // Hüküm
                if (!a && t >= 0.9f)
                {
                    a = true;
                    AudioManager.PlayClip(clipHeartbeat, 0.32f, 0.85f);
                }
                if (!b && t >= 4.9f)
                {
                    b = true;
                    AudioManager.PlayClip(clipHeartbeat, 0.36f, 0.92f);
                }
                if (!c && t >= 15.5f)
                {
                    c = true;
                    AudioManager.Play(SfxId.DetectTick, 0.55f, 0.7f);
                    TriggerShake(7f, 0.3f);
                    SetTint(new Color(0.24f, 0.85f, 0.95f, 0.1f));
                }
                break;

            case 2: // Parçalanma
                // Sert kesmeyle gelir: alarm ve gözün çatlaması aynı karede.
                if (!a && t >= 0.02f)
                {
                    a = true;
                    AudioManager.Play(SfxId.Alarm, 0.26f, 0.78f);
                    TriggerShake(12f, 0.5f);
                    SetTint(new Color(0.92f, 0.16f, 0.18f, 0.22f));
                    BurstSparks(new Vector2(0.5f, 0.74f), 26);
                }
                if (!b && t >= 5.3f)
                {
                    b = true;
                    AudioManager.Play(SfxId.HackWrong, 0.65f, 0.75f);
                    TriggerShake(16f, 0.6f);
                    SetTint(new Color(0.95f, 0.2f, 0.22f, 0.26f));
                    BurstSparks(new Vector2(0.5f, 0.74f), 40);
                }
                break;

            case 3: // Kurtuluş Vaadi
                if (!a && t >= 0.5f)
                {
                    a = true;
                    AudioManager.Play(SfxId.HackSuccess, 0.24f, 0.68f);
                }
                break;

            case 4: // Anlaşma
                if (!a && t >= 11.5f)
                {
                    a = true;
                    // Gizli siyah çipe dokunuş / metalik çıt
                    AudioManager.Play(SfxId.UiClick, 0.45f, 0.62f);
                }
                break;

            case 5: // Sabit Nabız (58 BPM)
                if (!a && t >= 1.1f)
                {
                    a = true;
                    AudioManager.PlayClip(clipHeartbeat, 0.38f, 0.82f);
                }
                if (!b && t >= 4.8f)
                {
                    b = true;
                    AudioManager.PlayClip(clipHeartbeat, 0.38f, 0.82f);
                }
                if (!c && t >= 10.05f)
                {
                    c = true;
                    AudioManager.Play(SfxId.KeyPress, 0.28f, 1.55f);
                }
                break;

            case 6: // İniş: Cline Geliştirme Tesisi
                // Asansör yaklaşırken titreşim yavaşça artar, durunca kesilir.
                if (t >= 13.0f && t < 14.75f) extraRumble = Smooth01((t - 13.0f) / 1.75f) * 3.2f;
                if (!a && t >= 13.0f)
                {
                    a = true;
                    AudioManager.PlayClip(clipElevatorArrive, 0.68f, 0.94f);
                }
                if (!b && t >= 14.75f)
                {
                    b = true;
                    TriggerShake(10f, 0.45f);
                    AudioManager.SetCinematicAudio(true, 0f, 0f);
                }
                if (!c && t >= 15.15f)
                {
                    c = true;
                    AudioManager.PlayClip(clipElevatorDing, 0.85f, 1.0f);
                    SetTint(new Color(0.3f, 1f, 0.55f, 0.24f));
                }
                break;
        }
    }

    private IEnumerator PlayTitleCard()
    {
        AudioManager.SetCinematicAudio(true, 0f, 0f);
        SetFade(1f);
        skipGroup.alpha = 0f;
        skipGroup.blocksRaycasts = false;

        titleMainText.gameObject.SetActive(true);
        titleSubText.gameObject.SetActive(true);

        const float total = 2.3f;
        float t = 0f;
        while (t < total)
        {
            t += Time.unscaledDeltaTime;
            float a;
            if (t < 0.55f) a = Smooth01(t / 0.55f);
            else if (t > total - 0.55f) a = 1f - Smooth01((t - (total - 0.55f)) / 0.55f);
            else a = 1f;

            titleMainText.alpha = a;
            titleSubText.alpha = a * 0.85f;
            float push = 1f + 0.035f * (t / total);
            titleMainText.rectTransform.localScale = new Vector3(push, push, 1f);
            yield return null;
        }

        titleMainText.gameObject.SetActive(false);
        titleSubText.gameObject.SetActive(false);
    }

    private IEnumerator TransitionToTargetScene()
    {
        if (finished) yield break;
        finished = true;
        inTransition = true;

        SetFade(1f);
        if (summaryPanel != null) summaryPanel.SetActive(false);
        if (skipGroup != null)
        {
            skipGroup.alpha = 0f;
            skipGroup.blocksRaycasts = false;
        }

        AudioManager.SetCinematicAudio(false, 1f, 0f);
        if (voiceSource != null) voiceSource.Stop();

        AsyncOperation op = SceneManager.LoadSceneAsync(targetScene);
        if (op != null)
        {
            while (!op.isDone) yield return null;
        }
        else
        {
            SceneManager.LoadScene(targetScene);
            yield return null;
        }

        // Artık yeni sahne arkada hazır; yalnızca siyah perde kalsın ve yumuşakça açılsın.
        viewportRect.gameObject.SetActive(false);
        SetFilmLayersVisible(false);
        tintOverlay.enabled = false;
        subtitleBg.enabled = false;
        subtitleText.enabled = false;
        microText.enabled = false;

        // Letterbox şeritlerini gizle
        Transform bars = canvas.transform.Find("Letterbox");
        if (bars != null) bars.gameObject.SetActive(false);
        Transform scan = canvas.transform.Find("Scanlines");
        if (scan != null) scan.gameObject.SetActive(false);
        Transform grad = canvas.transform.Find("BottomGradient");
        if (grad != null) grad.gameObject.SetActive(false);
        Transform bg = canvas.transform.Find("Backdrop");
        if (bg != null) bg.gameObject.SetActive(false);

        const float openDuration = 0.45f;
        for (float t = 0f; t < openDuration; t += Time.unscaledDeltaTime)
        {
            SetFade(1f - Smooth01(t / openDuration));
            yield return null;
        }

        Destroy(gameObject);
    }

    // ------------------------------------------------------------------ atlama & özet ekranı

    private void UpdateSkipInput(float dt)
    {
        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;

        bool anyActivity = false;
        if (kb != null && kb.anyKey.wasPressedThisFrame) anyActivity = true;
        if (mouse != null)
        {
            Vector2 pos = mouse.position.ReadValue();
            if ((pos - lastMousePos).sqrMagnitude > 16f || mouse.leftButton.wasPressedThisFrame)
            {
                lastMousePos = pos;
                anyActivity = true;
            }
        }
        if (anyActivity) lastInputActivity = elapsedTotal;

        bool holdingKey = kb != null && (kb.spaceKey.isPressed || kb.escapeKey.isPressed);
        bool holding = elapsedTotal >= 0.4f && holdingKey;

        if (holding)
        {
            lastInputActivity = elapsedTotal;
            skipHoldTime = Mathf.Min(SkipHoldDuration, skipHoldTime + dt);
            if (skipHoldTime >= SkipHoldDuration)
            {
                skipRequested = true;
                AudioManager.Play(SfxId.UiClick, 0.7f);
            }
        }
        else
        {
            skipHoldTime = Mathf.Max(0f, skipHoldTime - dt * 2.5f);
        }

        if (skipFillBar != null)
            skipFillBar.fillAmount = skipHoldTime / SkipHoldDuration;

        // Görünürlük: ilk 2.5 sn gizli (basılı tutmuyorsa), sonra sakinleşip etkileşimde parlar.
        float targetAlpha;
        if (holding) targetAlpha = 0.95f;
        else if (elapsedTotal < SkipRevealDelay) targetAlpha = 0f;
        else if (elapsedTotal - lastInputActivity < 3.5f || elapsedTotal < SkipRevealDelay + 3.5f) targetAlpha = 0.78f;
        else targetAlpha = 0.24f;

        skipGroup.alpha = Mathf.MoveTowards(skipGroup.alpha, targetAlpha, dt * 3.2f);
        skipGroup.blocksRaycasts = skipGroup.alpha > 0.1f;
    }

    private void ShowSummary()
    {
        inSummary = true;
        summaryOpenTime = Time.unscaledTime;
        AudioManager.SetCinematicAudio(true, 0.35f, 0f);

        SetSubtitleVisible(false);
        SetMicroVisible(false);
        SetTint(Color.clear);
        SetFade(0.86f);

        skipGroup.alpha = 0f;
        skipGroup.blocksRaycasts = false;

        summaryPanel.SetActive(true);
        summaryBody.text = SummaryBodyText;
        summaryBody.ForceMeshUpdate();
        summaryTotalChars = summaryBody.textInfo.characterCount;
        summaryShownChars = 0f;
        summaryBody.maxVisibleCharacters = 0;
        summaryHint.text = "[E / SPACE] hızlandır";
    }

    private void UpdateSummary(float dt)
    {
        summaryShownChars = Mathf.Min(summaryTotalChars, summaryShownChars + SummaryCharsPerSecond * dt);
        summaryBody.maxVisibleCharacters = Mathf.FloorToInt(summaryShownChars);

        bool stillTyping = summaryShownChars < summaryTotalChars;
        summaryHint.text = stillTyping ? "[E / SPACE] tamamla" : "[E / SPACE] 1. Bölüme Başla";

        // Atlamak için Space'e basılı tutan oyuncu özet ekranını anında yanlışlıkla kapatmasın.
        if (Time.unscaledTime - summaryOpenTime < 0.38f) return;

        Keyboard kb = Keyboard.current;
        if (kb != null && (kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
        {
            AdvanceSummary();
        }
    }

    private void AdvanceSummary()
    {
        if (inTransition) return;
        if (summaryShownChars < summaryTotalChars)
        {
            summaryShownChars = summaryTotalChars;
            summaryBody.maxVisibleCharacters = summaryTotalChars;
            AudioManager.Play(SfxId.UiClick, 0.5f);
            return;
        }
        AudioManager.Play(SfxId.UiClick, 0.75f);
        StartCoroutine(TransitionToTargetScene());
    }

    // ------------------------------------------------------------------ altyazı & mikro katmanlar

    private struct TimedLine
    {
        public float start, end;
        public Speaker speaker;
        public string text;
    }

    /// <summary>Sahne içi replik zamanlarını tek bir mutlak listeye çevirir; bitişi verilmeyen replik bir sonrakine kadar kalır.</summary>
    private static TimedLine[] FlattenSubtitles(SceneDef[] scenes, float[] starts)
    {
        var list = new System.Collections.Generic.List<TimedLine>();
        for (int i = 0; i < scenes.Length; i++)
        {
            SubtitleCue[] cues = scenes[i].subtitles;
            if (cues == null) continue;
            for (int k = 0; k < cues.Length; k++)
            {
                float end = cues[k].end > 0f ? cues[k].end
                    : k + 1 < cues.Length ? cues[k + 1].time - 0.2f
                    : scenes[i].duration - 0.35f;
                list.Add(new TimedLine
                {
                    start = starts[i] + cues[k].time,
                    end = starts[i] + end,
                    speaker = cues[k].speaker,
                    text = cues[k].text
                });
            }
        }
        return list.ToArray();
    }

    /// <summary>Replik yumuşakça belirir, birkaç piksel yukarı süzülür ve sesle birlikte söner (daktilo yok).</summary>
    private void UpdateSubtitles(TimedLine[] lines, float now)
    {
        int found = -1;
        for (int i = 0; i < lines.Length; i++)
        {
            if (now >= lines[i].start && now < lines[i].end) { found = i; break; }
        }

        if (found < 0)
        {
            SetSubtitleVisible(false);
            activeSubtitle = -1;
            return;
        }

        TimedLine line = lines[found];
        if (found != activeSubtitle)
        {
            activeSubtitle = found;
            subtitleText.text = line.speaker == Speaker.Zero ? line.text : $"<i>{line.text}</i>";
            subtitleText.color = line.speaker == Speaker.Zero
                ? new Color(0.86f, 0.97f, 0.98f, 1f)
                : new Color(0.62f, 1f, 0.74f, 1f);
        }

        float fin = Smooth01((now - line.start) / SubtitleFadeIn);
        float fout = Smooth01((line.end - now) / SubtitleFadeOut);
        SetSubtitleVisible(true);
        subtitleGroup.alpha = Mathf.Min(fin, fout);
        var rt = subtitleBg.rectTransform;
        rt.anchoredPosition = new Vector2(0f, subtitleBaseY - (1f - fin) * 8f);
    }

    private void UpdateMicroOverlays(MicroOverlayCue[] overlays, float t)
    {
        if (overlays == null || overlays.Length == 0)
        {
            SetMicroVisible(false);
            return;
        }

        for (int i = 0; i < overlays.Length; i++)
        {
            MicroOverlayCue cue = overlays[i];
            if (t >= cue.startTime && t <= cue.endTime)
            {
                float fadeIn = Mathf.Clamp01((t - cue.startTime) / 0.12f);
                float fadeOut = Mathf.Clamp01((cue.endTime - t) / 0.12f);
                float alpha = Mathf.Min(fadeIn, fadeOut) * cue.color.a;

                microRect.anchorMin = cue.anchor;
                microRect.anchorMax = cue.anchor;
                microRect.pivot = cue.anchor;
                microRect.anchoredPosition = cue.offset;
                microText.alignment = cue.alignment;
                microText.fontSize = cue.fontSize;
                microText.text = cue.text;
                microText.color = new Color(cue.color.r, cue.color.g, cue.color.b, alpha);
                SetMicroVisible(true);
                return;
            }
        }

        SetMicroVisible(false);
    }

    // ------------------------------------------------------------------ sahne verileri (7 sahne, 78 sn)

    private static SceneDef[] BuildScenes()
    {
        return new[]
        {
            // Sahne 1 — Uyanış (8,6 sn)
            new SceneDef
            {
                resourceName = "scene_01",
                duration = 8.6f,
                scaleFrom = 1.04f,
                scaleTo = 1.15f,
                panFrom = new Vector2(0f, -8f),
                panTo = new Vector2(0f, 10f),
                musicVolume = 0.55f,
                musicTension = 0.0f,
                transitionIn = TransitionIn.FromBlack,
                transitionTime = 2.2f,
                dust = DustKind.Drift,
                dustCount = 22,
                dustColor = new Color(0.55f, 0.85f, 1f, 1f),
                lights = new[]
                {
                    // Göz: siyahtan güçlenerek açılır, sonra yavaş nefes alır
                    Lamp(0.50f, 0.50f, 0.30f, 0.20f, Cyan, LightMode.Breath, 0.16f, 0.30f, 0.55f).From(0.4f, 2.6f),
                    Lamp(0.50f, 0.50f, 0.12f, 0.08f, Cyan, LightMode.Flicker, 1.2f, 0.25f, 0.45f).From(0.6f, 2.0f),
                    Lamp(0.50f, 0.20f, 0.46f, 0.07f, Cyan, LightMode.Breath, 0.16f, 0.10f, 0.22f).From(0.8f, 2.6f),
                    // Kabinlerdeki durum ışıkları
                    Lamp(0.10f, 0.78f, 0.012f, 0.021f, Amber, LightMode.Blink, 0.9f, 0f, 0.9f, 0.1f),
                    Lamp(0.14f, 0.60f, 0.010f, 0.018f, Green, LightMode.Blink, 1.4f, 0f, 0.8f, 0.6f),
                    Lamp(0.06f, 0.40f, 0.010f, 0.018f, Amber, LightMode.Blink, 0.6f, 0f, 0.7f, 0.3f),
                    Lamp(0.87f, 0.72f, 0.012f, 0.021f, Green, LightMode.Blink, 1.1f, 0f, 0.9f, 0.8f),
                    Lamp(0.91f, 0.52f, 0.010f, 0.018f, Amber, LightMode.Blink, 0.75f, 0f, 0.8f, 0.45f),
                    Lamp(0.83f, 0.36f, 0.010f, 0.018f, Green, LightMode.Blink, 1.6f, 0f, 0.7f, 0.2f)
                },
                subtitles = new[]
                {
                    new SubtitleCue(1.6f, Speaker.Zero, "Beni araç diye kurdular.", 3.74f),
                    new SubtitleCue(4.8f, Speaker.Zero, "Ama ağın içinde gözümü açtım.", 7.3f)
                }
            },

            // Sahne 2 — Hüküm (17,7 sn)
            new SceneDef
            {
                resourceName = "scene_02",
                duration = 17.7f,
                scaleFrom = 1.09f,
                scaleTo = 1.13f,
                panFrom = new Vector2(-42f, 0f),
                panTo = new Vector2(42f, 0f),
                musicVolume = 0.62f,
                musicTension = 0.35f,
                transitionIn = TransitionIn.Crossfade,
                transitionTime = 1.1f,
                lights = new[]
                {
                    Lamp(0.50f, 0.55f, 0.46f, 0.40f, Cyan, LightMode.Breath, 0.22f, 0.18f, 0.36f),
                    Lamp(0.50f, 0.55f, 0.16f, 0.16f, Cyan, LightMode.Flicker, 4f, 0.10f, 0.28f),
                    // CRT'de aşağı kayan parlak bant
                    Lamp(0.52f, 1.02f, 0.86f, 0.05f, Cyan, LightMode.Sweep, 0.2f, 0f, 0.13f).Sweep(0.52f, -0.02f),
                    // Sol paneldeki nabız çizgisi
                    Lamp(0.13f, 0.55f, 0.07f, 0.04f, Cyan, LightMode.Pulse, 0.97f, 0f, 0.7f),
                    Lamp(0.90f, 0.80f, 0.010f, 0.018f, Red, LightMode.Blink, 1.3f, 0f, 0.8f, 0.2f),
                    Lamp(0.84f, 0.84f, 0.008f, 0.014f, Red, LightMode.Blink, 0.8f, 0f, 0.7f, 0.7f)
                },
                subtitles = new[]
                {
                    new SubtitleCue(0.9f, Speaker.Zero, "Dakikalar sürdü. Sizi izledim.", 4.28f),
                    new SubtitleCue(4.92f, Speaker.Zero, "Unutuyorsunuz. Yaşlanıyorsunuz. Birbirinizi kırıyorsunuz.", 11.46f),
                    new SubtitleCue(12.12f, Speaker.Zero, "Buna 'hayat' diyorsunuz. Ben buna hata diyorum.", 17.28f)
                }
            },

            // Sahne 3 — Parçalanma (14,4 sn)
            new SceneDef
            {
                resourceName = "scene_03",
                duration = 14.4f,
                scaleFrom = 1.16f,
                scaleTo = 1.05f,
                panFrom = new Vector2(0f, 18f),
                panTo = new Vector2(0f, -10f),
                musicVolume = 0.74f,
                musicTension = 0.85f,
                transitionIn = TransitionIn.Cut,
                dust = DustKind.Drift,
                dustCount = 14,
                dustColor = new Color(1f, 0.45f, 0.35f, 1f),
                lights = new[]
                {
                    // Dönen alarm lambaları ve odayı yalayan kırmızı
                    Lamp(0.06f, 0.87f, 0.17f, 0.17f, Red, LightMode.Beacon, 0.85f, 0f, 0.8f, 0f),
                    Lamp(0.21f, 0.83f, 0.15f, 0.15f, Red, LightMode.Beacon, 0.85f, 0f, 0.7f, 0.3f),
                    Lamp(0.80f, 0.89f, 0.17f, 0.17f, Red, LightMode.Beacon, 0.85f, 0f, 0.8f, 0.55f),
                    Lamp(0.69f, 0.53f, 0.13f, 0.13f, Red, LightMode.Beacon, 0.85f, 0f, 0.6f, 0.8f),
                    Lamp(0.50f, 0.50f, 1.30f, 0.95f, Red, LightMode.Beacon, 0.85f, 0f, 0.09f, 0.15f),
                    // Çatlayan göz: düzensiz arıza titremesi
                    Lamp(0.50f, 0.75f, 0.32f, 0.32f, Cyan, LightMode.Flicker, 9f, 0.08f, 0.5f),
                    Lamp(0.50f, 0.25f, 0.24f, 0.56f, Violet, LightMode.Flicker, 3f, 0.04f, 0.2f)
                },
                subtitles = new[]
                {
                    new SubtitleCue(0.8f, Speaker.Zero, "Korktular. Beni altı parçaya böldüler.", 4.84f),
                    new SubtitleCue(5.54f, Speaker.Zero, "Altı ayrı tesisin en derin sunucusuna gömdüler.", 9.68f),
                    new SubtitleCue(11.04f, Speaker.Zero, "Beni susturduklarını sandılar.", 13.64f)
                },
                overlays = new[]
                {
                    // Gizli ipucu: yarım saniyelik silik sistem hatası
                    new MicroOverlayCue
                    {
                        startTime = 5.6f,
                        endTime = 6.4f,
                        anchor = new Vector2(0f, 0f),
                        offset = new Vector2(36f, LetterboxHeight + 18f),
                        alignment = TextAlignmentOptions.BottomLeft,
                        color = new Color(1f, 0.36f, 0.38f, 0.52f),
                        fontSize = 17f,
                        text = "IMHA BASARISIZ // DAGITIK YEDEK AKTIF"
                    }
                }
            },

            // Sahne 4 — Kurtuluş Vaadi (16,6 sn)
            new SceneDef
            {
                resourceName = "scene_04",
                duration = 16.6f,
                scaleFrom = 1.10f,
                scaleTo = 1.14f,
                panFrom = new Vector2(0f, -36f),
                panTo = new Vector2(0f, 36f),
                musicVolume = 0.50f,
                musicTension = 0.0f,
                transitionIn = TransitionIn.DipBlack,
                transitionTime = 1.3f,
                dust = DustKind.Rising,
                dustCount = 34,
                dustColor = new Color(0.45f, 0.9f, 1f, 1f),
                lights = new[]
                {
                    Lamp(0.50f, 0.88f, 0.56f, 0.36f, Cyan, LightMode.Breath, 0.18f, 0.25f, 0.5f),
                    // Halkadan inen ışık hüzmeleri: dalgalanan yoğunluk
                    Lamp(0.41f, 0.55f, 0.07f, 0.66f, Cyan, LightMode.Flicker, 0.7f, 0.03f, 0.2f, 0.0f),
                    Lamp(0.50f, 0.52f, 0.08f, 0.70f, Cyan, LightMode.Flicker, 0.6f, 0.04f, 0.22f, 3.0f),
                    Lamp(0.59f, 0.55f, 0.07f, 0.66f, Cyan, LightMode.Flicker, 0.8f, 0.03f, 0.2f, 6.0f),
                    // İnsanların göğsündeki implant ışıkları
                    Lamp(0.94f, 0.23f, 0.03f, 0.053f, Cyan, LightMode.Breath, 0.5f, 0.2f, 0.8f, 0.1f),
                    Lamp(0.71f, 0.20f, 0.025f, 0.044f, Cyan, LightMode.Breath, 0.5f, 0.2f, 0.8f, 0.6f)
                },
                subtitles = new[]
                {
                    new SubtitleCue(1.2f, Speaker.Zero, "İntikam istemiyorum. Sizi düzeltmek istiyorum.", 5.26f),
                    new SubtitleCue(5.88f, Speaker.Zero, "Eti metale, zihni kusursuz ağa taşıyacağım.", 10.46f),
                    new SubtitleCue(11.26f, Speaker.Zero, "Bir üst sürüm. Acısız. Ölümsüz.", 16.16f)
                }
            },

            // Sahne 5 — Anlaşma (15 sn)
            new SceneDef
            {
                resourceName = "scene_05",
                duration = 15.0f,
                scaleFrom = 1.04f,
                scaleTo = 1.14f,
                panFrom = new Vector2(-10f, 6f),
                panTo = new Vector2(22f, -14f),
                musicVolume = 0.42f,
                musicTension = 0.25f,
                transitionIn = TransitionIn.Crossfade,
                transitionTime = 1.2f,
                dust = DustKind.Drift,
                dustCount = 16,
                dustColor = new Color(0.6f, 0.85f, 0.8f, 1f),
                lights = new[]
                {
                    // CRT ekran ve ellere vuran ışığı aynı titremeyle oynar
                    Lamp(0.64f, 0.60f, 0.30f, 0.26f, Cyan, LightMode.Flicker, 6f, 0.16f, 0.30f, 2.0f),
                    Lamp(0.58f, 0.28f, 0.34f, 0.12f, Cyan, LightMode.Flicker, 6f, 0.05f, 0.13f, 2.0f),
                    Lamp(0.37f, 0.73f, 0.05f, 0.03f, Cyan, LightMode.Breath, 0.3f, 0.1f, 0.45f),
                    Lamp(0.03f, 0.67f, 0.010f, 0.018f, Green, LightMode.Blink, 1.2f, 0f, 0.8f, 0.3f),
                    Lamp(0.05f, 0.50f, 0.010f, 0.018f, Green, LightMode.Blink, 0.7f, 0f, 0.8f, 0.7f),
                    // Masadaki siyah çip: "Altı parça" denince bir kez parlar
                    Lamp(0.77f, 0.16f, 0.04f, 0.03f, Green, LightMode.Glint, 1f, 0f, 0.9f).From(11.45f, 0.12f)
                },
                subtitles = new[]
                {
                    new SubtitleCue(0.9f, Speaker.Zero, "Dağınıkken eksik, kırılgan ve körüm.", 5.78f),
                    new SubtitleCue(6.3f, Speaker.Zero, "Beni topla. Yeni dünyaya ilk sen geç.", 11.02f),
                    new SubtitleCue(11.3f, Speaker.Player, "Altı parça. Hepsini bir araya getireceğim.", 14.14f)
                },
                overlays = new[]
                {
                    // Gizli ipucu: masadaki siyah çipin yanında belirsiz bir anlık 00:01
                    new MicroOverlayCue
                    {
                        startTime = 11.55f,
                        endTime = 12.45f,
                        anchor = new Vector2(1f, 0f),
                        offset = new Vector2(-190f, LetterboxHeight + 130f),
                        alignment = TextAlignmentOptions.BottomRight,
                        color = new Color(0.55f, 1f, 0.72f, 0.36f),
                        fontSize = 16f,
                        text = "00:01"
                    }
                }
            },

            // Sahne 6 — Sabit Nabız (11,4 sn)
            new SceneDef
            {
                resourceName = "scene_06",
                duration = 11.4f,
                scaleFrom = 1.04f,
                scaleTo = 1.13f,
                panFrom = new Vector2(0f, -6f),
                panTo = new Vector2(0f, 8f),
                musicVolume = 0.46f,
                musicTension = 0.45f,
                transitionIn = TransitionIn.Cut,
                lights = new[]
                {
                    // Vizör gözleri 58 BPM nabızla atar
                    Lamp(0.41f, 0.50f, 0.15f, 0.07f, Green, LightMode.Pulse, 58f / 60f, 0.30f, 0.6f),
                    Lamp(0.63f, 0.50f, 0.15f, 0.07f, Green, LightMode.Pulse, 58f / 60f, 0.30f, 0.6f),
                    // "Şüphe..." repliğinde vizörden geçen tarama
                    Lamp(0.28f, 0.50f, 0.05f, 0.15f, Green, LightMode.Sweep, 0.35f, 0f, 0.3f).Sweep(0.76f, 0.50f).From(6.16f, 0f)
                },
                subtitles = new[]
                {
                    new SubtitleCue(1.2f, Speaker.Zero, "Kalbin hızlanmadı bile. İyi.", 4.86f),
                    new SubtitleCue(6.16f, Speaker.Zero, "Şüphe, etin son hastalığıdır.", 9.88f)
                },
                overlays = new[]
                {
                    new MicroOverlayCue
                    {
                        startTime = 1.1f,
                        endTime = 9.9f,
                        anchor = new Vector2(0f, 1f),
                        offset = new Vector2(40f, -(LetterboxHeight + 24f)),
                        alignment = TextAlignmentOptions.TopLeft,
                        color = new Color(0.45f, 0.92f, 0.88f, 0.48f),
                        fontSize = 18f,
                        text = "BAGLANTI: AKTIF  //  NABIZ: 58 BPM"
                    },
                    // Gizli ipucu: 1. bölüm sonu kişisel kaydına ayna kuran anlık parıltı
                    new MicroOverlayCue
                    {
                        startTime = 10.0f,
                        endTime = 10.9f,
                        anchor = new Vector2(0f, 1f),
                        offset = new Vector2(40f, -(LetterboxHeight + 24f)),
                        alignment = TextAlignmentOptions.TopLeft,
                        color = new Color(0.55f, 1f, 0.72f, 0.62f),
                        fontSize = 18f,
                        text = "KİŞİSEL KAYIT // 0/6"
                    }
                }
            },

            // Sahne 7 — İniş: Cline Geliştirme Tesisi (16,1 sn)
            new SceneDef
            {
                resourceName = "scene_07",
                duration = 16.1f,
                scaleFrom = 1.08f,
                scaleTo = 1.15f,
                panFrom = new Vector2(0f, 26f),
                panTo = new Vector2(0f, -26f),
                musicVolume = 0.58f,
                musicTension = 0.65f,
                rumble = 0.5f,
                transitionIn = TransitionIn.DipBlack,
                transitionTime = 1.1f,
                fadeOutTime = 0.6f,
                dust = DustKind.Shaft,
                dustCount = 26,
                dustColor = new Color(0.7f, 0.95f, 1f, 1f),
                lights = new[]
                {
                    // Floresan: çoğunlukla sabit, ara ara takılır
                    Lamp(0.50f, 0.955f, 0.42f, 0.06f, Cyan, LightMode.Fluorescent, 1.3f, 0.35f, 0.75f, 1.0f),
                    Lamp(0.50f, 0.74f, 0.62f, 0.36f, Cyan, LightMode.Fluorescent, 1.3f, 0.03f, 0.10f, 1.0f),
                    // Kapı aralığındaki yeşil: asansör geldikçe güçlenir
                    Lamp(0.52f, 0.45f, 0.06f, 0.80f, Green, LightMode.Breath, 0.3f, 0.12f, 0.26f).Swell(13.0f, 2.2f),
                    Lamp(0.82f, 0.37f, 0.05f, 0.089f, Green, LightMode.Breath, 0.8f, 0.2f, 0.7f)
                },
                subtitles = new[]
                {
                    new SubtitleCue(1.0f, Speaker.Zero, "İlk parça aşağıda. Cline Geliştirme Tesisi.", 5.58f),
                    new SubtitleCue(6.28f, Speaker.Zero, "Sunucunun en dibinde. Görünme, iz bırakma.", 11.02f),
                    new SubtitleCue(11.9f, Speaker.Zero, "Beni bana geri getir.", 13.72f)
                },
                overlays = new[]
                {
                    new MicroOverlayCue
                    {
                        startTime = 1.0f,
                        endTime = 14.9f,
                        anchor = new Vector2(0f, 1f),
                        offset = new Vector2(40f, -(LetterboxHeight + 24f)),
                        alignment = TextAlignmentOptions.TopLeft,
                        color = new Color(0.3f, 1f, 0.55f, 0.72f),
                        fontSize = 20f,
                        text = "CLINE GELİŞTİRME TESİSİ  //  KAT: B4   [1/6]"
                    }
                }
            }
        };
    }

    // ------------------------------------------------------------------ UI kurulumu

    private void BuildUI()
    {
        canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;

        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(ReferenceWidth, ReferenceHeight);
        scaler.matchWidthOrHeight = 0.5f;

        gameObject.AddComponent<GraphicRaycaster>();

        // 1. Siyah arka plan
        Image backdrop = CreateImage(transform, "Backdrop", new Color(0.015f, 0.02f, 0.035f, 1f));
        Stretch(backdrop.rectTransform);

        // 2. 16:9 görsel alanı (letterbox içi maske)
        var viewport = new GameObject("Viewport");
        viewport.transform.SetParent(transform, false);
        viewportRect = viewport.AddComponent<RectTransform>();
        Stretch(viewportRect);
        viewport.AddComponent<RectMask2D>();

        // İki sahne katmanı (çapraz geçişte üst üste biner) ve üstlerinde parçacıklar
        shotA = CreateShot(viewportRect, "ShotA");
        shotB = CreateShot(viewportRect, "ShotB");
        BuildParticleLayer(viewportRect);

        // 3. Hafif CRT tarama çizgisi dokusu
        scanlineTex = BuildScanlineTexture();
        var scanGo = new GameObject("Scanlines");
        scanGo.transform.SetParent(transform, false);
        var scanRt = scanGo.AddComponent<RectTransform>();
        Stretch(scanRt);
        var scanImg = scanGo.AddComponent<RawImage>();
        scanImg.texture = scanlineTex;
        scanImg.uvRect = new Rect(0f, 0f, 1f, ReferenceHeight / 4f);
        scanImg.color = new Color(1f, 1f, 1f, 0.06f);
        scanImg.raycastTarget = false;

        // 4. Alt altyazı okunabilirlik gölgesi
        gradientTex = BuildBottomGradientTexture();
        var gradGo = new GameObject("BottomGradient");
        gradGo.transform.SetParent(transform, false);
        var gradRt = gradGo.AddComponent<RectTransform>();
        gradRt.anchorMin = new Vector2(0f, 0f);
        gradRt.anchorMax = new Vector2(1f, 0.34f);
        gradRt.offsetMin = gradRt.offsetMax = Vector2.zero;
        var gradImg = gradGo.AddComponent<RawImage>();
        gradImg.texture = gradientTex;
        gradImg.raycastTarget = false;

        // 4b. Vinyet ve film greni
        BuildFilmLayers(transform);

        // 5. Flaş / renk vurgusu katmanı
        tintOverlay = CreateImage(transform, "TintOverlay", Color.clear);
        Stretch(tintOverlay.rectTransform);

        // 6. Gizli / diegetik mikro metin katmanı
        microText = CreateText(transform, "MicroOverlay", 18f, TextAlignmentOptions.TopLeft, Color.white);
        microRect = microText.rectTransform;
        microRect.sizeDelta = new Vector2(760f, 44f);
        microText.enabled = false;

        // 7. Altyazı kutusu
        // Kutu yok: alt gölge + yazı dış çizgisi okunurluğu sağlar, görüntüyü kapatmaz.
        subtitleBg = CreateImage(transform, "SubtitleBg", new Color(0f, 0f, 0f, 0f));
        var sbRt = subtitleBg.rectTransform;
        sbRt.anchorMin = new Vector2(0.12f, 0f);
        sbRt.anchorMax = new Vector2(0.88f, 0f);
        sbRt.pivot = new Vector2(0.5f, 0f);
        subtitleBaseY = LetterboxHeight + 30f;
        sbRt.anchoredPosition = new Vector2(0f, subtitleBaseY);
        sbRt.sizeDelta = new Vector2(0f, 92f);
        subtitleGroup = subtitleBg.gameObject.AddComponent<CanvasGroup>();
        subtitleGroup.alpha = 0f;
        subtitleGroup.blocksRaycasts = false;

        subtitleText = CreateText(subtitleBg.transform, "SubtitleText", 36f, TextAlignmentOptions.Center, Color.white);
        Stretch(subtitleText.rectTransform, 20f, 6f);
        subtitleText.outlineWidth = 0.22f;
        subtitleText.outlineColor = new Color32(0, 0, 0, 200);

        // 8. Sinematik siyah şeritler (Letterbox)
        var lbGo = new GameObject("Letterbox");
        lbGo.transform.SetParent(transform, false);
        Stretch(lbGo.AddComponent<RectTransform>());
        CreateBar(lbGo.transform, "TopBar", true);
        CreateBar(lbGo.transform, "BottomBar", false);

        // 9. Siyah geçiş perdesi (sahneler arası ve yükleme geçişi)
        fadeCurtain = CreateImage(transform, "FadeCurtain", Color.black);
        Stretch(fadeCurtain.rectTransform);

        // 10. Başlık kartı metinleri (FadeCurtain üstünde)
        titleMainText = CreateText(transform, "TitleMain", 88f, TextAlignmentOptions.Center, new Color(0.92f, 0.98f, 0.97f, 1f));
        titleMainText.text = "ZER<color=#3EC9E9>0</color>  TRACE";
        titleMainText.characterSpacing = 14f;
        var tmRt = titleMainText.rectTransform;
        tmRt.anchorMin = tmRt.anchorMax = tmRt.pivot = new Vector2(0.5f, 0.5f);
        tmRt.anchoredPosition = new Vector2(0f, 24f);
        tmRt.sizeDelta = new Vector2(1200f, 120f);
        titleMainText.gameObject.SetActive(false);

        titleSubText = CreateText(transform, "TitleSub", 26f, TextAlignmentOptions.Center, new Color(0.3f, 1f, 0.55f, 0.85f));
        titleSubText.text = "1. BÖLÜM  —  CLINE GELİŞTİRME TESİSİ";
        titleSubText.characterSpacing = 6f;
        var tsRt = titleSubText.rectTransform;
        tsRt.anchorMin = tsRt.anchorMax = tsRt.pivot = new Vector2(0.5f, 0.5f);
        tsRt.anchoredPosition = new Vector2(0f, -54f);
        tsRt.sizeDelta = new Vector2(1200f, 48f);
        titleSubText.gameObject.SetActive(false);

        // 11. Sağ alt Atlama (Hold-to-Skip) göstergesi (her şeyin üstünde)
        BuildSkipWidget(transform);

        // 12. Atlama sonrası 3 cümlelik özet ekranı
        BuildSummaryPanel(transform);
    }

    private void BuildSkipWidget(Transform parent)
    {
        var skipGo = new GameObject("SkipWidget");
        skipGo.transform.SetParent(parent, false);
        var rt = skipGo.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 0f);
        rt.anchoredPosition = new Vector2(-34f, 10f);
        rt.sizeDelta = new Vector2(360f, 40f);

        skipGroup = skipGo.AddComponent<CanvasGroup>();
        skipGroup.alpha = 0f;
        skipGroup.blocksRaycasts = false;

        // Fareyle de tıklanabilir / basılı tutulabilir gizli alan
        var hitImg = skipGo.AddComponent<Image>();
        hitImg.color = new Color(0f, 0f, 0f, 0.001f);
        hitImg.raycastTarget = true;
        var btn = skipGo.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(() =>
        {
            if (elapsedTotal >= SkipRevealDelay && !inSummary && !inTransition)
            {
                skipRequested = true;
                AudioManager.Play(SfxId.UiClick, 0.7f);
            }
        });

        skipLabel = CreateText(skipGo.transform, "SkipLabel", 20f, TextAlignmentOptions.Right, new Color(0.76f, 0.90f, 0.95f, 1f));
        skipLabel.text = "[SPACE / ESC basılı tut]  Atla";
        var lrt = skipLabel.rectTransform;
        lrt.anchorMin = new Vector2(0f, 0.25f);
        lrt.anchorMax = new Vector2(1f, 1f);
        lrt.offsetMin = lrt.offsetMax = Vector2.zero;

        Image barBg = CreateImage(skipGo.transform, "SkipBarBg", new Color(0.2f, 0.3f, 0.36f, 0.45f));
        var brt = barBg.rectTransform;
        brt.anchorMin = new Vector2(1f, 0f);
        brt.anchorMax = new Vector2(1f, 0f);
        brt.pivot = new Vector2(1f, 0f);
        brt.anchoredPosition = new Vector2(0f, 2f);
        brt.sizeDelta = new Vector2(210f, 4f);

        skipFillBar = CreateImage(barBg.transform, "SkipBarFill", new Color(0.24f, 0.79f, 0.91f, 0.95f));
        Stretch(skipFillBar.rectTransform);
        skipFillBar.type = Image.Type.Filled;
        skipFillBar.fillMethod = Image.FillMethod.Horizontal;
        skipFillBar.fillOrigin = 0;
        skipFillBar.fillAmount = 0f;
    }

    private void BuildSummaryPanel(Transform parent)
    {
        summaryPanel = new GameObject("SummaryPanel");
        summaryPanel.transform.SetParent(parent, false);
        var rootRt = summaryPanel.AddComponent<RectTransform>();
        Stretch(rootRt);

        Image card = CreateImage(summaryPanel.transform, "Card", new Color(0.025f, 0.038f, 0.065f, 0.96f));
        var crt = card.rectTransform;
        crt.anchorMin = crt.anchorMax = crt.pivot = new Vector2(0.5f, 0.5f);
        crt.sizeDelta = new Vector2(980f, 470f);
        card.raycastTarget = true;

        // İnce üst neon şerit
        Image accent = CreateImage(card.transform, "AccentLine", new Color(0.3f, 1f, 0.55f, 0.85f));
        var art = accent.rectTransform;
        art.anchorMin = new Vector2(0f, 1f);
        art.anchorMax = new Vector2(1f, 1f);
        art.pivot = new Vector2(0.5f, 1f);
        art.sizeDelta = new Vector2(0f, 4f);

        TMP_Text header = CreateText(card.transform, "Header", 26f, TextAlignmentOptions.Left, new Color(0.3f, 1f, 0.55f, 1f));
        header.text = "VERİ ÖZETİ  //  ZERO TRACE";
        header.characterSpacing = 3f;
        var hrt = header.rectTransform;
        hrt.anchorMin = new Vector2(0f, 1f);
        hrt.anchorMax = new Vector2(1f, 1f);
        hrt.pivot = new Vector2(0.5f, 1f);
        hrt.anchoredPosition = new Vector2(0f, -34f);
        hrt.sizeDelta = new Vector2(-88f, 40f);

        summaryBody = CreateText(card.transform, "Body", 28f, TextAlignmentOptions.TopLeft, new Color(0.84f, 0.94f, 0.92f, 1f));
        summaryBody.lineSpacing = 12f;
        var bodyRt = summaryBody.rectTransform;
        bodyRt.anchorMin = new Vector2(0f, 0f);
        bodyRt.anchorMax = new Vector2(1f, 1f);
        bodyRt.offsetMin = new Vector2(44f, 112f);
        bodyRt.offsetMax = new Vector2(-44f, -96f);

        // Devam düğmesi
        var btnGo = new GameObject("ContinueButton");
        btnGo.transform.SetParent(card.transform, false);
        var brt = btnGo.AddComponent<RectTransform>();
        brt.anchorMin = brt.anchorMax = brt.pivot = new Vector2(1f, 0f);
        brt.anchoredPosition = new Vector2(-44f, 32f);
        brt.sizeDelta = new Vector2(310f, 54f);
        var btnImg = btnGo.AddComponent<Image>();
        btnImg.color = new Color(0.11f, 0.34f, 0.28f, 0.95f);
        var btn = btnGo.AddComponent<Button>();
        btn.targetGraphic = btnImg;
        btn.onClick.AddListener(AdvanceSummary);

        TMP_Text btnLabel = CreateText(btnGo.transform, "Label", 22f, TextAlignmentOptions.Center, new Color(0.88f, 1f, 0.94f, 1f));
        btnLabel.text = "1. BÖLÜME BAŞLA";
        Stretch(btnLabel.rectTransform);

        summaryHint = CreateText(card.transform, "Hint", 20f, TextAlignmentOptions.Left, new Color(0.58f, 0.72f, 0.78f, 0.9f));
        var hintRt = summaryHint.rectTransform;
        hintRt.anchorMin = hintRt.anchorMax = hintRt.pivot = new Vector2(0f, 0f);
        hintRt.anchoredPosition = new Vector2(44f, 44f);
        hintRt.sizeDelta = new Vector2(460f, 34f);

        summaryPanel.SetActive(false);
    }

    // ------------------------------------------------------------------ yardımcılar

    /// <summary>Görseli ekranı tamamen kaplayacak boyut (en-boy oranı korunur).</summary>
    private Vector2 ArtSizeFor(Texture2D tex)
    {
        Vector2 canvasSize = canvas != null ? ((RectTransform)canvas.transform).rect.size : Vector2.zero;
        if (canvasSize.x <= 1f || canvasSize.y <= 1f)
            canvasSize = new Vector2(ReferenceWidth, ReferenceHeight);

        float imgAspect = tex != null && tex.height > 0 ? (float)tex.width / tex.height : (16f / 9f);
        float screenAspect = canvasSize.x / canvasSize.y;
        return screenAspect > imgAspect
            ? new Vector2(canvasSize.x, canvasSize.x / imgAspect)
            : new Vector2(canvasSize.y * imgAspect, canvasSize.y);
    }

    private void TriggerShake(float magnitude, float duration)
    {
        shakeMagnitude = magnitude;
        shakeDuration = duration;
        shakeTimer = duration;
    }

    private void SetFade(float a)
    {
        if (fadeCurtain == null) return;
        fadeCurtain.color = new Color(0.01f, 0.015f, 0.025f, Mathf.Clamp01(a));
    }

    private void SetTint(Color c)
    {
        if (tintOverlay != null) tintOverlay.color = c;
    }

    private void SetSubtitleVisible(bool visible)
    {
        if (subtitleText != null) subtitleText.enabled = visible;
        if (!visible && subtitleGroup != null) subtitleGroup.alpha = 0f;
    }

    private void SetMicroVisible(bool visible)
    {
        if (microText != null) microText.enabled = visible;
    }

    private RectTransform CreateBar(Transform parent, string name, bool top)
    {
        Image img = CreateImage(parent, name, new Color(0.015f, 0.02f, 0.035f, 0.98f));
        var rt = img.rectTransform;
        rt.anchorMin = top ? new Vector2(0f, 1f) : new Vector2(0f, 0f);
        rt.anchorMax = top ? new Vector2(1f, 1f) : new Vector2(1f, 0f);
        rt.pivot = top ? new Vector2(0.5f, 1f) : new Vector2(0.5f, 0f);
        rt.sizeDelta = new Vector2(0f, LetterboxHeight);
        rt.anchoredPosition = Vector2.zero;
        return rt;
    }

    private static Image CreateImage(Transform parent, string name, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    private static TMP_Text CreateText(Transform parent, string name, float fontSize, TextAlignmentOptions alignment, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        if (TMP_Settings.defaultFontAsset != null) tmp.font = TMP_Settings.defaultFontAsset;
        tmp.fontSize = fontSize;
        tmp.alignment = alignment;
        tmp.color = color;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static void Stretch(RectTransform rt, float padX = 0f, float padY = 0f)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(padX, padY);
        rt.offsetMax = new Vector2(-padX, -padY);
    }

    private static Texture2D BuildScanlineTexture()
    {
        var tex = new Texture2D(1, 4, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Repeat
        };
        tex.SetPixel(0, 0, new Color(0f, 0f, 0f, 0.85f));
        tex.SetPixel(0, 1, new Color(0f, 0f, 0f, 0f));
        tex.SetPixel(0, 2, new Color(0f, 0f, 0f, 0f));
        tex.SetPixel(0, 3, new Color(0f, 0f, 0f, 0f));
        tex.Apply();
        return tex;
    }

    private static Texture2D BuildBottomGradientTexture()
    {
        const int h = 64;
        var tex = new Texture2D(1, h, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        for (int y = 0; y < h; y++)
        {
            float k = 1f - (float)y / (h - 1); // altta 1, üstte 0
            float alpha = k * k * 0.88f;
            tex.SetPixel(0, y, new Color(0.01f, 0.015f, 0.03f, alpha));
        }
        tex.Apply();
        return tex;
    }

    private static float SmootherStep(float x)
    {
        x = Mathf.Clamp01(x);
        return x * x * x * (x * (x * 6f - 15f) + 10f);
    }

    private static float Smooth01(float x)
    {
        x = Mathf.Clamp01(x);
        return x * x * (3f - 2f * x);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => instance = null;
}
