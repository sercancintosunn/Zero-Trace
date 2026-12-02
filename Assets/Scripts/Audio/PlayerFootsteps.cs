using UnityEngine;

/// <summary>
/// Oyuncunun adım sesleri ve tozu. Adım, kat edilen mesafeye göre atılır;
/// sessiz yürürken (Shift) adımlar seyrek ve çok kısık, toz çıkmaz.
/// </summary>
[RequireComponent(typeof(PlayerController))]
public class PlayerFootsteps : MonoBehaviour
{
    [SerializeField, Min(0.1f)] private float strideWalk = 0.55f;
    [SerializeField, Min(0.1f)] private float strideSneak = 0.7f;
    [SerializeField, Range(0f, 1f)] private float walkVolume = 0.55f;
    [SerializeField, Range(0f, 1f)] private float sneakVolume = 0.15f;
    [SerializeField] private Color dustColor = new Color(0.75f, 0.8f, 0.85f, 0.55f);
    [SerializeField] private Vector2 feetOffset = new Vector2(0f, -0.4f);

    private PlayerController controller;
    private PlayerHiding hiding;
    private Vector2 lastPos;
    private float travelled;

    private void Awake()
    {
        controller = GetComponent<PlayerController>();
        hiding = GetComponent<PlayerHiding>();
        lastPos = transform.position;
    }

    private void Update()
    {
        Vector2 pos = transform.position;
        float moved = Vector2.Distance(pos, lastPos);
        lastPos = pos;
        // Işınlanma (kontrol noktası, dolap) adım sayılmasın.
        if (moved > 0.5f || !controller.IsMoving || (hiding != null && hiding.IsHidden) || !GameManager.InputAllowed)
        {
            travelled = 0f;
            return;
        }

        travelled += moved;
        float stride = controller.IsSneaking ? strideSneak : strideWalk;
        if (travelled < stride) return;
        travelled = 0f;

        AudioManager.Play(SfxId.Step, controller.IsSneaking ? sneakVolume : walkVolume, controller.IsSneaking ? 0.9f : 1f);
        if (!controller.IsSneaking) Fx.Dust((Vector3)(pos + feetOffset), dustColor);
    }
}
