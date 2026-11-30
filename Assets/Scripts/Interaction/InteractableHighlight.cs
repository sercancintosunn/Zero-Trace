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

    public void SetHighlighted(bool highlighted)
    {
        if (spriteRenderer == null) return;
        spriteRenderer.color = highlighted ? highlightColor : originalColor;
    }
}
