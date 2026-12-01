using UnityEngine;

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
    [SerializeField] private Color calmColor = new Color(0.2f, 0.85f, 1f, 0.12f);
    [SerializeField] private Color alertColor = new Color(1f, 0.15f, 0.15f, 0.4f);

    private Rigidbody2D playerBody;
    private PlayerHiding playerHiding;
    private SpriteRenderer spriteRenderer;
    private bool playerInside;
    private float cooldown;

    public float Detection { get; private set; }
    public bool IsAlerted => cooldown > 0f;
    public bool IsSearching => false;

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
        spriteRenderer = GetComponent<SpriteRenderer>();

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

        if (Detection >= 1f && cooldown <= 0f)
        {
            cooldown = alarmCooldown;
            SecurityEvents.RaiseAlarm(playerBody.position);
            ScreenMessage.Show("HAREKET ALGILANDI!", new Color(1f, 0.35f, 0.35f), 2f);
        }
    }

    private void LateUpdate()
    {
        if (spriteRenderer == null) return;
        float t = IsAlerted ? 1f : Detection;
        spriteRenderer.color = Color.Lerp(calmColor, alertColor, t);
    }

    private void ResetState()
    {
        Detection = 0f;
        cooldown = 0f;
        playerInside = false;
    }
}
