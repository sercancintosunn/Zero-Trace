using UnityEngine;

/// <summary>
/// Oyuncu yakalanınca onu son kontrol noktasına ışınlar.
/// Toplanan eşyalar ve açılan kapılar korunur (tasarım kararı).
/// Doğduktan sonra kısa bir süre muhafızlar ve kameralar oyuncuyu göremez (oyuncu yanıp söner).
/// </summary>
public class CheckpointManager : MonoBehaviour
{
    public static CheckpointManager Instance { get; private set; }

    [Tooltip("Doğduktan sonra görünmez olunan süre (saniye).")]
    [SerializeField, Min(0f)] private float spawnProtection = 1.5f;

    private Rigidbody2D playerBody;
    private SpriteRenderer playerSprite;
    private Vector2 respawnPoint;
    private float protectedUntil;

    public Vector2 RespawnPoint => respawnPoint;

    /// <summary>Oyuncu doğuş korumasında ya da giriş/çıkış ara sahnesinde mi?</summary>
    public static bool PlayerProtected =>
        (Instance != null && Time.time < Instance.protectedUntil) ||
        (GameManager.Instance != null && GameManager.Instance.IsCutscene);

    private void Awake()
    {
        GameObject player = GameObject.FindWithTag("Player");
        if (player == null || !player.TryGetComponent(out playerBody))
        {
            Debug.LogError("CheckpointManager: 'Player' etiketli Rigidbody2D bulunamadı.", this);
            enabled = false;
            return;
        }
        playerSprite = player.GetComponent<SpriteRenderer>();
        respawnPoint = playerBody.position;
    }

    // Instance OnEnable'da atanıyor: Unity oyun açıkken scriptleri yeniden yüklerse
    // static alanlar sıfırlanır ve Awake tekrar çağrılmaz, OnEnable ise çağrılır.
    private void OnEnable()
    {
        Instance = this;
        SecurityEvents.PlayerCaught += Respawn;
    }

    private void OnDisable()
    {
        if (Instance == this) Instance = null;
        SecurityEvents.PlayerCaught -= Respawn;
    }

    public void SetCheckpoint(Vector2 position) => respawnPoint = position;

    private void Respawn()
    {
        // Sahnede GameManager varsa önce 3 saniyelik ölüm ekranı gösterilir; doğuşu o bitince GameManager ister.
        if (GameManager.Instance != null) return;
        ScreenMessage.Show("TESPİT EDİLDİN! Son kontrol noktasına dönülüyor.", new Color(1f, 0.3f, 0.3f));
        RespawnPlayer();
    }

    /// <summary>Oyuncuyu son kontrol noktasına taşır ve kısa doğuş koruması verir.</summary>
    public void RespawnPlayer()
    {
        playerBody.transform.position = respawnPoint;
        playerBody.position = respawnPoint;
        playerBody.linearVelocity = Vector2.zero;
        protectedUntil = Time.time + spawnProtection;
    }

    private void Update()
    {
        if (playerSprite == null) return;

        bool blinking = Time.time < protectedUntil;
        Color color = playerSprite.color;
        color.a = blinking ? (Mathf.Repeat(Time.time * 8f, 1f) < 0.5f ? 0.3f : 1f) : 1f;
        playerSprite.color = color;
    }
}
