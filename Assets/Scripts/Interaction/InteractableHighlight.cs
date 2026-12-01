using UnityEngine;

/// <summary>PlayerInteraction bu objeyi seçtiğinde rengini değiştirir.</summary>
[RequireComponent(typeof(SpriteRenderer))]
public class InteractableHighlight : MonoBehaviour
{
    [SerializeField] private Color highlightColor = Color.white;

    private SpriteRenderer spriteRenderer;
    private Color originalColor;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        originalColor = spriteRenderer.color;
    }

    // Kapı açılıp kapatılırsa vurgulu renkte kalmasın.
    private void OnDisable() => SetHighlighted(false);

    private bool isHighlighted;

    public void SetHighlighted(bool highlighted)
    {
        if (spriteRenderer == null) return;
        isHighlighted = highlighted;
        spriteRenderer.color = highlighted ? highlightColor : originalColor;
    }

    /// <summary>Objenin normal rengini değiştirir (ör. okunmuş bilgisayar). Vurgu kalkınca bu renge döner.</summary>
    public void SetBaseColor(Color color)
    {
        originalColor = color;
        if (!isHighlighted && spriteRenderer != null) spriteRenderer.color = color;
    }
}
