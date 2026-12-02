using UnityEngine;

/// <summary>Oyuncu üzerinden geçince kontrol noktası olarak kaydedilen alan.</summary>
[RequireComponent(typeof(Collider2D))]
public class Checkpoint : MonoBehaviour
{
    [SerializeField] private Color inactiveColor = new Color(0.2f, 1f, 0.4f, 0.12f);
    [SerializeField] private Color activeColor = new Color(0.2f, 1f, 0.4f, 0.35f);

    private static Checkpoint current;
    private SpriteRenderer spriteRenderer;

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
        spriteRenderer = GetComponent<SpriteRenderer>();
        SetColor(inactiveColor);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player") || current == this) return;
        if (CheckpointManager.Instance == null) return;

        CheckpointManager.Instance.SetCheckpoint(transform.position);
        if (current != null) current.SetColor(current.inactiveColor);
        current = this;
        SetColor(activeColor);
        AudioManager.Play(SfxId.Checkpoint, 0.8f);
        Fx.Punch(transform, 0.15f, 0.3f);
        Debug.Log("Kontrol noktası kaydedildi: " + name);
    }

    private void SetColor(Color color)
    {
        if (spriteRenderer != null) spriteRenderer.color = color;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => current = null;
}
