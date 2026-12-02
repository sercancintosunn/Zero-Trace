using UnityEngine;

/// <summary>
/// Görüş konisi: mesafe + açı + duvar kontrolü. Muhafız da güvenlik kamerası da bunu kullanır.
/// Hareketli karakterler (dinamik Rigidbody2D) görüşü kesmez; duvarlar ve kapılar keser.
/// </summary>
public class VisionSensor : MonoBehaviour
{
    [SerializeField, Min(0f)] private float viewDistance = 6f;
    [SerializeField, Range(1f, 360f)] private float viewAngle = 70f;
    [Tooltip("Başlangıçta baktığı yön (derece). 0 = sağ, 90 = yukarı, -90 = aşağı.")]
    [SerializeField] private float facingAngle = -90f;

    [Header("Yan görüş")]
    [Tooltip("Kısa menzilli geniş görüş: yanından geçeni de fark eder, arkası kör kalır. 0 = yan görüş yok (kameralar).")]
    [SerializeField, Min(0f)] private float peripheralDistance = 2.5f;
    [SerializeField, Range(0f, 360f)] private float peripheralAngle = 200f;

    private readonly RaycastHit2D[] hits = new RaycastHit2D[16];
    private ContactFilter2D solidFilter;

    public float ViewDistance => viewDistance;
    public float ViewAngle => viewAngle;
    public float PeripheralDistance => peripheralDistance;
    public float PeripheralAngle => peripheralAngle;
    public Vector2 Origin => transform.position;

    public float FacingAngle
    {
        get => facingAngle;
        set => facingAngle = value;
    }

    private void Awake()
    {
        solidFilter = new ContactFilter2D { useTriggers = false };
    }

    public bool CanSee(Rigidbody2D target)
    {
        if (target == null) return false;

        Vector2 toTarget = target.position - Origin;
        float distance = toTarget.magnitude;
        float offAngle = distance > 0.01f ? Mathf.Abs(Mathf.DeltaAngle(facingAngle, Angle(toTarget))) : 0f;

        bool inMainCone = distance <= viewDistance && offAngle <= viewAngle * 0.5f;
        bool inPeripheral = distance <= peripheralDistance && offAngle <= peripheralAngle * 0.5f;
        if (!inMainCone && !inPeripheral) return false;

        int count = Physics2D.Raycast(Origin, toTarget, solidFilter, hits, distance);
        for (int i = 0; i < count; i++)
        {
            if (hits[i].rigidbody == target) return true;
            if (BlocksSight(hits[i])) return false;
        }
        return true;
    }

    /// <summary>Verilen yönde görüşü kesen ilk engele kadarki mesafe (koni çizimi için).</summary>
    public float GetVisibleDistance(Vector2 direction, float maxDistance)
    {
        int count = Physics2D.Raycast(Origin, direction, solidFilter, hits, maxDistance);
        for (int i = 0; i < count; i++)
        {
            if (BlocksSight(hits[i])) return hits[i].distance;
        }
        return maxDistance;
    }

    private static bool BlocksSight(RaycastHit2D hit)
    {
        if (GameLayers.IsFurniture(hit.collider)) return false; // dekor görüşü kesmez
        return hit.rigidbody == null || hit.rigidbody.bodyType != RigidbodyType2D.Dynamic;
    }

    public static float Angle(Vector2 direction) => Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

    public static Vector2 Direction(float angle)
    {
        float radians = angle * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.9f, 0f, 0.8f);
        Vector3 origin = transform.position;
        Vector3 left = Direction(facingAngle - viewAngle * 0.5f) * viewDistance;
        Vector3 right = Direction(facingAngle + viewAngle * 0.5f) * viewDistance;
        Gizmos.DrawLine(origin, origin + left);
        Gizmos.DrawLine(origin, origin + right);
        Gizmos.DrawLine(origin + left, origin + right);
    }
}
