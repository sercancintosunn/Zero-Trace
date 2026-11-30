using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Yakındaki etkileşimli objeleri takip eder, en yakınını seçip vurgular
/// ve E'ye basılınca yalnızca onunla etkileşime girer.
/// </summary>
public class PlayerInteraction : MonoBehaviour
{
    private readonly List<Collider2D> nearby = new List<Collider2D>();

    private Collider2D focusedCollider;
    private InteractableHighlight focusedHighlight;

    /// <summary>Şu an seçili obje (HUD'da "E - Aç" gibi ipucu göstermek için).</summary>
    public IInteractable Focused { get; private set; }

    private void Update()
    {
        nearby.RemoveAll(c => c == null || !c.isActiveAndEnabled);
        SetFocus(FindClosest());

        Keyboard keyboard = Keyboard.current;
        if (Focused == null || keyboard == null) return;

        // Interact döngü dışında çağrılıyor: kapı kendini kapatınca listeden eleman silinebilir.
        if (keyboard.eKey.wasPressedThisFrame)
        {
            Focused.Interact(gameObject);
        }
    }

    private Collider2D FindClosest()
    {
        Collider2D closest = null;
        float closestDistance = float.MaxValue;

        foreach (Collider2D candidate in nearby)
        {
            float distance = Vector2.Distance(transform.position, candidate.transform.position);
            if (distance < closestDistance)
            {
                closest = candidate;
                closestDistance = distance;
            }
        }
        return closest;
    }

    private void SetFocus(Collider2D target)
    {
        // ReferenceEquals: Unity'nin == operatörü silinmiş objeyi null sayar; seçili anahtar silinince
        // "hedef null, seçili de null" sanılıp silinmiş anahtar seçili kalıyordu.
        if (ReferenceEquals(target, focusedCollider)) return;

        if (focusedHighlight != null) focusedHighlight.SetHighlighted(false);

        focusedCollider = target;
        Focused = target != null ? target.GetComponent<IInteractable>() : null;
        focusedHighlight = target != null ? target.GetComponent<InteractableHighlight>() : null;

        if (focusedHighlight != null) focusedHighlight.SetHighlighted(true);
    }

    private void OnTriggerEnter2D(Collider2D other) => TryAdd(other);

    // Liste bir sebeple boşalırsa (ör. oyun açıkken script yeniden derlenirse)
    // içinde durulan objeler bir sonraki fizik adımında yeniden eklenir.
    private void OnTriggerStay2D(Collider2D other) => TryAdd(other);

    private void OnTriggerExit2D(Collider2D other)
    {
        nearby.Remove(other);
    }

    private void TryAdd(Collider2D other)
    {
        if (nearby.Contains(other)) return;
        if (other.TryGetComponent(out IInteractable _)) nearby.Add(other);
    }
}
