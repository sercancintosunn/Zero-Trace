using UnityEngine;

/// <summary>
/// Kapının görselini türüne ve duvar yönüne göre seçer.
/// Bölümlerde kapılar dikey duvara oturtmak için 90° döndürülüp genişletilmiş durumda; bu, 3/4 bakışlı
/// görseli yan yatırır ve piksellerini gerer. Oyun başlarken dönüş ve ölçek sıfırlanır, çarpıştırıcılar
/// ve alt nesneler dünyada aynı yerde kalacak şekilde yeniden hesaplanır, görsel de gerilmeden döşenir:
/// yatay duvarda ön yüz, dikey duvarda yan görsel.
/// </summary>
[DefaultExecutionOrder(-100)]
[RequireComponent(typeof(SpriteRenderer))]
public class DoorVisual : MonoBehaviour
{
    [Header("Yatay duvar (ön yüz)")]
    [SerializeField] private Sprite keyFront;
    [SerializeField] private Sprite cardFront;
    [SerializeField] private Sprite exitFront;

    [Header("Dikey duvar (yan)")]
    [SerializeField] private Sprite keySide;
    [SerializeField] private Sprite cardSide;
    [SerializeField] private Sprite exitSide;

    public bool IsVertical { get; private set; }

    private void Awake() => Apply();

    public void Apply()
    {
        Transform t = transform;
        float angle = t.localEulerAngles.z;
        IsVertical = Mathf.Abs(Mathf.Sin(angle * Mathf.Deg2Rad)) > 0.7f;

        Vector2 scale = t.localScale;
        Quaternion rotation = Quaternion.Euler(0f, 0f, angle);

        // Çarpıştırıcılar: yerel boyut/konum -> dönüş ve ölçek uygulanmış haline çevrilir.
        foreach (BoxCollider2D box in GetComponents<BoxCollider2D>())
        {
            Vector2 size = rotation * Vector2.Scale(box.size, scale);
            box.size = new Vector2(Mathf.Abs(size.x), Mathf.Abs(size.y));
            box.offset = rotation * Vector2.Scale(box.offset, scale);
        }

        // Alt nesneler (kilit ışığı vb.) dünyada yerinde kalsın.
        var childPositions = new Vector3[t.childCount];
        var childScales = new Vector3[t.childCount];
        for (int i = 0; i < t.childCount; i++)
        {
            Transform c = t.GetChild(i);
            childPositions[i] = c.position;
            Vector3 lossy = c.lossyScale;
            childScales[i] = IsVertical ? new Vector3(lossy.y, lossy.x, lossy.z) : lossy;
        }

        Vector2 spriteSize = Vector2.Scale(GetComponent<SpriteRenderer>().size, scale);
        if (IsVertical) spriteSize = new Vector2(spriteSize.y, spriteSize.x);

        t.localRotation = Quaternion.identity;
        t.localScale = Vector3.one;

        for (int i = 0; i < t.childCount; i++)
        {
            Transform c = t.GetChild(i);
            c.position = childPositions[i];
            c.localRotation = Quaternion.identity;
            c.localScale = childScales[i];
        }

        var spriteRenderer = GetComponent<SpriteRenderer>();
        Sprite sprite = SpriteFor(IsVertical);
        if (sprite != null)
        {
            spriteRenderer.sprite = sprite;
            spriteRenderer.color = Color.white;
        }
        // Önce Tiled, sonra boyut (Simple moddayken boyut vermek ölçeği bozar).
        spriteRenderer.drawMode = SpriteDrawMode.Tiled;
        spriteRenderer.size = spriteSize;
    }

    private Sprite SpriteFor(bool vertical)
    {
        if (GetComponent<ExitDoor>() != null) return vertical ? exitSide : exitFront;

        var door = GetComponent<DoorController>();
        bool card = door != null && door.RequiredItem == ItemType.AccessCard;
        if (card) return vertical ? cardSide : cardFront;
        return vertical ? keySide : keyFront;
    }
}
