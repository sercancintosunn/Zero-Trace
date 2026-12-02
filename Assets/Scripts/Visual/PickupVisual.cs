using UnityEngine;

/// <summary>
/// Toplanabilir eşyanın görselini türüne göre seçer (anahtar, erişim kartı, çıkış anahtarı).
/// Böylece aynı prefab'ın Inspector'dan türü değiştirilen kopyaları doğru görünür.
/// Vurgu bileşeni normal rengi okumadan önce çalışsın diye erken çalışır.
/// </summary>
[DefaultExecutionOrder(-100)]
[RequireComponent(typeof(SpriteRenderer), typeof(Pickup))]
public class PickupVisual : MonoBehaviour
{
    [SerializeField] private Sprite keySprite;
    [SerializeField] private Sprite accessCardSprite;
    [SerializeField] private Sprite exitKeySprite;
    [SerializeField] private Sprite dataFragmentSprite;

    private void Awake() => Apply();

    public void Apply()
    {
        var spriteRenderer = GetComponent<SpriteRenderer>();
        Sprite sprite = SpriteFor(GetComponent<Pickup>().ItemType);
        if (sprite == null) return;

        spriteRenderer.sprite = sprite;
        spriteRenderer.color = Color.white; // eski renkli kare tonlaması görseli boyamasın
    }

    private Sprite SpriteFor(ItemType item)
    {
        switch (item)
        {
            case ItemType.AccessCard: return accessCardSprite;
            case ItemType.ExitKey: return exitKeySprite;
            case ItemType.DataFragment: return dataFragmentSprite != null ? dataFragmentSprite : keySprite;
            default: return keySprite;
        }
    }
}
