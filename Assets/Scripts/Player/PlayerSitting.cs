using System.Collections;
using UnityEngine;

/// <summary>
/// Koltuğa oturup kalkma. Otururken hareket kilitlenir ve karakter koltuğa yumuşakça yerleşir,
/// ancak dolaptaki gibi gizlenmez: muhafızlar ve kameralar oyuncuyu görmeye devam eder.
/// </summary>
[RequireComponent(typeof(PlayerController), typeof(Rigidbody2D))]
public class PlayerSitting : MonoBehaviour
{
    private PlayerController controller;
    private PlayerHiding hiding;
    private Rigidbody2D body;
    private SpriteRenderer spriteRenderer;
    private CharacterSpriteAnimator spriteAnimator;

    private Vector2 exitPosition;
    private int originalSortingOrder;
    private Coroutine moveRoutine;

    public bool IsSitting { get; private set; }
    public Seat CurrentSeat { get; private set; }

    private void Awake()
    {
        controller = GetComponent<PlayerController>();
        hiding = GetComponent<PlayerHiding>();
        body = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        spriteAnimator = GetComponent<CharacterSpriteAnimator>();
    }

    private void OnEnable() => SecurityEvents.PlayerCaught += OnCaught;

    private void OnDisable() => SecurityEvents.PlayerCaught -= OnCaught;

    public void Sit(Seat seat)
    {
        if (IsSitting || seat == null) return;
        if (hiding != null && hiding.IsHidden) return;

        IsSitting = true;
        CurrentSeat = seat;
        exitPosition = body.position;

        controller.CanMove = false;
        body.linearVelocity = Vector2.zero;
        body.simulated = false;

        if (spriteRenderer != null)
        {
            originalSortingOrder = spriteRenderer.sortingOrder;
            if (seat.TryGetComponent(out SpriteRenderer seatSr) && spriteRenderer.sortingOrder <= seatSr.sortingOrder)
            {
                spriteRenderer.sortingOrder = seatSr.sortingOrder + 1;
            }
        }
        if (spriteAnimator != null) spriteAnimator.SetFacing(seat.SitFacing);

        AudioManager.Play(SfxId.KeyPress, 0.4f, 0.9f);
        Fx.Punch(seat.transform, 0.08f);

        if (moveRoutine != null) StopCoroutine(moveRoutine);
        moveRoutine = StartCoroutine(SmoothMove(body.position, seat.GetSitPosition(), seat.TransitionDuration, restorePhysicsOnEnd: false));
    }

    public void StandUp() => Exit(returnToStandPoint: true);

    private void Exit(bool returnToStandPoint)
    {
        if (!IsSitting) return;

        Seat seat = CurrentSeat;
        IsSitting = false;
        CurrentSeat = null;

        if (moveRoutine != null) StopCoroutine(moveRoutine);

        if (!returnToStandPoint)
        {
            RestoreState();
            return;
        }

        AudioManager.Play(SfxId.KeyPress, 0.4f, 1.1f);
        Vector2 target = seat != null ? seat.GetStandPosition(exitPosition) : exitPosition;
        float duration = seat != null ? seat.TransitionDuration * 0.85f : 0.14f;
        moveRoutine = StartCoroutine(SmoothMove(body.position, target, duration, restorePhysicsOnEnd: true));
    }

    private IEnumerator SmoothMove(Vector2 from, Vector2 to, float duration, bool restorePhysicsOnEnd)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            MoveTo(Vector2.Lerp(from, to, t));
            yield return null;
        }
        MoveTo(to);
        moveRoutine = null;

        if (restorePhysicsOnEnd) RestoreState();
    }

    private void RestoreState()
    {
        if (spriteRenderer != null) spriteRenderer.sortingOrder = originalSortingOrder;
        body.simulated = true;
        controller.CanMove = true;
    }

    // Otururken yakalanırsa konumu CheckpointManager belirlesin.
    private void OnCaught() => Exit(returnToStandPoint: false);

    private void MoveTo(Vector2 position)
    {
        transform.position = position;
        body.position = position;
    }
}
