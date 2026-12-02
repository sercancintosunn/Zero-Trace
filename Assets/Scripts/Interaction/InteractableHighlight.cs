using UnityEngine;

/// <summary>
/// PlayerInteraction bu objeyi seçtiğinde objenin rengi vurgu rengiyle normal rengi arasında yanıp söner.
/// (Gerçek görsellerde normal renk beyazdır; düz beyaz vurgu fark edilmeyeceği için nabız gibi atan bir ton kullanılır.)
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class InteractableHighlight : MonoBehaviour
{
    [SerializeField] private Color highlightColor = new Color(0.55f, 1f, 0.7f, 1f);
    [SerializeField, Min(0.1f)] private float pulseSpeed = 7f;

    private SpriteRenderer spriteRenderer;
    private Color originalColor;
    private bool isHighlighted;

    public bool IsHighlighted => isHighlighted;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        originalColor = spriteRenderer.color;
    }

    // Kapı açılıp kapatılırsa vurgulu renkte kalmasın.
    private void OnDisable() => SetHighlighted(false);

    private void LateUpdate()
    {
        if (!isHighlighted || spriteRenderer == null) return;
        float t = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * pulseSpeed);
        spriteRenderer.color = Color.Lerp(originalColor, highlightColor, 0.35f + 0.65f * t);
    }

    public void SetHighlighted(bool highlighted)
    {
        if (spriteRenderer == null) return;
        isHighlighted = highlighted;
        if (!highlighted) spriteRenderer.color = originalColor;
    }

    /// <summary>Objenin normal rengini değiştirir (ör. okunmuş bilgisayar). Vurgu kalkınca bu renge döner.</summary>
    public void SetBaseColor(Color color)
    {
        originalColor = color;
        if (!isHighlighted && spriteRenderer != null) spriteRenderer.color = color;
    }
}
