using UnityEngine;

/// <summary>E ile içine girilen dolap. Trigger alanı etkileşim mesafesini belirler.</summary>
public class HidingSpot : MonoBehaviour, IInteractable
{
    public string Prompt => "Dolaba saklan";

    public void Interact(GameObject player)
    {
        if (player.TryGetComponent(out PlayerHiding hiding)) hiding.Hide(this);
    }
}
