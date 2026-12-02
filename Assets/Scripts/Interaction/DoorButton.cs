using UnityEngine;

/// <summary>Duvardaki kapı düğmesi: E ile bağlı zamanlı kapıyı açar.</summary>
[RequireComponent(typeof(SpriteRenderer))]
public class DoorButton : MonoBehaviour, IInteractable
{
    [SerializeField] private TimedDoor door;
    [SerializeField] private Sprite offSprite;
    [SerializeField] private Sprite onSprite;

    private SpriteRenderer spriteRenderer;

    public string Prompt => door != null && door.IsOpen
        ? $"Kapı açık: {Mathf.CeilToInt(door.Remaining)} sn"
        : $"Kapıyı aç ({(door != null ? door.OpenDuration : 0f):0.#} sn)";

    private void Awake() => spriteRenderer = GetComponent<SpriteRenderer>();

    public void Interact(GameObject player)
    {
        if (door == null) return;
        door.Open();
        AudioManager.Play(SfxId.KeyPress, 1f, 0.7f);
        Fx.Punch(transform, 0.2f, 0.2f);
    }

    private void Update()
    {
        Sprite s = door != null && door.IsOpen ? onSprite : offSprite;
        if (s != null && spriteRenderer.sprite != s) spriteRenderer.sprite = s;
    }
}
