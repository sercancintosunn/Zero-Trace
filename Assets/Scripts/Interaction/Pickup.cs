using UnityEngine;

/// <summary>E ile toplanan eşya: anahtar, erişim kartı, çıkış anahtarı veya veri parçası.</summary>
public class Pickup : MonoBehaviour, IInteractable
{
    [SerializeField] private ItemType itemType = ItemType.Key;
    [SerializeField, Min(1)] private int amount = 1;

    public ItemType ItemType => itemType;
    public string Prompt => $"Al: {itemType.DisplayName()}";

    public void Interact(GameObject player)
    {
        if (!player.TryGetComponent(out PlayerInventory inventory)) return;

        inventory.Add(itemType, amount);
        ScreenMessage.Show($"{itemType.DisplayName()} alındı ({inventory.GetCount(itemType)})");
        Destroy(gameObject);
    }
}
