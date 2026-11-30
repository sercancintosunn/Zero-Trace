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

    private IDetector detector;
    private Transform owner;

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

        if (detector.IsAlerted)
        {
            label.text = "!";
            label.color = alertColor;
            float pulse = 1f + Mathf.Sin(Time.unscaledTime * 12f) * 0.12f;
            transform.localScale = Vector3.one * pulse / LossyParentScale();
        }
        else if (detector.IsSearching || detector.Detection > 0.05f)
        {
            label.text = "?";
            Color color = suspiciousColor;
            color.a = detector.IsSearching ? 1f : Mathf.Lerp(0.4f, 1f, detector.Detection);
            label.color = color;
            transform.localScale = Vector3.one / LossyParentScale();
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
