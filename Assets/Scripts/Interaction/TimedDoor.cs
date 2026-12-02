using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Zamanlı güvenlik kapısı: bağlı düğmeye basılınca açılır, belirli süre sonra kendiliğinden kapanır.
/// Kapanmaya yakın ışığı yanıp söner ve tik sesi hızlanır. Kapı ağzında biri varsa kapanmayı bekletir.
/// Door prefab'ının üstünde DoorController yerine kullanılır (görseli DoorVisual seçer).
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class TimedDoor : MonoBehaviour
{
    [SerializeField, Min(1f)] private float openDuration = 5.5f;
    [Tooltip("Kapanmadan önceki bu son saniyelerde ışık yanıp söner, tik sesi hızlanır.")]
    [SerializeField, Min(0.2f)] private float warnTime = 1.8f;
    [SerializeField] private Color openColor = new Color(0.3f, 1f, 0.5f);
    [SerializeField] private Color warnColor = new Color(1f, 0.5f, 0.05f);
    [SerializeField] private Color closedColor = new Color(1f, 0.55f, 0.25f);

    private SpriteRenderer spriteRenderer;
    private Collider2D solid;
    private Light2D lockLight;
    private float nextTick;

    public bool IsOpen { get; private set; }
    public float Remaining { get; private set; }
    public float OpenDuration => openDuration;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        foreach (Collider2D c in GetComponents<Collider2D>())
            if (!c.isTrigger) solid = c;
        lockLight = GetComponentInChildren<Light2D>();
        SetLight(closedColor);
    }

    public void Open()
    {
        Remaining = openDuration;
        if (IsOpen) return;   // açıkken basılırsa süre yenilenir

        IsOpen = true;
        Fx.SlideOpen(spriteRenderer);
        spriteRenderer.enabled = false;
        if (solid != null) solid.enabled = false;
        AudioManager.PlayAt(SfxId.DoorOpen, transform.position);
        SetLight(openColor);
    }

    private void Update()
    {
        if (!IsOpen) return;
        Remaining -= Time.deltaTime;

        if (Remaining <= warnTime)
        {
            bool blink = Mathf.Repeat(Time.time * 8f, 1f) < 0.5f;
            SetLight(blink ? warnColor : Color.black);
        }

        if (Time.time >= nextTick && Time.timeScale > 0f)
        {
            // Süre azaldıkça tik hızlanır ve incelir.
            float t = 1f - Mathf.Clamp01(Remaining / openDuration);
            nextTick = Time.time + Mathf.Lerp(0.55f, 0.12f, t);
            AudioManager.PlayAt(SfxId.ExtractTick, transform.position, 0.45f, 0.9f + t * 0.7f);
        }

        if (Remaining <= 0f && !Blocked()) Close();
    }

    private void Close()
    {
        IsOpen = false;
        spriteRenderer.enabled = true;
        if (solid != null) solid.enabled = true;
        AudioManager.PlayAt(SfxId.DoorOpen, transform.position, 0.8f, 0.75f);
        AudioManager.PlayAt(SfxId.DoorLocked, transform.position, 0.5f);
        Fx.Punch(transform, 0.08f, 0.2f);
        SetLight(closedColor);
    }

    /// <summary>Kapı ağzında oyuncu ya da muhafız var mı (üstüne kapanmasın).</summary>
    private bool Blocked()
    {
        if (solid == null) return false;
        Bounds b = solid.bounds;
        foreach (Collider2D hit in Physics2D.OverlapBoxAll(b.center, (Vector2)b.size + new Vector2(0.1f, 0.1f), 0f))
        {
            Rigidbody2D rb = hit.attachedRigidbody;
            if (!hit.isTrigger && rb != null && rb.bodyType == RigidbodyType2D.Dynamic) return true;
        }
        return false;
    }

    private void SetLight(Color color)
    {
        if (lockLight != null) lockLight.color = color;
    }
}
