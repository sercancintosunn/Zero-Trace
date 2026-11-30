using UnityEngine;

/// <summary>
/// Oyuncu yakalanınca onu son kontrol noktasına ışınlar.
/// Toplanan eşyalar ve açılan kapılar korunur (tasarım kararı).
/// </summary>
public class CheckpointManager : MonoBehaviour
{
    public static CheckpointManager Instance { get; private set; }

    private Rigidbody2D playerBody;
    private Vector2 respawnPoint;

    public Vector2 RespawnPoint => respawnPoint;

    private void Awake()
    {
        GameObject player = GameObject.FindWithTag("Player");
        if (player == null || !player.TryGetComponent(out playerBody))
        {
            Debug.LogError("CheckpointManager: 'Player' etiketli Rigidbody2D bulunamadı.", this);
            enabled = false;
            return;
        }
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
        Debug.Log("TESPİT EDİLDİN! Son kontrol noktasına dönülüyor.");
        playerBody.transform.position = respawnPoint;
        playerBody.position = respawnPoint;
        playerBody.linearVelocity = Vector2.zero;
    }
}
