using UnityEngine;

/// <summary>Çıkış kapısı: veri kopyalandıysa (ve istenirse çıkış anahtarı varsa) E ile bölümü bitirir.</summary>
public class ExitDoor : MonoBehaviour, IInteractable
{
    [SerializeField] private bool requireExitKey = true;

    public string Prompt => "Tesisten kaç";

    private void Awake()
    {
        // Her bölümdeki çıkış kapısı aynı zamanda giriş/kaçış asansörüne bağlanır.
        if (GetComponent<ElevatorEntrance>() == null) gameObject.AddComponent<ElevatorEntrance>();
    }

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
            Locked();
            return;
        }

        if (requireExitKey)
        {
            if (!player.TryGetComponent(out PlayerInventory inventory) || !inventory.Has(ItemType.ExitKey))
            {
                ScreenMessage.Show("Çıkış anahtarı gerekli.");
                Locked();
                return;
            }
        }

        if (TryGetComponent(out ElevatorEntrance elevator))
        {
            elevator.PlayOutro();
            return;
        }

        AudioManager.Play(SfxId.DoorOpen);
        game.CompleteLevel();
    }

    private void Locked()
    {
        AudioManager.PlayAt(SfxId.DoorLocked, transform.position);
        Fx.Wobble(transform);
    }
}
