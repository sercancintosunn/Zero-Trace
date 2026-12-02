using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>
/// Serial Cleaner tarzı asansörle bölüme giriş (ve görev sonunda aynı asansörle kaçış) ara sahnesi.
/// ExitDoor üzerine otomatik eklenir: kapının hemen arkasına asansör boşluğu, kabin, iç ışık ve
/// sürgülü kapı kanatlarını kurar.
///
/// Akış (Giriş):
///   1. Asansör kabini (oyuncu içindeyken) kuyudan aşağı inip tok bir frenle durur + "DING!".
///   2. Çelik kapılar iki yana açılır, kabin ışığı lobi zeminine vurur.
///   3. Oyuncu kabinden çıkıp başlangıç noktasına yürür (gerçek yürüme animasyonu, adım sesi ve tozu).
///   4. Kapılar arkasından kapanır, sinematik şeritler çekilir ve kontrol oyuncuya geçer.
///
/// E / Space / Enter / Esc ile giriş anında geçilebilir.
/// </summary>
public class ElevatorEntrance : MonoBehaviour
{
    public static ElevatorEntrance Instance { get; private set; }

    [Header("Zamanlama")]
    [SerializeField, Min(0.2f)] private float descendDuration = 1.05f;
    [SerializeField, Min(0.05f)] private float dingPause = 0.16f;
    [SerializeField, Min(0.15f)] private float doorSlideDuration = 0.45f;
    [SerializeField, Min(1f)] private float walkSpeed = 3.6f;
    [SerializeField, Min(1f)] private float shaftTravel = 4.4f;

    [Header("Konum")]
    [SerializeField] private float cabWallOffset = 1.55f;
    [SerializeField] private float stepOutDistance = 1.45f;
    [SerializeField] private float cabStandbyLight = 0.35f;
    [SerializeField] private float cabActiveLight = 1.15f;

    // Sahne ve bileşen referansları
    private DoorVisual doorVisual;
    private SpriteRenderer doorRenderer;
    private GameObject playerObj;
    private Rigidbody2D playerBody;
    private Collider2D playerCollider;
    private PlayerController playerController;
    private CharacterSpriteAnimator playerAnimator;
    private CameraFollow cameraFollow;

    // Oluşturulan asansör parçaları (domain reload'da korunmaları için serileştirilir)
    [SerializeField, HideInInspector] private bool built;
    [SerializeField, HideInInspector] private bool isVertical = true;
    [SerializeField, HideInInspector] private Vector2 outDir = Vector2.right;
    [SerializeField, HideInInspector] private Vector2 spawnPos;
    [SerializeField, HideInInspector] private Vector2 cabDockedPos;
    [SerializeField, HideInInspector] private Vector2 playerInsideOffset;
    [SerializeField, HideInInspector] private Transform cabTransform;
    [SerializeField, HideInInspector] private Transform cameraFocus;
    [SerializeField, HideInInspector] private SpriteRenderer topLeaf;
    [SerializeField, HideInInspector] private SpriteRenderer bottomLeaf;
    [SerializeField, HideInInspector] private SpriteRenderer doorwayThreshold;
    [SerializeField, HideInInspector] private SpriteRenderer indicatorLed;
    [SerializeField, HideInInspector] private Light2D cabLight;
    [SerializeField, HideInInspector] private Light2D spillLight;

    // Sinematik şeritler + geç ipucu
    [SerializeField, HideInInspector] private Canvas letterboxCanvas;
    [SerializeField, HideInInspector] private RectTransform topBar;
    [SerializeField, HideInInspector] private RectTransform bottomBar;
    [SerializeField, HideInInspector] private TMP_Text skipHint;
    private float barHeight = 46f;

    // Ses klipleri (Resources/Audio)
    private AudioClip sfxArrive;
    private AudioClip sfxDing;
    private AudioClip sfxDoors;

    // Durum
    private Coroutine activeRoutine;
    private Coroutine doorCloseRoutine;
    private bool playingIntro;
    private bool playingOutro;
    private float introStartTime;
    [SerializeField, HideInInspector] private Vector2 doorFullSize = new Vector2(1f, 2f);

    public bool IsPlaying => playingIntro || playingOutro;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Instance = null;

    private void Awake()
    {
        Instance = this;
        CacheRuntimeRefs();
    }

    private void OnEnable()
    {
        Instance = this;
        CacheRuntimeRefs();
    }

    private void OnDisable()
    {
        if (Instance == this) Instance = null;
    }

    private void CacheRuntimeRefs()
    {
        if (doorVisual == null) doorVisual = GetComponent<DoorVisual>();
        if (doorRenderer == null) doorRenderer = GetComponent<SpriteRenderer>();
        if (sfxArrive == null) sfxArrive = Resources.Load<AudioClip>("Audio/elevator_arrive");
        if (sfxDing == null) sfxDing = Resources.Load<AudioClip>("Audio/elevator_ding");
        if (sfxDoors == null) sfxDoors = Resources.Load<AudioClip>("Audio/elevator_doors");
        if (playerObj == null) playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null)
        {
            if (playerBody == null) playerBody = playerObj.GetComponent<Rigidbody2D>();
            if (playerCollider == null) playerCollider = playerObj.GetComponent<Collider2D>();
            if (playerController == null) playerController = playerObj.GetComponent<PlayerController>();
            if (playerAnimator == null) playerAnimator = playerObj.GetComponent<CharacterSpriteAnimator>();
        }
        if (cameraFollow == null) cameraFollow = FindAnyObjectByType<CameraFollow>();
    }

    private void Start()
    {
        // Tekrar Dene durumunda giriş oynamasa bile asansör kabini ve kuyusu kapının arkasında dursun.
        EnsureBuilt();
    }

    private void Update()
    {
        if (!playingIntro) return;
        // Brifingi kapatan E/Space basışı ilk çeyrek saniyede girişi yanlışlıkla atlamasın.
        if (Time.unscaledTime - introStartTime < 0.25f) return;

        Keyboard kb = Keyboard.current;
        if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame ||
                           kb.enterKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame))
        {
            SkipIntro();
        }
    }

    /// <summary>Brifing açıkken oyuncuyu ve kabini şimdiden hazırlar (arka planda lobide durmasın).</summary>
    public void PrepareForIntro()
    {
        EnsureBuilt();
        if (playerObj == null || cabTransform == null) return;

        Vector2 startCab = cabDockedPos + Vector2.up * shaftTravel;
        cabTransform.position = startCab;
        SetDoorOpen(0f);
        SetLights(cabActiveLight, 0f);
        SetIndicator(new Color(0.98f, 0.55f, 0.1f));

        LockPlayer(true);
        MovePlayerImmediate(startCab + playerInsideOffset, CharacterSpriteAnimator.Direction.East);

        if (cameraFocus != null && cameraFollow != null)
        {
            cameraFocus.position = (Vector2)transform.position + outDir * 0.8f;
            cameraFollow.SetOverrideTarget(cameraFocus, snap: true);
        }
        SetLetterbox(0f, showSkip: false);
    }

    /// <summary>Bölüm giriş asansör animasyonunu başlatır.</summary>
    public void PlayIntro()
    {
        EnsureBuilt();
        if (playerObj == null || cabTransform == null)
        {
            GameManager.Instance?.FinishIntro();
            return;
        }

        if (activeRoutine != null) StopCoroutine(activeRoutine);
        playingIntro = true;
        playingOutro = false;
        introStartTime = Time.unscaledTime;
        activeRoutine = StartCoroutine(IntroRoutine());
    }

    /// <summary>Görev bitiminde asansöre binip yükselerek kaçış animasyonunu başlatır.</summary>
    public void PlayOutro()
    {
        EnsureBuilt();
        if (playingOutro) return;
        if (playerObj == null || cabTransform == null)
        {
            AudioManager.Play(SfxId.DoorOpen);
            GameManager.Instance?.CompleteLevel();
            return;
        }

        if (activeRoutine != null) StopCoroutine(activeRoutine);
        if (doorCloseRoutine != null) StopCoroutine(doorCloseRoutine);
        playingIntro = false;
        playingOutro = true;
        GameManager.Instance?.BeginOutro();
        activeRoutine = StartCoroutine(OutroRoutine());
    }

    /// <summary>Giriş animasyonunu temizce atlar ve oyuncuyu hemen başlangıç noktasına koyar.</summary>
    public void SkipIntro()
    {
        if (!playingIntro) return;
        if (activeRoutine != null) StopCoroutine(activeRoutine);
        if (doorCloseRoutine != null) StopCoroutine(doorCloseRoutine);
        activeRoutine = null;
        doorCloseRoutine = null;
        playingIntro = false;

        cabTransform.position = cabDockedPos;
        SetDoorOpen(0f);
        SetLights(cabStandbyLight, 0f);
        SetIndicator(new Color(0.55f, 0.97f, 0.83f));

        MovePlayerImmediate(spawnPos, CharacterSpriteAnimator.Direction.South);
        LockPlayer(false);
        SetLetterbox(0f, showSkip: false);

        if (cameraFollow != null) cameraFollow.ClearOverrideTarget(snap: false);
        GameManager.Instance?.FinishIntro();
    }

    // ------------------------------------------------------------------ giriş akışı

    private IEnumerator IntroRoutine()
    {
        Vector2 startCab = cabDockedPos + Vector2.up * shaftTravel;
        Vector2 doorPos = transform.position;
        Vector2 doorwayFront = doorPos + outDir * stepOutDistance;

        cabTransform.position = startCab;
        SetDoorOpen(0f);
        SetLights(cabActiveLight, 0f);
        SetIndicator(new Color(0.98f, 0.55f, 0.1f));

        LockPlayer(true);
        MovePlayerImmediate(startCab + playerInsideOffset, OutwardDirection());

        if (cameraFocus != null && cameraFollow != null)
        {
            cameraFocus.position = doorPos + outDir * 0.8f;
            cameraFollow.SetOverrideTarget(cameraFocus, snap: true);
        }
        SetLetterbox(1f, showSkip: true);

        // 1. Asansör kabini kuyudan aşağı inip tok frenle durur.
        AudioManager.PlayClip(sfxArrive, 0.72f, 1f);
        for (float t = 0f; t < descendDuration; t += Time.deltaTime)
        {
            float k = Mathf.Clamp01(t / descendDuration);
            float ease = 1f - Mathf.Pow(1f - k, 3f);
            // Durmaya çok yakın hafif mekanik yaylanma
            float settle = k > 0.88f ? Mathf.Sin(((k - 0.88f) / 0.12f) * Mathf.PI) * -0.05f : 0f;
            Vector2 pos = Vector2.Lerp(startCab, cabDockedPos, ease) + Vector2.up * settle;
            cabTransform.position = pos;
            MovePlayerImmediate(pos + playerInsideOffset, OutwardDirection());
            yield return null;
        }
        cabTransform.position = cabDockedPos;
        MovePlayerImmediate(cabDockedPos + playerInsideOffset, OutwardDirection());
        GameFeel.Shake(0.16f);

        // 2. Varış zili ("DING!") + gösterge ışığı yeşile/camgöbeğine döner.
        AudioManager.PlayClip(sfxDing, 0.78f, 1f);
        SetIndicator(new Color(0.55f, 0.97f, 0.83f));
        yield return new WaitForSeconds(dingPause);

        // 3. Çelik kapılar iki yana kayarak açılır, kabin ışığı lobiye taşar.
        AudioManager.PlayClip(sfxDoors, 0.68f, 1f);
        for (float t = 0f; t < doorSlideDuration; t += Time.deltaTime)
        {
            float k = SmoothStep01(t / doorSlideDuration);
            SetDoorOpen(k);
            SetLights(cabActiveLight, k * 1.1f);
            yield return null;
        }
        SetDoorOpen(1f);
        SetLights(cabActiveLight, 1.1f);

        // Kamera artık oyuncuyu yumuşakça takip edebilir.
        if (cameraFollow != null) cameraFollow.ClearOverrideTarget(snap: false);

        // 4. Oyuncu kabinden çıkıp koridora adım atar, sonra doğuş noktasına yürür.
        yield return WalkPlayerSegment(cabDockedPos + playerInsideOffset, doorwayFront);

        // Oyuncu eşiği geçer geçmez kapılar arkasından kapanmaya başlar.
        doorCloseRoutine = StartCoroutine(CloseDoorsRoutine());

        if (Vector2.Distance(doorwayFront, spawnPos) > 0.15f)
            yield return WalkPlayerSegment(doorwayFront, spawnPos);

        if (playerAnimator != null)
        {
            playerAnimator.ScriptedVelocity = null;
            playerAnimator.SetFacing(CharacterSpriteAnimator.Direction.South);
        }

        // 5. Sinematik şeritler yumuşakça çekilir ve kontrol oyuncuya geçer.
        const float fadeOut = 0.24f;
        for (float t = 0f; t < fadeOut; t += Time.deltaTime)
        {
            SetLetterbox(1f - SmoothStep01(t / fadeOut), showSkip: false);
            yield return null;
        }
        SetLetterbox(0f, showSkip: false);

        MovePlayerImmediate(spawnPos, CharacterSpriteAnimator.Direction.South);
        LockPlayer(false);
        playingIntro = false;
        activeRoutine = null;

        GameManager.Instance?.FinishIntro();
    }

    // ------------------------------------------------------------------ kaçış akışı

    private IEnumerator OutroRoutine()
    {
        Vector2 doorPos = transform.position;
        Vector2 doorwayFront = doorPos + outDir * 1.15f;
        Vector2 insidePos = cabDockedPos + playerInsideOffset;

        LockPlayer(true);
        if (cameraFocus != null && cameraFollow != null)
        {
            cameraFocus.position = doorPos + outDir * 0.4f;
            cameraFollow.SetOverrideTarget(cameraFocus, snap: false);
        }

        // Sinematik şeritler girer + kapılar açılır.
        AudioManager.PlayClip(sfxDoors, 0.72f, 1.05f);
        for (float t = 0f; t < doorSlideDuration; t += Time.deltaTime)
        {
            float k = SmoothStep01(t / doorSlideDuration);
            SetLetterbox(k, showSkip: false);
            SetDoorOpen(k);
            SetLights(Mathf.Lerp(cabStandbyLight, cabActiveLight, k), k * 1.15f);
            yield return null;
        }
        SetLetterbox(1f, showSkip: false);
        SetDoorOpen(1f);
        SetLights(cabActiveLight, 1.15f);

        // Oyuncu önce eşik önüne, sonra asansörün içine yürür.
        Vector2 cur = playerObj.transform.position;
        if (Vector2.Distance(cur, doorwayFront) > 0.15f)
            yield return WalkPlayerSegment(cur, doorwayFront);
        yield return WalkPlayerSegment(doorwayFront, insidePos);

        // Kapıya dönüp beklesin.
        MovePlayerImmediate(insidePos, OutwardDirection());
        yield return new WaitForSeconds(0.12f);

        // Kapılar kapanır.
        AudioManager.PlayClip(sfxDoors, 0.65f, 0.92f);
        for (float t = 0f; t < doorSlideDuration; t += Time.deltaTime)
        {
            float k = 1f - SmoothStep01(t / doorSlideDuration);
            SetDoorOpen(k);
            SetLights(cabActiveLight, k * 1.15f);
            yield return null;
        }
        SetDoorOpen(0f);
        SetLights(cabActiveLight, 0f);

        // Ding + kabin yukarı doğru hızlanarak uzaklaşır!
        SetIndicator(new Color(0.98f, 0.55f, 0.1f));
        AudioManager.PlayClip(sfxDing, 0.65f, 1.12f);
        yield return new WaitForSeconds(0.12f);

        GameFeel.Shake(0.14f);
        AudioManager.PlayClip(sfxArrive, 0.7f, 1.18f);
        Vector2 endCab = cabDockedPos + Vector2.up * shaftTravel;
        const float ascendDuration = 0.85f;
        for (float t = 0f; t < ascendDuration; t += Time.deltaTime)
        {
            float k = Mathf.Clamp01(t / ascendDuration);
            float ease = k * k * k;
            Vector2 pos = Vector2.Lerp(cabDockedPos, endCab, ease);
            cabTransform.position = pos;
            MovePlayerImmediate(pos + playerInsideOffset, OutwardDirection());
            yield return null;
        }

        SetLetterbox(0f, showSkip: false);
        playingOutro = false;
        activeRoutine = null;
        GameManager.Instance?.CompleteLevel();
    }

    private IEnumerator CloseDoorsRoutine()
    {
        AudioManager.PlayClip(sfxDoors, 0.52f, 0.9f);
        for (float t = 0f; t < doorSlideDuration; t += Time.deltaTime)
        {
            float k = 1f - SmoothStep01(t / doorSlideDuration);
            SetDoorOpen(k);
            SetLights(Mathf.Lerp(cabStandbyLight, cabActiveLight, k), k * 1.1f);
            yield return null;
        }
        SetDoorOpen(0f);
        SetLights(cabStandbyLight, 0f);
        doorCloseRoutine = null;
    }

    // ------------------------------------------------------------------ hareket ve kurulum yardımcıları

    private IEnumerator WalkPlayerSegment(Vector2 from, Vector2 to)
    {
        float dist = Vector2.Distance(from, to);
        if (dist < 0.01f) yield break;

        Vector2 dir = (to - from) / dist;
        float duration = dist / walkSpeed;
        float stepAccum = 0.35f;
        Vector2 prev = from;

        if (playerAnimator != null) playerAnimator.ScriptedVelocity = dir * walkSpeed;

        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            float k = Mathf.Clamp01(t / duration);
            Vector2 pos = Vector2.Lerp(from, to, k);
            playerObj.transform.position = new Vector3(pos.x, pos.y, playerObj.transform.position.z);
            if (playerBody != null) playerBody.position = pos;

            stepAccum += Vector2.Distance(pos, prev);
            prev = pos;
            if (stepAccum >= 0.55f)
            {
                stepAccum = 0f;
                AudioManager.Play(SfxId.Step, 0.48f, 1f);
                Fx.Dust(new Vector3(pos.x, pos.y - 0.4f, 0f), new Color(0.75f, 0.8f, 0.85f, 0.55f), 2);
            }
            yield return null;
        }

        playerObj.transform.position = new Vector3(to.x, to.y, playerObj.transform.position.z);
        if (playerBody != null) playerBody.position = to;
        if (playerAnimator != null) playerAnimator.ScriptedVelocity = Vector2.zero;
    }

    private void MovePlayerImmediate(Vector2 pos, CharacterSpriteAnimator.Direction facing)
    {
        if (playerObj == null) return;
        playerObj.transform.position = new Vector3(pos.x, pos.y, playerObj.transform.position.z);
        if (playerBody != null)
        {
            playerBody.position = pos;
            playerBody.linearVelocity = Vector2.zero;
        }
        if (playerAnimator != null)
        {
            playerAnimator.ScriptedVelocity = Vector2.zero;
            playerAnimator.SetFacing(facing);
        }
    }

    private void LockPlayer(bool locked)
    {
        if (playerController != null) playerController.CanMove = !locked;
        if (playerCollider != null) playerCollider.enabled = !locked;
        if (playerBody != null)
        {
            playerBody.linearVelocity = Vector2.zero;
            playerBody.simulated = !locked;
        }
        if (!locked && playerAnimator != null) playerAnimator.ScriptedVelocity = null;
    }

    private CharacterSpriteAnimator.Direction OutwardDirection()
    {
        if (Mathf.Abs(outDir.x) >= Mathf.Abs(outDir.y))
            return outDir.x >= 0f ? CharacterSpriteAnimator.Direction.East : CharacterSpriteAnimator.Direction.West;
        return outDir.y >= 0f ? CharacterSpriteAnimator.Direction.North : CharacterSpriteAnimator.Direction.South;
    }

    private void EnsureBuilt()
    {
        CacheRuntimeRefs();
        if (built) return;
        built = true;

        if (playerObj != null) spawnPos = playerObj.transform.position;

        isVertical = doorVisual != null ? doorVisual.IsVertical : true;
        Vector2 doorPos = transform.position;
        if (doorRenderer != null)
            doorFullSize = doorRenderer.drawMode == SpriteDrawMode.Tiled ? doorRenderer.size : (Vector2)doorRenderer.bounds.size;

        // Çıkış yönü: kapıdan oyuncunun doğuş noktasına bakan ana eksen.
        if (isVertical)
            outDir = (spawnPos.x >= doorPos.x) ? Vector2.right : Vector2.left;
        else
            outDir = (spawnPos.y >= doorPos.y) ? Vector2.up : Vector2.down;

        cabDockedPos = doorPos - outDir * cabWallOffset;
        playerInsideOffset = new Vector2(outDir.x * -0.06f, -0.18f);

        Material litMat = doorRenderer != null ? doorRenderer.sharedMaterial : null;
        Sprite cabSprite = Resources.Load<Sprite>("Art/elevator_cab");
        Sprite shaftSprite = Resources.Load<Sprite>("Art/elevator_shaft");

        // Ana kök nesne (sahne düzeni temiz kalsın)
        var root = new GameObject("ElevatorRig");
        root.transform.position = Vector3.zero;

        // Kamera odak noktası
        var focusGo = new GameObject("ElevatorCameraFocus");
        focusGo.transform.SetParent(root.transform, false);
        focusGo.transform.position = doorPos + outDir * 0.8f;
        cameraFocus = focusGo.transform;

        // 1. Dikey asansör boşluğu (kuyusu)
        var shaftGo = new GameObject("ElevatorShaft");
        shaftGo.transform.SetParent(root.transform, false);
        shaftGo.transform.position = cabDockedPos;
        var shaftSr = shaftGo.AddComponent<SpriteRenderer>();
        shaftSr.sprite = shaftSprite != null ? shaftSprite : Fx.Pixel;
        if (litMat != null) shaftSr.sharedMaterial = litMat;
        shaftSr.sortingOrder = -9;
        if (shaftSprite != null)
        {
            shaftSr.drawMode = SpriteDrawMode.Tiled;
            shaftSr.size = new Vector2(2f, 18f);
        }
        else
        {
            shaftGo.transform.localScale = new Vector3(2f * 32f, 18f * 32f, 1f);
            shaftSr.color = new Color(0.05f, 0.06f, 0.09f);
        }

        // 2. Asansör kabini
        var cabGo = new GameObject("ElevatorCab");
        cabGo.transform.SetParent(root.transform, false);
        cabGo.transform.position = cabDockedPos;
        cabTransform = cabGo.transform;
        var cabSr = cabGo.AddComponent<SpriteRenderer>();
        cabSr.sprite = cabSprite != null ? cabSprite : Fx.Pixel;
        if (litMat != null) cabSr.sharedMaterial = litMat;
        cabSr.sortingOrder = -4;
        if (cabSprite != null)
        {
            cabSr.flipX = outDir == Vector2.left;
        }
        else
        {
            cabSr.drawMode = SpriteDrawMode.Tiled;
            cabSr.size = new Vector2(2f, 3f);
            cabSr.color = new Color(0.18f, 0.22f, 0.3f);
        }

        // Kabin içi soğuk camgöbeği 2D ışık
        cabLight = CreatePointLight(cabGo.transform, "CabLight", new Vector2(0f, 0.35f),
            new Color(0.55f, 0.96f, 1f), cabStandbyLight, 0.45f, 3.3f);

        // Kapı açılınca lobiye taşan ışık
        spillLight = CreatePointLight(root.transform, "DoorSpillLight", doorPos + outDir * 0.45f,
            new Color(0.5f, 0.95f, 1f), 0f, 0.3f, 3.0f);

        // Kapı üstü durum LED'i
        var ledGo = new GameObject("ElevatorIndicator");
        ledGo.transform.SetParent(root.transform, false);
        ledGo.transform.position = doorPos + (isVertical ? new Vector2(outDir.x * 0.18f, doorFullSize.y * 0.5f + 0.14f)
                                                         : new Vector2(0f, -outDir.y * 0.18f + 0.35f));
        ledGo.transform.localScale = new Vector3(4f, 3f, 1f);
        indicatorLed = ledGo.AddComponent<SpriteRenderer>();
        indicatorLed.sprite = Fx.Pixel;
        indicatorLed.sortingOrder = 4;
        indicatorLed.color = new Color(0.55f, 0.97f, 0.83f);

        // 3. Kapı açılınca dış duvar şeridini örten çelik eşik köprüsü (Wall=0 üstünde, kapı=3 altında)
        var threshGo = new GameObject("DoorwayThreshold");
        threshGo.transform.SetParent(root.transform, false);
        threshGo.transform.position = doorPos - outDir * 0.46f;
        Vector2 threshSize = isVertical ? new Vector2(0.76f, Mathf.Max(1.6f, doorFullSize.y - 0.16f))
                                        : new Vector2(Mathf.Max(1.6f, doorFullSize.x - 0.16f), 0.76f);
        threshGo.transform.localScale = new Vector3(threshSize.x * 32f, threshSize.y * 32f, 1f);
        doorwayThreshold = threshGo.AddComponent<SpriteRenderer>();
        doorwayThreshold.sprite = Fx.Pixel;
        if (litMat != null) doorwayThreshold.sharedMaterial = litMat;
        doorwayThreshold.sortingOrder = 1;
        doorwayThreshold.color = new Color(0.12f, 0.13f, 0.21f, 1f);
        doorwayThreshold.enabled = false;

        // 4. Hareketli sürgülü kapı kanatları (ExitDoor görselinin birebir aynısı)
        topLeaf = CreateDoorLeaf(root.transform, "DoorLeafA", litMat);
        bottomLeaf = CreateDoorLeaf(root.transform, "DoorLeafB", litMat);
        SetDoorOpen(0f);

        // 5. Sinematik siyah şeritler + atla ipucu
        BuildLetterbox();
    }

    private SpriteRenderer CreateDoorLeaf(Transform parent, string name, Material mat)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var sr = go.AddComponent<SpriteRenderer>();
        if (doorRenderer != null)
        {
            sr.sprite = doorRenderer.sprite;
            sr.color = doorRenderer.color;
            sr.sortingLayerID = doorRenderer.sortingLayerID;
            sr.sortingOrder = doorRenderer.sortingOrder;
        }
        if (mat != null) sr.sharedMaterial = mat;
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.enabled = false;
        return sr;
    }

    private static Light2D CreatePointLight(Transform parent, string name, Vector2 localPos,
        Color color, float intensity, float innerR, float outerR)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(localPos.x, localPos.y, 0f);
        var l = go.AddComponent<Light2D>();
        l.lightType = Light2D.LightType.Point;
        l.color = color;
        l.intensity = intensity;
        l.pointLightInnerRadius = innerR;
        l.pointLightOuterRadius = outerR;
        l.falloffIntensity = 0.58f;
        return l;
    }

    private void SetDoorOpen(float open01)
    {
        bool animating = open01 > 0.001f;
        if (doorRenderer != null) doorRenderer.enabled = !animating;
        if (doorwayThreshold != null) doorwayThreshold.enabled = animating;
        if (topLeaf == null || bottomLeaf == null) return;

        topLeaf.enabled = animating;
        bottomLeaf.enabled = animating;
        if (!animating) return;

        Vector2 doorPos = transform.position;
        if (isVertical)
        {
            float half = doorFullSize.y * 0.5f;
            float leafH = Mathf.Lerp(half, 0.08f, open01);
            topLeaf.size = new Vector2(doorFullSize.x, leafH);
            bottomLeaf.size = new Vector2(doorFullSize.x, leafH);
            topLeaf.transform.position = doorPos + new Vector2(0f, half - leafH * 0.5f);
            bottomLeaf.transform.position = doorPos + new Vector2(0f, -half + leafH * 0.5f);
        }
        else
        {
            float half = doorFullSize.x * 0.5f;
            float leafW = Mathf.Lerp(half, 0.08f, open01);
            topLeaf.size = new Vector2(leafW, doorFullSize.y);
            bottomLeaf.size = new Vector2(leafW, doorFullSize.y);
            topLeaf.transform.position = doorPos + new Vector2(-half + leafW * 0.5f, 0f);
            bottomLeaf.transform.position = doorPos + new Vector2(half - leafW * 0.5f, 0f);
        }
    }

    private void SetLights(float cabIntensity, float spillIntensity)
    {
        if (cabLight != null) cabLight.intensity = cabIntensity;
        if (spillLight != null) spillLight.intensity = spillIntensity;
    }

    private void SetIndicator(Color c)
    {
        if (indicatorLed != null) indicatorLed.color = c;
    }

    private void BuildLetterbox()
    {
        var canvasGo = new GameObject("ElevatorLetterbox");
        canvasGo.transform.SetParent(transform, false);
        letterboxCanvas = canvasGo.AddComponent<Canvas>();
        letterboxCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        letterboxCanvas.sortingOrder = 5;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        topBar = CreateBar(canvasGo.transform, "TopBar", true);
        bottomBar = CreateBar(canvasGo.transform, "BottomBar", false);

        var hintGo = new GameObject("SkipHint");
        hintGo.transform.SetParent(bottomBar, false);
        var rt = hintGo.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 0.5f);
        rt.anchorMax = new Vector2(1f, 0.5f);
        rt.pivot = new Vector2(1f, 0.5f);
        rt.anchoredPosition = new Vector2(-28f, 0f);
        rt.sizeDelta = new Vector2(300f, 36f);
        skipHint = hintGo.AddComponent<TextMeshProUGUI>();
        skipHint.text = "[SPACE / E] geç";
        skipHint.fontSize = 18f;
        skipHint.alignment = TextAlignmentOptions.Right;
        skipHint.color = new Color(0.75f, 0.85f, 0.92f, 0.72f);
        skipHint.raycastTarget = false;

        SetLetterbox(0f, showSkip: false);
    }

    private RectTransform CreateBar(Transform parent, string name, bool top)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = top ? new Vector2(0f, 1f) : new Vector2(0f, 0f);
        rt.anchorMax = top ? new Vector2(1f, 1f) : new Vector2(1f, 0f);
        rt.pivot = top ? new Vector2(0.5f, 1f) : new Vector2(0.5f, 0f);
        rt.sizeDelta = new Vector2(0f, 0f);
        rt.anchoredPosition = Vector2.zero;
        var img = go.AddComponent<Image>();
        img.color = new Color(0.03f, 0.04f, 0.06f, 0.96f);
        img.raycastTarget = false;
        return rt;
    }

    private void SetLetterbox(float amount01, bool showSkip)
    {
        if (letterboxCanvas == null) return;
        bool visible = amount01 > 0.001f;
        if (letterboxCanvas.enabled != visible) letterboxCanvas.enabled = visible;
        float h = barHeight * Mathf.Clamp01(amount01);
        if (topBar != null) topBar.sizeDelta = new Vector2(0f, h);
        if (bottomBar != null) bottomBar.sizeDelta = new Vector2(0f, h);
        if (skipHint != null) skipHint.gameObject.SetActive(showSkip && amount01 > 0.5f);
    }

    private static float SmoothStep01(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t * (3f - 2f * t);
    }
}
