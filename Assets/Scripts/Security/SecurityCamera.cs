using UnityEngine;

/// <summary>
/// Güvenlik kamerası: iki açı arasında tarar; oyuncuyu görünce ona döner ve tespit çubuğu dolar.
/// Çubuk dolunca alarm verir, yakındaki muhafızlar görüldüğün yere koşar.
/// Dolaptaki oyuncuyu göremez.
/// </summary>
[RequireComponent(typeof(VisionSensor))]
public class SecurityCamera : MonoBehaviour, IDetector
{
    [Header("Tarama")]
    [Tooltip("Toplam tarama açısı. 0 = sabit kamera.")]
    [SerializeField, Range(0f, 270f)] private float sweepAngle = 90f;
    [SerializeField, Min(0f)] private float sweepSpeed = 30f;
    [SerializeField, Min(0f)] private float pauseAtEnds = 1f;
    [SerializeField, Min(0f)] private float trackSpeed = 120f;

    [Header("Fark etme ve alarm")]
    [SerializeField, Min(0.05f)] private float detectionTime = 0.8f;
    [SerializeField, Min(0.05f)] private float detectionDecayTime = 1.5f;
    [Tooltip("Oyuncuyu görmeye devam ederse bu aralıkla yeni alarm (güncel konumla) verir.")]
    [SerializeField, Min(0.1f)] private float alarmRepeatInterval = 1.5f;
    [Tooltip("Alarmdan sonra kameranın kırmızı kalacağı süre.")]
    [SerializeField, Min(0f)] private float alertDuration = 3f;

    private VisionSensor sensor;
    private Rigidbody2D playerBody;
    private PlayerHiding playerHiding;
    private float centerAngle;
    private int sweepDirection = 1;
    private float pauseTimer;
    private float alarmTimer;
    private float alertTimer;

    public float Detection { get; private set; }

    /// <summary>Güvenlik rölesiyle kör edildi mi (bu sürede hiçbir şey görmez).</summary>
    public bool IsBlind => blindTimer > 0f;
    public float BlindRemaining => Mathf.Max(0f, blindTimer);
    private float blindTimer;
    private GameObject coneObject, ledObject;

    /// <summary>Kamerayı belirli süre kör eder (Bölüm 5 güvenlik rölesi).</summary>
    public void Blind(float seconds)
    {
        blindTimer = Mathf.Max(blindTimer, seconds);
        Detection = 0f;
        alertTimer = 0f;
        SetBlindVisuals(true);
    }

    private void SetBlindVisuals(bool blind)
    {
        if (coneObject == null) { Transform c = transform.Find("VisionCone"); if (c != null) coneObject = c.gameObject; }
        if (ledObject == null) { Transform l = transform.Find("LedLight"); if (l != null) ledObject = l.gameObject; }
        if (coneObject != null) coneObject.SetActive(!blind);
        if (ledObject != null) ledObject.SetActive(!blind);
    }
    public bool IsAlerted => alertTimer > 0f;
    public bool IsSearching => false;

    private void Awake()
    {
        sensor = GetComponent<VisionSensor>();
        centerAngle = sensor.FacingAngle;

        GameObject player = GameObject.FindWithTag("Player");
        if (player == null || !player.TryGetComponent(out playerBody))
        {
            Debug.LogError("SecurityCamera: 'Player' etiketli Rigidbody2D bulunamadı.", this);
            enabled = false;
            return;
        }
        playerHiding = player.GetComponent<PlayerHiding>();
    }

    private void OnEnable() => SecurityEvents.PlayerCaught += ResetState;

    private void OnDisable() => SecurityEvents.PlayerCaught -= ResetState;

    private void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        alarmTimer -= dt;
        alertTimer -= dt;

        if (blindTimer > 0f)
        {
            blindTimer -= dt;
            Detection = 0f;
            if (blindTimer <= 0f) SetBlindVisuals(false);
            return;
        }

        bool hidden = playerHiding != null && playerHiding.IsHidden;
        bool seesPlayer = !hidden && !CheckpointManager.PlayerProtected && sensor.CanSee(playerBody);

        if (seesPlayer)
        {
            Detection = Mathf.Clamp01(Detection + dt / detectionTime);
            float toPlayer = VisionSensor.Angle(playerBody.position - sensor.Origin);
            sensor.FacingAngle = Mathf.MoveTowardsAngle(sensor.FacingAngle, ClampToSweep(toPlayer), trackSpeed * dt);

            if (Detection >= 1f && alarmTimer <= 0f)
            {
                alarmTimer = alarmRepeatInterval;
                alertTimer = alertDuration;
                SecurityEvents.RaiseAlarm(playerBody.position);
            }
        }
        else
        {
            Detection = Mathf.Clamp01(Detection - dt / detectionDecayTime);
            Sweep(dt);
        }
    }

    private void Sweep(float dt)
    {
        if (sweepAngle <= 0f)
        {
            sensor.FacingAngle = Mathf.MoveTowardsAngle(sensor.FacingAngle, centerAngle, sweepSpeed * dt);
            return;
        }

        if (pauseTimer > 0f)
        {
            pauseTimer -= dt;
            return;
        }

        float target = centerAngle + sweepDirection * sweepAngle * 0.5f;
        sensor.FacingAngle = Mathf.MoveTowardsAngle(sensor.FacingAngle, target, sweepSpeed * dt);
        if (Mathf.Abs(Mathf.DeltaAngle(sensor.FacingAngle, target)) < 0.5f)
        {
            sweepDirection = -sweepDirection;
            pauseTimer = pauseAtEnds;
        }
    }

    // Kamera duvara monteli: takip ederken tarama sınırlarının dışına dönmesin.
    private float ClampToSweep(float angle)
    {
        float half = sweepAngle * 0.5f;
        float offset = Mathf.Clamp(Mathf.DeltaAngle(centerAngle, angle), -half, half);
        return centerAngle + offset;
    }

    private void ResetState()
    {
        Detection = 0f;
        alarmTimer = 0f;
        alertTimer = 0f;
        pauseTimer = 0f;
        sensor.FacingAngle = centerAngle;
    }
}
