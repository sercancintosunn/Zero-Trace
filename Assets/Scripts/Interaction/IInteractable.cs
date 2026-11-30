using UnityEngine;

public interface IInteractable
{
    void Interact(GameObject player);

    /// <summary>HUD'da "E — ..." olarak gösterilen kısa ipucu (ör. "Aç", "Hackle").</summary>
    string Prompt { get; }
}
