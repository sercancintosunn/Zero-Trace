using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Oyuncunun topladığı eşyaların sayısını tutar.</summary>
public class PlayerInventory : MonoBehaviour
{
    /// <summary>Bir eşyanın sayısı değişince tetiklenir (HUD bunu dinleyecek).</summary>
    public event Action<ItemType, int> ItemCountChanged;

    private readonly Dictionary<ItemType, int> counts = new Dictionary<ItemType, int>();

    public int KeyCount => GetCount(ItemType.Key);

    public int GetCount(ItemType item)
    {
        return counts.TryGetValue(item, out int count) ? count : 0;
    }

    public bool Has(ItemType item) => GetCount(item) > 0;

    public void Add(ItemType item, int amount = 1)
    {
        if (amount <= 0) return;

        counts[item] = GetCount(item) + amount;
        ItemCountChanged?.Invoke(item, counts[item]);
    }

    /// <summary>Eşya varsa birini harcar ve true döner; yoksa hiçbir şeyi değiştirmez.</summary>
    public bool TryUse(ItemType item)
    {
        if (!Has(item)) return false;

        counts[item]--;
        ItemCountChanged?.Invoke(item, counts[item]);
        return true;
    }
}
