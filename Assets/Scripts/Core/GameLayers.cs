using UnityEngine;

/// <summary>
/// Oyunun kullandığı fizik katmanları.
/// Furniture: masa, kanepe, otomat gibi büyük dekor. Yürüyüşü engeller (oyuncu ve muhafız etrafından dolaşır)
/// ama görüşü kesmez, sesi boğmaz ve etkileşimi engellemez; böylece bölümlerin zorluk ayarı değişmez.
/// </summary>
public static class GameLayers
{
    public const string FurnitureName = "Furniture";

    private static int furniture = -2;

    public static int Furniture
    {
        get
        {
            if (furniture == -2) furniture = LayerMask.NameToLayer(FurnitureName);
            return furniture;
        }
    }

    public static bool IsFurniture(Collider2D collider) =>
        collider != null && Furniture >= 0 && collider.gameObject.layer == Furniture;
}
