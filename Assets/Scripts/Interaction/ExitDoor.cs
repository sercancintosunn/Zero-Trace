using UnityEngine;

/// <summary>Çıkış kapısı: veri kopyalandıysa (ve istenirse çıkış anahtarı varsa) E ile bölümü bitirir.</summary>
public class ExitDoor : MonoBehaviour, IInteractable
{
    [SerializeField] private bool requireExitKey = true;

    public string Prompt => "Tesisten kaç";

    public void Interact(GameObject player)
    {
        GameManager game = GameManager.Instance;
        if (game == null)
        {
            Debug.LogError("ExitDoor: sahnede GameManager yok.", this);
            return;
        }

        if (!game.DataCopied)
        {
            ScreenMessage.Show("Önce ana terminalden verileri kopyala.");
            return;
        }

        if (requireExitKey)
        {
            if (!player.TryGetComponent(out PlayerInventory inventory) || !inventory.Has(ItemType.ExitKey))
            {
                ScreenMessage.Show("Çıkış anahtarı gerekli.");
                return;
            }
        }

        game.CompleteLevel();
    }
}
