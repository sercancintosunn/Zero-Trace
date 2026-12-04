using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Bölüm 5 güvenlik rölesi: E ile kısa bir hack yapılır, bağlı kamera ağı belirli süre kör olur.
/// Sonra röle yeniden başlatılır (bekleme süresi). Hangi kamerayı ne zaman kör edeceğini planlamak gerekir.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class RelayConsole : MonoBehaviour, IInteractable
{
    [SerializeField] private SecurityCamera[] cameras;
    [SerializeField, Min(1f)] private float blindDuration = 15f;
    [SerializeField, Min(0f)] private float cooldown = 25f;
    [SerializeField] private string networkName = "Kamera ağı";

    private float blindUntil = -100f, readyAt;
    private float nextTick;
    private Light2D screenLight;

    private bool Blinding => Time.time < blindUntil;
    private bool Ready => Time.time >= readyAt;

    public string Prompt
    {
        get
        {
            if (Blinding) return $"{networkName} kör: {Mathf.CeilToInt(blindUntil - Time.time)} sn";
            if (!Ready) return $"Röle yeniden başlıyor ({Mathf.CeilToInt(readyAt - Time.time)} sn)";
            return $"Röleyi hackle: {networkName} {blindDuration:0} sn kör olsun";
        }
    }

    private void Awake() => screenLight = GetComponentInChildren<Light2D>();

    public void Interact(GameObject player)
    {
        if (!Ready || Blinding) { AudioManager.PlayAt(SfxId.DoorLocked, transform.position, 0.6f); return; }
        foreach (SecurityCamera c in cameras) if (c != null) c.Blind(blindDuration);
        blindUntil = Time.time + blindDuration;
        readyAt = blindUntil + cooldown;
        AudioManager.Play(SfxId.HackSuccess, 0.7f);
        Fx.Punch(transform, 0.2f, 0.25f);
        ScreenMessage.Show($"{networkName} {blindDuration:0} saniye kör.", new Color(0.6f, 0.75f, 1f), 2.5f);
        ZeroComms.Maybe(Lines.ZeroRelay, 0.5f);
    }

    private void Update()
    {
        if (screenLight != null)
            screenLight.color = Blinding ? new Color(0.55f, 0.4f, 1f) : Ready ? new Color(0.3f, 0.8f, 1f) : new Color(0.35f, 0.35f, 0.45f);

        // Körlük bitmek üzereyken tik sesi hızlanır.
        float left = blindUntil - Time.time;
        if (left > 0f && left < 4f && Time.time >= nextTick && Time.timeScale > 0f)
        {
            nextTick = Time.time + Mathf.Lerp(0.15f, 0.5f, left / 4f);
            AudioManager.Play(SfxId.ExtractTick, 0.35f, 0.8f + (1f - left / 4f) * 0.6f);
        }
    }
}
