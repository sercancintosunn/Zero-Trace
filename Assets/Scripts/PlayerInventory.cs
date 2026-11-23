using UnityEngine;

public class PlayerInventory : MonoBehaviour
{
    
    public int KeyCount { get; private set; }

    public void AddKey()
    {
        KeyCount++;
        Debug.Log("Anahtar Sayısı: " + KeyCount);
    }

    public bool TryUseKey()
    {
        if (KeyCount <= 0) return false;
        KeyCount--;
        return true;
        
    }
}
