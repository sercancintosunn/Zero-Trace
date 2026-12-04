using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Lazer bariyeri: yayıcıdan (-transform.up yönünde) karşı duvara uzanan güvenlik ışını.
/// Belirli bir ritimle açılıp kapanabilir ya da sürekli açık kalabilir; şalterle (LaserSwitch)
/// gücü kesilip yeniden verilebilir.
/// Oyuncu açık ışına değerse alarm verir (doğrudan yakalanma değil). Muhafızlar etkilenmez.
/// </summary>
public class LaserBarrier : MonoBehaviour, IDetector
{
    private const float WarningDuration = 0.4f;
    private const float AlarmCooldownDuration = 2f;

    private static Material sharedBeamMaterial;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => sharedBeamMaterial = null;

    [Header("Ritim")]
    [Tooltip("İşaretliyse lazer güç verildiği sürece hiç kapanmadan yanar.")]
    [SerializeField] private bool alwaysOn;
    [Tooltip("Işının açık kaldığı süre (saniye).")]
    [SerializeField, Min(0.2f)] private float onDuration = 2.2f;
    [Tooltip("Işının kapalı kaldığı süre (saniye).")]
    [SerializeField, Min(0.2f)] private float offDuration = 1.8f;
    [Tooltip("İlk açılmadan önce bekleme süresi (saniye). Lazerleri faz kaydırmak için.")]
    [SerializeField, Min(0f)] private float startDelay;
    [Tooltip("Lazerin başlangıçta gücü açık mı (şalterler bu durumu değiştirir).")]
    [SerializeField] private bool powered = true;

    [Header("Geometri ve görünüm")]
    [Tooltip("Karşı duvar bulunamazsa ışının en fazla uzayacağı mesafe.")]
    [SerializeField, Min(0.5f)] private float maxLength = 18f;
    [Tooltip("Yayıcı merkezinden ışının başladığı uzaklık (namlu ucu).")]
    [SerializeField, Min(0f)] private float beamStartOffset = 0.34f;
    [SerializeField, Min(0.02f)] private float beamWidth = 0.14f;
    [SerializeField] private Color beamColor = new Color(1f, 0.18f, 0.18f, 0.95f);
    [SerializeField] private Color coreColor = new Color(1f, 0.85f, 0.82f, 1f);
    [SerializeField] private Color warningColor = new Color(1f, 0.4f, 0.25f, 0.55f);

    private readonly RaycastHit2D[] rayHits = new RaycastHit2D[12];
    private ContactFilter2D wallFilter = new ContactFilter2D { useTriggers = false };

    private Rigidbody2D playerBody;
    private PlayerHiding playerHiding;
    private float playerRadius = 0.32f;

    private SpriteRenderer emitterRenderer;
    private SpriteRenderer outerBeam;
    private SpriteRenderer coreBeam;
    private Light2D beamLight;

    private Vector2 beamStart;
    private Vector2 beamEnd;
    private float beamLength;

    private float cycleElapsed;
    private float alarmCooldown;
    private float alertTimer;
    private bool wasBeamActive;
    private bool warningSoundPlayed;

    /// <summary>Şalter / devre tarafından güç veriliyor mu?</summary>
    public bool IsPowered => powered;

    /// <summary>Işın şu an aktif ve ihlal tetikleyebilir durumda mı?</summary>
    public bool IsBeamActive { get; private set; }

    /// <summary>Açılmadan ya da kapanmadan önceki 0,4 sn uyarı aşamasında mı?</summary>
    public bool IsWarning { get; private set; }

    public float Detection => IsAlerted ? 1f : 0f;
    public bool IsAlerted => alertTimer > 0f;
    public bool IsSearching => false;

    private void Awake()
    {
        emitterRenderer = GetComponent<SpriteRenderer>();
        beamLight = GetComponentInChildren<Light2D>();
        CreateBeamVisuals();

        GameObject player = GameObject.FindWithTag("Player");
        if (player != null)
        {
            playerBody = player.GetComponent<Rigidbody2D>();
            playerHiding = player.GetComponent<PlayerHiding>();
            if (player.TryGetComponent(out CircleCollider2D circle))
            {
                float scale = Mathf.Max(player.transform.lossyScale.x, player.transform.lossyScale.y);
                playerRadius = circle.radius * scale;
            }
        }

        cycleElapsed = -startDelay;
        UpdateBeamGeometry();
        EvaluateRhythm(0f, playAudio: false);
        ApplyVisuals();
    }

    private void OnEnable() => SecurityEvents.PlayerCaught += ResetTransientState;

    private void OnDisable() => SecurityEvents.PlayerCaught -= ResetTransientState;

    /// <summary>
    /// Lazerin gücünü açar ya da keser (LaserSwitch çağırır).
    /// Yakalanınca sıfırlanmaz.
    /// </summary>
    public void SetPowered(bool isPowered)
    {
        if (powered == isPowered) return;
        powered = isPowered;
        warningSoundPlayed = false;

        if (powered)
        {
            // Güç geri geldiğinde oyuncu hemen sürpriz yemesin diye ritimli lazer kapalı faza geçer.
            cycleElapsed = alwaysOn ? 0f : onDuration;
        }

        EvaluateRhythm(0f, playAudio: false);
        ApplyVisuals();
    }

    private void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        if (alarmCooldown > 0f) alarmCooldown -= dt;
        if (alertTimer > 0f) alertTimer -= dt;

        UpdateBeamGeometry();
        EvaluateRhythm(dt, playAudio: true);
        CheckPlayerBreach();
    }

    private void LateUpdate()
    {
        ApplyVisuals();
    }

    private void EvaluateRhythm(float dt, bool playAudio)
    {
        if (!powered)
        {
            IsBeamActive = false;
            IsWarning = false;
            wasBeamActive = false;
            warningSoundPlayed = false;
            return;
        }

        if (alwaysOn)
        {
            IsBeamActive = true;
            IsWarning = false;
            wasBeamActive = true;
            return;
        }

        cycleElapsed += dt;
        float period = Mathf.Max(0.2f, onDuration + offDuration);
        bool active;
        bool warning;

        if (cycleElapsed < 0f)
        {
            // Başlangıç gecikmesi: kapalı başlar, son 0.4 sn'de yanıp sönerek uyarır.
            active = false;
            warning = -cycleElapsed <= WarningDuration;
        }
        else
        {
            float phase = Mathf.Repeat(cycleElapsed, period);
            if (phase < onDuration)
            {
                active = true;
                warning = (onDuration - phase) <= WarningDuration;
            }
            else
            {
                active = false;
                warning = (period - phase) <= WarningDuration;
            }
        }

        IsBeamActive = active;
        IsWarning = warning;

        if (playAudio && GameManager.InputAllowed)
        {
            if (active != wasBeamActive)
            {
                AudioManager.PlayAt(SfxId.MotionTick, transform.position, 0.32f, active ? 1.35f : 0.72f);
                warningSoundPlayed = false;
            }
            else if (!active && warning && !warningSoundPlayed)
            {
                AudioManager.PlayAt(SfxId.MotionTick, transform.position, 0.22f, 1.05f);
                warningSoundPlayed = true;
            }
        }

        wasBeamActive = active;
    }

    private void CheckPlayerBreach()
    {
        if (!IsBeamActive || alarmCooldown > 0f || playerBody == null) return;
        if (CheckpointManager.PlayerProtected) return;
        if (playerHiding != null && playerHiding.IsHidden) return;
        if (!GameManager.InputAllowed) return;

        float dist = DistancePointToSegment(playerBody.position, beamStart, beamEnd);
        float hitRadius = playerRadius * 0.8f + beamWidth * 0.5f;
        if (dist > hitRadius) return;

        alarmCooldown = AlarmCooldownDuration;
        alertTimer = AlarmCooldownDuration;
        SecurityEvents.RaiseAlarm(playerBody.position);
        ScreenMessage.Show("LAZER İHLALİ!", new Color(1f, 0.28f, 0.28f), 2f);
        AudioManager.PlayAt(SfxId.MotionTick, playerBody.position, 0.75f, 1.6f);
        GameFeel.Shake(0.12f);
    }

    private void UpdateBeamGeometry()
    {
        Vector2 dir = -transform.up;
        beamStart = (Vector2)transform.position + dir * beamStartOffset;
        beamLength = maxLength;

        int count = Physics2D.Raycast(beamStart, dir, wallFilter, rayHits, maxLength);
        for (int i = 0; i < count; i++)
        {
            Collider2D hit = rayHits[i].collider;
            if (hit == null || hit.transform == transform || hit.transform.IsChildOf(transform)) continue;
            if (GameLayers.IsFurniture(hit)) continue;

            // Muhafız ve oyuncu ışını fiziksel olarak kesmez.
            Rigidbody2D hitBody = hit.attachedRigidbody;
            if (hitBody != null && hitBody.bodyType == RigidbodyType2D.Dynamic) continue;

            beamLength = Mathf.Max(0.05f, rayHits[i].distance);
            break;
        }

        beamEnd = beamStart + dir * beamLength;
    }

    private void CreateBeamVisuals()
    {
        // Işın kendi ışığını saçtığı için 2D aydınlatmadan etkilenmeyen standart Sprite materyali kullanılır.
        if (sharedBeamMaterial == null)
        {
            var unlitShader = Shader.Find("Sprites/Default");
            if (unlitShader != null) sharedBeamMaterial = new Material(unlitShader);
        }

        outerBeam = CreateBeamStrip("BeamOuter", sharedBeamMaterial, 6);
        coreBeam = CreateBeamStrip("BeamCore", sharedBeamMaterial, 7);

        if (beamLight == null)
        {
            var lightGo = new GameObject("LaserLight");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = new Vector3(0f, -0.55f, 0f);
            beamLight = lightGo.AddComponent<Light2D>();
            beamLight.lightType = Light2D.LightType.Point;
            beamLight.color = new Color(1f, 0.2f, 0.2f);
            beamLight.intensity = 0.85f;
            beamLight.pointLightInnerRadius = 0.2f;
            beamLight.pointLightOuterRadius = 2.4f;
            beamLight.falloffIntensity = 0.65f;
        }
    }

    private SpriteRenderer CreateBeamStrip(string childName, Material mat, int sortingOrder)
    {
        var go = new GameObject(childName);
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Fx.Pixel;
        if (mat != null) sr.sharedMaterial = mat;
        sr.sortingOrder = sortingOrder;
        return sr;
    }

    private void ApplyVisuals()
    {
        if (outerBeam == null || coreBeam == null) return;

        bool visible = powered && (IsBeamActive || IsWarning);
        float blink = Mathf.Repeat(Time.time * 18f, 1f) < 0.5f ? 1f : 0.2f;
        float pulse = 0.9f + 0.1f * Mathf.Sin(Time.time * 14f);

        outerBeam.enabled = visible;
        coreBeam.enabled = visible && IsBeamActive;

        if (visible)
        {
            float midY = -(beamStartOffset + beamLength * 0.5f);
            float w = IsBeamActive ? beamWidth : beamWidth * 0.55f;

            // Fx.Pixel 1/32 birimlik kare: dünya boyu için 32 ile çarpılır.
            outerBeam.transform.localPosition = new Vector3(0f, midY, 0f);
            outerBeam.transform.localScale = new Vector3(w * 32f, beamLength * 32f, 1f);

            Color outerCol = IsBeamActive ? beamColor : warningColor;
            outerCol.a *= IsWarning ? blink : pulse;
            outerBeam.color = outerCol;

            if (IsBeamActive)
            {
                coreBeam.transform.localPosition = new Vector3(0f, midY, 0f);
                coreBeam.transform.localScale = new Vector3(beamWidth * 0.36f * 32f, beamLength * 32f, 1f);
                Color coreCol = coreColor;
                coreCol.a *= IsWarning ? blink : 1f;
                coreBeam.color = coreCol;
            }
        }

        if (emitterRenderer != null)
        {
            emitterRenderer.color = powered ? Color.white : new Color(0.55f, 0.58f, 0.65f, 1f);
        }

        if (beamLight != null)
        {
            beamLight.enabled = powered;
            if (powered)
            {
                beamLight.transform.localPosition = new Vector3(0f, -(beamStartOffset + Mathf.Min(beamLength * 0.5f, 1.6f)), 0f);
                if (IsBeamActive)
                    beamLight.intensity = IsWarning ? 0.85f * blink : 0.85f * pulse;
                else if (IsWarning)
                    beamLight.intensity = 0.45f * blink;
                else
                    beamLight.intensity = 0.14f;
            }
        }
    }

    private void ResetTransientState()
    {
        alarmCooldown = 0f;
        alertTimer = 0f;
    }

    private static float DistancePointToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float sqrLen = ab.sqrMagnitude;
        if (sqrLen < 0.00001f) return Vector2.Distance(p, a);
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / sqrLen);
        return Vector2.Distance(p, a + ab * t);
    }

    private void OnDrawGizmos()
    {
        Vector2 dir = -transform.up;
        Vector2 start = (Vector2)transform.position + dir * beamStartOffset;
        float previewLen = Application.isPlaying ? beamLength : Mathf.Min(maxLength, 6f);
        Gizmos.color = powered ? new Color(1f, 0.2f, 0.2f, 0.85f) : new Color(0.5f, 0.5f, 0.5f, 0.45f);
        Gizmos.DrawLine(start, start + dir * previewLen);
        Gizmos.DrawWireSphere(start, 0.08f);
    }
}
