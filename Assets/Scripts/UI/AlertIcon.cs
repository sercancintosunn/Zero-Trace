using TMPro;
using UnityEngine;

/// <summary>
/// Muhafızın ya da kameranın üstünde durum işareti: "?" şüpheleniyor/arıyor, "!" fark etti.
/// Aynı objedeki IDetector'ı okur.
/// </summary>
public class AlertIcon : MonoBehaviour
{
    [SerializeField] private TMP_Text label;
    [SerializeField] private Vector3 offset = new Vector3(0f, 0.9f, 0f);
    [SerializeField] private Color suspiciousColor = new Color(1f, 0.85f, 0.2f);
    [SerializeField] private Color alertColor = new Color(1f, 0.2f, 0.2f);

    [Header("Ses ve canlılık")]
    [Tooltip("Fark edilme dolarken bip aralığı: boşken uzun, dolarken kısa.")]
    [SerializeField] private Vector2 tickInterval = new Vector2(0.4f, 0.09f);
    [SerializeField, Min(0f)] private float maxJitter = 0.06f;

    private IDetector detector;
    private Transform owner;
    private int lastState;      // 0 boş, 1 ?, 2 !
    private float popTime = -1f;
    private float nextTick;

    private void Awake()
    {
        detector = GetComponentInParent<IDetector>();
        owner = transform.parent;
    }

    private void LateUpdate()
    {
        if (detector == null || label == null) return;

        // Ebeveyn ölçeğinden etkilenmeden sahibinin üstünde dursun.
        if (owner != null) transform.position = owner.position + offset;

        int state = detector.IsAlerted ? 2 : (detector.IsSearching || detector.Detection > 0.05f) ? 1 : 0;
        if (state != lastState)
        {
            if (state > lastState)
            {
                popTime = Time.unscaledTime;
                AudioManager.PlayAt(state == 2 ? SfxId.AlertSpotted : SfxId.AlertSuspicious, transform.position);
            }
            lastState = state;
        }

        // İşaret belirirken büyükten küçüğe "zıplar".
        float pop = popTime >= 0f ? Mathf.Clamp01((Time.unscaledTime - popTime) / 0.25f) : 1f;
        float popScale = 1f + (1f - pop) * (1f - pop) * 0.9f;

        if (state == 2)
        {
            label.text = "!";
            label.color = alertColor;
            float pulse = 1f + Mathf.Sin(Time.unscaledTime * 12f) * 0.12f;
            transform.localScale = Vector3.one * pulse * popScale / LossyParentScale();
        }
        else if (state == 1)
        {
            label.text = "?";
            Color color = suspiciousColor;
            color.a = detector.IsSearching ? 1f : Mathf.Lerp(0.4f, 1f, detector.Detection);
            label.color = color;
            transform.localScale = Vector3.one * popScale / LossyParentScale();

            // Fark edilme dolarken işaret titrer ve bip sesleri sıklaşır.
            float d = detector.Detection;
            if (d > 0.05f && GameManager.InputAllowed)
            {
                transform.position += (Vector3)(Random.insideUnitCircle * maxJitter * d);
                if (Time.unscaledTime >= nextTick)
                {
                    nextTick = Time.unscaledTime + Mathf.Lerp(tickInterval.x, tickInterval.y, d);
                    AudioManager.PlayAt(SfxId.DetectTick, transform.position, 0.6f, 1f + d * 0.6f);
                }
            }
        }
        else
        {
            label.text = "";
        }
    }

    private float LossyParentScale()
    {
        return owner != null ? Mathf.Max(0.01f, owner.lossyScale.x) : 1f;
    }
}
