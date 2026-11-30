/// <summary>Oyuncunun toplayabileceği eşya türleri.</summary>
public enum ItemType
{
    Key,
    AccessCard,
    ExitKey,
    DataFragment
}

public static class ItemTypeExtensions
{
    /// <summary>Ekranda gösterilecek Türkçe ad.</summary>
    public static string DisplayName(this ItemType item)
    {
        switch (item)
        {
            case ItemType.Key: return "Anahtar";
            case ItemType.AccessCard: return "Erişim kartı";
            case ItemType.ExitKey: return "Çıkış anahtarı";
            case ItemType.DataFragment: return "Veri parçası";
            default: return item.ToString();
        }
    }
}
