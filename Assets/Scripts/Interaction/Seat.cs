using UnityEngine;

/// <summary>
/// E ile oturulabilen koltuk/kanepe. Trigger alanı etkileşim mesafesini belirler.
/// Dolaptan farklı olarak oyuncu görünür kalır (gizlenme sağlamaz).
/// </summary>
public class Seat : MonoBehaviour, IInteractable
{
    [Header("Oturma ve Çıkış Noktaları")]
    [Tooltip("Boşsa nesnenin merkezine sitOffset eklenerek oturma noktası hesaplanır.")]
    [SerializeField] private Transform sitPoint;
    [SerializeField] private Vector2 sitOffset = new Vector2(0f, 0.08f);

    [Tooltip("Opsiyonel güvenli kalkış noktası. Boşsa oyuncunun oturmadan önceki konumu kullanılır.")]
    [SerializeField] private Transform standPoint;

    [Header("Görünüm")]
    [SerializeField] private CharacterSpriteAnimator.Direction sitFacing = CharacterSpriteAnimator.Direction.South;
    [SerializeField, Min(0.05f)] private float transitionDuration = 0.18f;

    public string Prompt => "Otur";
    public CharacterSpriteAnimator.Direction SitFacing => sitFacing;
    public float TransitionDuration => transitionDuration;

    public Vector2 GetSitPosition() =>
        sitPoint != null ? (Vector2)sitPoint.position : (Vector2)transform.position + sitOffset;

    /// <summary>
    /// Kalkış için güvenli konumu döndürür. Atanmış standPoint duvar/engel içindeyse
    /// oturmadan önceki giriş konumuna geri döner.
    /// </summary>
    public Vector2 GetStandPosition(Vector2 fallbackPosition)
    {
        if (standPoint != null)
        {
            Vector2 candidate = standPoint.position;
            if (!IsBlocked(candidate)) return candidate;
        }
        return fallbackPosition;
    }

    private static bool IsBlocked(Vector2 position)
    {
        Collider2D hit = Physics2D.OverlapCircle(position, 0.22f);
        return hit != null && !hit.isTrigger && !hit.CompareTag("Player");
    }

    public void Interact(GameObject player)
    {
        if (player == null) return;
        PlayerSitting sitting = player.GetComponent<PlayerSitting>();
        if (sitting == null) sitting = player.AddComponent<PlayerSitting>();
        sitting.Sit(this);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.4f, 0.85f, 1f, 0.8f);
        Gizmos.DrawWireSphere(GetSitPosition(), 0.15f);
        if (standPoint != null)
        {
            Gizmos.color = new Color(0.4f, 1f, 0.5f, 0.8f);
            Gizmos.DrawWireSphere(standPoint.position, 0.18f);
        }
    }
}
