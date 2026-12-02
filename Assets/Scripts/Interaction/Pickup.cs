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
        AudioManager.Play(SfxId.Pickup);
        if (TryGetComponent(out SpriteRenderer sr)) Fx.Pop(sr.sprite, transform.position, new Color(1f, 0.9f, 0.4f));
        Destroy(gameObject);
    }
}
