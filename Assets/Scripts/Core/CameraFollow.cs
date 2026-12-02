using UnityEngine;

/// <summary>
/// Kamera oyuncuyu yumuşakça izler, yürüdüğü yöne biraz önden bakar (önünü görsün diye)
/// ve GameFeel'in sarsıntısını ekler. Sarsıntı izleme durumunu bozmaz.
/// </summary>
public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 offset;
    [SerializeField] private float smoothTime = 0.15f;

    [Header("Önden bakma")]
    [SerializeField, Min(0f)] private float lookAhead = 1.1f;
    [SerializeField, Min(0.01f)] private float lookAheadSmooth = 0.45f;

    private Vector3 velocity;
    private Vector3 basePosition;
    private Vector2 lead, leadVelocity;
    private Rigidbody2D targetBody;
    private Transform overrideTarget;
    private bool initialized;

    /// <summary>Ara sahnelerde kamerayı geçici bir hedefe (ör. asansöre) odaklar.</summary>
    public void SetOverrideTarget(Transform t, bool snap = false)
    {
        overrideTarget = t;
        lead = Vector2.zero;
        leadVelocity = Vector2.zero;
        if (snap && t != null)
        {
            float z = initialized ? basePosition.z : transform.position.z;
            basePosition = new Vector3(t.position.x + offset.x, t.position.y + offset.y, z);
            velocity = Vector3.zero;
            initialized = true;
            transform.position = basePosition;
        }
    }

    public void ClearOverrideTarget(bool snap = false)
    {
        overrideTarget = null;
        if (snap && target != null)
        {
            float z = initialized ? basePosition.z : transform.position.z;
            basePosition = new Vector3(target.position.x + offset.x, target.position.y + offset.y, z);
            velocity = Vector3.zero;
            initialized = true;
            transform.position = basePosition;
        }
    }

    private void LateUpdate()
    {
        Transform active = overrideTarget != null ? overrideTarget : target;
        if (active == null) return;
        if (!initialized)
        {
            basePosition = transform.position;
            targetBody = target != null ? target.GetComponent<Rigidbody2D>() : null;
            initialized = true;
        }

        Vector2 moveDir = overrideTarget == null && targetBody != null && targetBody.simulated ? targetBody.linearVelocity : Vector2.zero;
        Vector2 desiredLead = moveDir.sqrMagnitude > 0.04f ? moveDir.normalized * lookAhead : Vector2.zero;
        lead = Vector2.SmoothDamp(lead, desiredLead, ref leadVelocity, lookAheadSmooth);

        Vector3 destination = active.position + offset + (Vector3)lead;
        destination.z = basePosition.z;

        // Işınlanma (yakalanıp doğma) olursa süzülmek yerine hemen oraya geç.
        if (Vector2.Distance(basePosition, destination) > 12f) { basePosition = destination; velocity = Vector3.zero; }
        basePosition = Vector3.SmoothDamp(basePosition, destination, ref velocity, smoothTime);

        transform.position = basePosition + (Vector3)GameFeel.ShakeOffset;
    }
}
