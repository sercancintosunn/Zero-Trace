using UnityEngine;
using UnityEngine.UI;

/// <summary>Ekranın altında kısa süreli mesaj gösterir ("Kapı kilitli", "DATA COPIED SUCCESSFULLY" gibi).</summary>
public class ScreenMessage : MonoBehaviour
{
    private static ScreenMessage instance;

    [SerializeField] private Text label;
    [SerializeField, Min(0.1f)] private float fadeDuration = 0.4f;

    private float hideAt;

    /// <summary>Son gösterilen mesaj (testler ve hata ayıklama için).</summary>
    public static string LastMessage { get; private set; } = "";

    private void OnEnable()
    {
        instance = this;
        if (label != null) label.text = "";
    }

    private void OnDisable()
    {
        if (instance == this) instance = null;
    }

    public static void Show(string text, float duration = 2.5f) => Show(text, Color.white, duration);

    public static void Show(string text, Color color, float duration = 2.5f)
    {
        LastMessage = text;
        Debug.Log("[Mesaj] " + text);
        if (instance == null || instance.label == null) return;

        instance.label.text = text;
        instance.label.color = color;
        instance.hideAt = Time.unscaledTime + duration;
    }

    private void Update()
    {
        if (label == null || string.IsNullOrEmpty(label.text)) return;

        float remaining = hideAt - Time.unscaledTime;
        if (remaining <= 0f)
        {
            label.text = "";
            return;
        }

        Color color = label.color;
        color.a = Mathf.Clamp01(remaining / fadeDuration);
        label.color = color;
    }
}
