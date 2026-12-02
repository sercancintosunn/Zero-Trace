using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Hareket algılama bölgesi: oyuncu içinde yürüdükçe (Shift'le de olsa) tespit çubuğu dolar,
/// durunca boşalır. Dolarsa alarm verir; yakındaki muhafızlar oraya koşar.
/// Bölgenin rengi doluluğa göre camgöbeğinden kırmızıya döner.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class MotionSensorZone : MonoBehaviour, IDetector
{
    [SerializeField, Min(0.05f)] private float fillTime = 0.9f;
    [SerializeField, Min(0.05f)] private float drainTime = 1.2f;
    [SerializeField, Min(0.1f)] private float alarmCooldown = 3f;
    [SerializeField, Min(0f)] private float moveThreshold = 0.3f;
    [SerializeField] private Color calmColor = new Color(1f, 1f, 1f, 0.55f);
    [SerializeField] private Color alertColor = new Color(1f, 0.2f, 0.2f, 0.95f);

    private Rigidbody2D playerBody;
    private PlayerHiding playerHiding;
    private SpriteRenderer spriteRenderer;
    private bool playerInside;
    private float cooldown;

    [Header("Belirginlik")]
    [Tooltip("Bölgenin kenarına çizilen çerçeve (boşsa çerçeve çizilmez).")]
    [SerializeField] private Material borderMaterial;
    [SerializeField] private Color borderColor = new Color(0.3f, 0.95f, 1f, 0.9f);
    [SerializeField, Min(0.01f)] private float borderWidth = 0.12f;
    [Tooltip("Sakinken ızgara bu hızla soluk-parlak nabız atar; bölgenin varlığı göze çarpsın.")]
    [SerializeField, Min(0f)] private float pulseSpeed = 2.5f;

    private LineRenderer border;
    private Light2D zoneLight;
    private float nextTick;

    public float Detection { get; private set; }
    public bool IsAlerted => cooldown > 0f;
    public bool IsSearching => false;

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
        spriteRenderer = GetComponent<SpriteRenderer>();
        CreateBorder();
        zoneLight = GetComponentInChildren<Light2D>();

        GameObject player = GameObject.FindWithTag("Player");
        if (player != null)
        {
            playerBody = player.GetComponent<Rigidbody2D>();
            playerHiding = player.GetComponent<PlayerHiding>();
        }
    }

    private void OnEnable() => SecurityEvents.PlayerCaught += ResetState;

    private void OnDisable() => SecurityEvents.PlayerCaught -= ResetState;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player")) playerInside = true;
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (other.CompareTag("Player")) playerInside = true;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player")) playerInside = false;
    }

    private void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        cooldown -= dt;

        bool hidden = playerHiding != null && playerHiding.IsHidden;
        bool moving = playerInside && !hidden && !CheckpointManager.PlayerProtected &&
                      playerBody != null && playerBody.linearVelocity.magnitude > moveThreshold;

        Detection = Mathf.Clamp01(Detection + (moving ? dt / fillTime : -dt / drainTime));
        if (moving && cooldown <= 0f && Time.time >= nextTick)
        {
            // Bölge dolarken bip sesleri sıklaşır ve tizleşir.
            nextTick = Time.time + Mathf.Lerp(0.3f, 0.08f, Detection);
            AudioManager.Play(SfxId.MotionTick, 0.5f, 1f + Detection * 0.5f);
        }

        if (Detection >= 1f && cooldown <= 0f)
        {
            cooldown = alarmCooldown;
            SecurityEvents.RaiseAlarm(playerBody.position);
            ScreenMessage.Show("HAREKET ALGILANDI!", new Color(1f, 0.35f, 0.35f), 2f);
        }
    }

    private void LateUpdate()
    {
        float t = IsAlerted ? 1f : Detection;
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * pulseSpeed);

        if (spriteRenderer != null)
        {
            Color calm = calmColor;
            calm.a *= Mathf.Lerp(0.6f, 1f, pulse);
            spriteRenderer.color = Color.Lerp(calm, alertColor, t);
        }

        if (border != null)
        {
            Color c = Color.Lerp(borderColor, alertColor, t);
            c.a *= Mathf.Lerp(0.7f, 1f, pulse);
            border.startColor = border.endColor = c;
        }

        if (zoneLight != null)
        {
            Color lc = Color.Lerp(borderColor, alertColor, t);
            lc.a = 1f;
            zoneLight.color = lc;
            zoneLight.intensity = Mathf.Lerp(0.35f, 0.55f, pulse) + t * 0.6f;
        }
    }

    /// <summary>Bölgenin çevresine dikdörtgen çerçeve çizer (collider boyutuna göre).</summary>
    private void CreateBorder()
    {
        if (borderMaterial == null || !(GetComponent<Collider2D>() is BoxCollider2D box)) return;

        var go = new GameObject("Border");
        go.transform.SetParent(transform, false);
        border = go.AddComponent<LineRenderer>();
        border.sharedMaterial = borderMaterial;
        border.useWorldSpace = false;
        border.loop = true;
        border.positionCount = 4;
        border.widthMultiplier = borderWidth;
        border.sortingOrder = (spriteRenderer != null ? spriteRenderer.sortingOrder : 0) + 1;

        Vector2 h = box.size * 0.5f, o = box.offset;
        border.SetPosition(0, new Vector3(o.x - h.x, o.y - h.y));
        border.SetPosition(1, new Vector3(o.x - h.x, o.y + h.y));
        border.SetPosition(2, new Vector3(o.x + h.x, o.y + h.y));
        border.SetPosition(3, new Vector3(o.x + h.x, o.y - h.y));
    }

    private void ResetState()
    {
        Detection = 0f;
        cooldown = 0f;
        playerInside = false;
    }
}
