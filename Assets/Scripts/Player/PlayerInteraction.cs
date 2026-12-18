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

    private PlayerHiding hiding;
    private PlayerSitting sitting;

    private void Awake()
    {
        hiding = GetComponent<PlayerHiding>();
        sitting = GetComponent<PlayerSitting>();
    }

    private void Update()
    {
        // Hack ekranı açıkken ya da bölüm bittiyse E başka bir şeyi tetiklemesin.
        if (!GameManager.InputAllowed) return;

        Keyboard keyboard = Keyboard.current;

        // Saklanırken fizik kapalı olduğu için yakındaki liste güncellenmez; E sadece dolaptan çıkarır.
        if (hiding != null && hiding.IsHidden)
        {
            SetFocus(null);
            if (keyboard != null && keyboard.eKey.wasPressedThisFrame) hiding.Unhide();
            return;
        }

        // Otururken fizik kapalıdır; E yalnızca koltuktan kaldırır.
        if (sitting != null && sitting.IsSitting)
        {
            SetFocus(null);
            if (keyboard != null && keyboard.eKey.wasPressedThisFrame) sitting.StandUp();
            return;
        }

        nearby.RemoveAll(c => c == null || !c.isActiveAndEnabled);
        SetFocus(FindClosest());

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
            if (distance < closestDistance && CanReach(candidate))
            {
                closest = candidate;
                closestDistance = distance;
            }
        }
        return closest;
    }

    private readonly RaycastHit2D[] reachHits = new RaycastHit2D[8];
    private ContactFilter2D solidFilter = new ContactFilter2D { useTriggers = false };

    /// <summary>
    /// Oyuncu ile obje arasında duvar var mı? Trigger alanı duvarın öbür tarafına taşsa bile
    /// duvar arkasındaki dolap, anahtar ya da kapı seçilmesin.
    /// </summary>
    private bool CanReach(Collider2D target)
    {
        Vector2 from = transform.position;
        Vector2 to = target.transform.position;
        Vector2 delta = to - from;
        float distance = delta.magnitude;
        if (distance < 0.01f) return true;

        int count = Physics2D.Raycast(from, delta, solidFilter, reachHits, distance);
        for (int i = 0; i < count; i++)
        {
            Collider2D hit = reachHits[i].collider;
            if (hit.transform == target.transform || hit.transform.IsChildOf(target.transform)) return true;

            if (GameLayers.IsFurniture(hit)) continue; // masanın üstünden uzanılabilir

            Rigidbody2D hitBody = hit.attachedRigidbody;
            if (hitBody != null && hitBody.bodyType == RigidbodyType2D.Dynamic) continue; // oyuncu, muhafız

            return false; // duvar ya da başka bir kapı araya giriyor
        }
        return true;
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
