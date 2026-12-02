using UnityEngine;

/// <summary>
/// Dolaba girip çıkma. Saklanırken oyuncu görünmez, hareket edemez ve fiziği kapalıdır
/// (muhafızlar çarpmaz, görüş ışınları geçer). Çıkınca girdiği yere geri döner.
/// </summary>
[RequireComponent(typeof(PlayerController), typeof(Rigidbody2D))]
public class PlayerHiding : MonoBehaviour
{
    private PlayerController controller;
    private Rigidbody2D body;
    private SpriteRenderer spriteRenderer;
    private Vector2 exitPosition;

    public bool IsHidden { get; private set; }
    public HidingSpot CurrentSpot { get; private set; }

    private void Awake()
    {
        controller = GetComponent<PlayerController>();
        body = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void OnEnable() => SecurityEvents.PlayerCaught += OnCaught;

    private void OnDisable() => SecurityEvents.PlayerCaught -= OnCaught;

    public void Hide(HidingSpot spot)
    {
        if (IsHidden || spot == null) return;

        IsHidden = true;
        CurrentSpot = spot;
        AudioManager.Play(SfxId.LockerIn);
        Fx.Punch(spot.transform, 0.12f);
        exitPosition = body.position;

        controller.CanMove = false;
        body.linearVelocity = Vector2.zero;
        MoveTo(spot.transform.position);
        body.simulated = false;
        if (spriteRenderer != null) spriteRenderer.enabled = false;
    }

    public void Unhide() => Exit(returnToEntrance: true);

    private void Exit(bool returnToEntrance)
    {
        if (!IsHidden) return;

        IsHidden = false;
        if (returnToEntrance) AudioManager.Play(SfxId.LockerOut);
        CurrentSpot = null;

        body.simulated = true;
        if (returnToEntrance) MoveTo(exitPosition);
        if (spriteRenderer != null) spriteRenderer.enabled = true;
        controller.CanMove = true;
    }

    // Saklıyken yakalanırsa dolaptan çık ama konumu CheckpointManager belirlesin.
    private void OnCaught() => Exit(returnToEntrance: false);

    private void MoveTo(Vector2 position)
    {
        transform.position = position;
        body.position = position;
    }
}
