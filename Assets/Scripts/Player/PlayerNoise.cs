using UnityEngine;

/// <summary>
/// Normal yürürken düzenli aralıklarla ses çıkarır; Shift ile yürürken sessizdir.
/// Sesin duyulma alanı oyuncunun etrafında genişleyen bir halkayla gösterilir.
/// </summary>
[RequireComponent(typeof(PlayerController))]
public class PlayerNoise : MonoBehaviour
{
    [SerializeField, Min(0f)] private float walkNoiseRadius = 4f;
    [SerializeField, Min(0.05f)] private float stepInterval = 0.35f;

    [Header("Görsel halka")]
    [SerializeField] private LineRenderer ring;
    [SerializeField] private Color ringColor = new Color(1f, 1f, 1f, 0.35f);
    [SerializeField, Min(0.05f)] private float ringDuration = 0.35f;

    private const int RingSegments = 48;

    private PlayerController controller;
    private float stepTimer;
    private float ringTime = float.MaxValue;

    private void Awake()
    {
        controller = GetComponent<PlayerController>();
        if (ring != null)
        {
            ring.loop = true;
            ring.useWorldSpace = true;
            ring.positionCount = RingSegments;
            ring.enabled = false;
        }
    }

    private void Update()
    {
        bool noisy = controller.CanMove && controller.IsMoving && !controller.IsSneaking;
        if (!noisy)
        {
            stepTimer = 0f;
        }
        else
        {
            stepTimer -= Time.deltaTime;
            if (stepTimer <= 0f)
            {
                stepTimer = stepInterval;
                NoiseSystem.Emit(transform.position, walkNoiseRadius);
                ringTime = 0f;
            }
        }

        UpdateRing();
    }

    private void UpdateRing()
    {
        if (ring == null) return;

        ringTime += Time.deltaTime;
        float t = ringTime / ringDuration;
        if (t >= 1f)
        {
            ring.enabled = false;
            return;
        }

        ring.enabled = true;
        float radius = Mathf.Lerp(0.3f, walkNoiseRadius, t);
        Color color = ringColor;
        color.a *= 1f - t;
        ring.startColor = ring.endColor = color;

        Vector3 center = transform.position;
        for (int i = 0; i < RingSegments; i++)
        {
            float angle = i * Mathf.PI * 2f / RingSegments;
            ring.SetPosition(i, center + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * radius);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 1f, 1f, 0.4f);
        Gizmos.DrawWireSphere(transform.position, walkNoiseRadius);
    }
}
