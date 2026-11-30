using UnityEngine;

/// <summary>Gereken eşya oyuncuda varsa E ile açılan kapı.</summary>
public class DoorController : MonoBehaviour, IInteractable
{
    [SerializeField] private ItemType requiredItem = ItemType.Key;
    [Tooltip("Açılınca eşya envanterden düşsün mü?")]
    [SerializeField] private bool consumeItem = true;

    public ItemType RequiredItem => requiredItem;
    public bool IsOpen { get; private set; }

    public void Interact(GameObject player)
    {
        if (IsOpen) return;
        if (!player.TryGetComponent(out PlayerInventory inventory)) return;

        bool unlocked = consumeItem ? inventory.TryUse(requiredItem) : inventory.Has(requiredItem);
        if (!unlocked)
        {
            Debug.Log($"Kapı kilitli: {requiredItem} gerekli.");
            return;
        }

        Debug.Log($"Kapı açıldı. Kalan {requiredItem}: {inventory.GetCount(requiredItem)}");
        Open();
    }

    /// <summary>Kapıyı açar. SetActive(false) en sonda olmalı: trigger çıkış olaylarını hemen tetikler.</summary>
    public void Open()
    {
        IsOpen = true;
        gameObject.SetActive(false);
    }
}
