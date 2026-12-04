using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Lazer devre şalteri: E ile çevrilir.
/// A grubundaki lazerler ile B grubundaki lazerler birbirinin tersi çalışır:
/// şalter kapalıyken A açık / B kapalı, şalter açılınca A kapalı / B açık olur.
/// Şalter durumu oyuncu yakalanınca sıfırlanmaz (anahtarlar gibi korunur).
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class LaserSwitch : MonoBehaviour, IInteractable
{
    [Header("Lazer grupları")]
    [Tooltip("Şalter kapalıyken açık olan, şalter açılınca kapanan lazerler.")]
    [SerializeField] private LaserBarrier[] groupA;
    [Tooltip("Şalter kapalıyken kapalı olan, şalter açılınca açılan lazerler.")]
    [SerializeField] private LaserBarrier[] groupB;
    [SerializeField] private bool isOn;

    [Header("Görünüm ve mesajlar")]
    [SerializeField] private Sprite offSprite;
    [SerializeField] private Sprite onSprite;
    [SerializeField] private string onMessage = "Şalter çevrildi — devre yönlendirildi.";
    [SerializeField] private string offMessage = "Şalter geri alındı — devre ilk konumda.";

    private SpriteRenderer spriteRenderer;
    private Light2D indicatorLight;

    public bool IsOn => isOn;
    public string Prompt => "Şalteri çevir";

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        indicatorLight = GetComponentInChildren<Light2D>();
    }

    private void Start()
    {
        ApplyState(playFeedback: false);
    }

    public void Interact(GameObject player) => Toggle();

    /// <summary>Şalteri tersine çevirir ve bağlı A/B lazer gruplarını günceller.</summary>
    public void Toggle()
    {
        isOn = !isOn;
        ApplyState(playFeedback: true);
    }

    private void ApplyState(bool playFeedback)
    {
        SetGroup(groupA, !isOn);
        SetGroup(groupB, isOn);

        if (spriteRenderer != null)
        {
            Sprite targetSprite = isOn ? onSprite : offSprite;
            if (targetSprite != null) spriteRenderer.sprite = targetSprite;
        }

        if (indicatorLight != null)
        {
            indicatorLight.color = isOn
                ? new Color(0.3f, 0.95f, 0.55f)
                : new Color(1f, 0.35f, 0.25f);
        }

        if (!playFeedback) return;

        AudioManager.PlayAt(SfxId.HackLine, transform.position, 0.7f, isOn ? 1.12f : 0.84f);
        Fx.Punch(transform, 0.22f, 0.22f);

        string msg = isOn ? onMessage : offMessage;
        if (!string.IsNullOrEmpty(msg))
        {
            Color msgColor = isOn ? new Color(0.45f, 1f, 0.7f) : new Color(1f, 0.78f, 0.35f);
            ScreenMessage.Show(msg, msgColor, 2.2f);
        }
    }

    private static void SetGroup(LaserBarrier[] group, bool powered)
    {
        if (group == null) return;
        for (int i = 0; i < group.Length; i++)
        {
            if (group[i] != null) group[i].SetPowered(powered);
        }
    }
}
