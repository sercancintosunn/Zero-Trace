using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Bir karakterin kafasının üstünde beliren piksel tarzı konuşma balonu.
/// Metin harf harf yazılır, bir süre durur ve söner. Her karakterin aynı anda tek balonu olur.
/// </summary>
public class SpeechBubble : MonoBehaviour
{
    private struct QueuedBubble
    {
        public string text;
        public Color color;
        public float height;
    }

    private const float CharsPerSecond = 45f;
    private const float FontSize = 2.6f;
    private const float MaxWidth = 4.6f;
    private const float Padding = 0.14f;
    private const int MaxQueuePerOwner = 2;

    private static readonly Dictionary<Transform, SpeechBubble> active = new Dictionary<Transform, SpeechBubble>();
    private static readonly Dictionary<Transform, Queue<QueuedBubble>> queues = new Dictionary<Transform, Queue<QueuedBubble>>();
    private static Material unlit;

    /// <summary>
    /// Işıktan etkilenmeyen sprite materyali: sahneler karanlık olduğu için balon her yerde okunur kalsın.
    /// Shader, görüş konisi materyali (VisionCone.mat) kullandığı için derlemeye zaten dahildir.
    /// </summary>
    public static Material Unlit
    {
        get
        {
            if (unlit == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if (shader != null) unlit = new Material(shader) { name = "SpeechBubbleUnlit" };
            }
            return unlit;
        }
    }

    private Transform owner;
    private Vector3 offset;
    private TextMeshPro label;
    private SpriteRenderer back, border, tail;
    private float shownAt, duration;
    private int totalChars;
    private string currentText;

    /// <summary>Şu an bu karakter konuşuyor mu?</summary>
    public static bool IsSpeaking(Transform who) => who != null && active.TryGetValue(who, out var b) && b != null;

    public static void Show(Transform who, string text, Color textColor, float height = 1.35f)
    {
        if (who == null || string.IsNullOrEmpty(text)) return;

        if (active.TryGetValue(who, out SpeechBubble current) && current != null)
        {
            if (current.currentText == text) return;
            if (!queues.TryGetValue(who, out Queue<QueuedBubble> q))
            {
                q = new Queue<QueuedBubble>();
                queues[who] = q;
            }
            if (q.Count < MaxQueuePerOwner)
            {
                foreach (var item in q) if (item.text == text) return;
                q.Enqueue(new QueuedBubble { text = text, color = textColor, height = height });
            }
            return;
        }

        Spawn(who, text, textColor, height);
    }

    private static void Spawn(Transform who, string text, Color textColor, float height)
    {
        var go = new GameObject("SpeechBubble");
        var bubble = go.AddComponent<SpeechBubble>();
        bubble.Build(who, text, textColor, height);
        active[who] = bubble;
    }

    public static void Show(Transform who, string text) => Show(who, text, new Color(0.08f, 0.08f, 0.12f));

    private void Build(Transform who, string text, Color textColor, float height)
    {
        owner = who;
        currentText = text;
        offset = new Vector3(0f, height, 0f);

        border = NewQuad("Border", new Color(0.04f, 0.04f, 0.08f, 1f), 40);
        back = NewQuad("Back", new Color(0.92f, 0.93f, 0.9f, 1f), 41);
        tail = NewQuad("Tail", new Color(0.92f, 0.93f, 0.9f, 1f), 41);

        var textGo = new GameObject("Text");
        textGo.transform.SetParent(transform, false);
        label = textGo.AddComponent<TextMeshPro>();
        if (TMP_Settings.defaultFontAsset != null) label.font = TMP_Settings.defaultFontAsset;
        label.text = text;
        label.fontSize = FontSize;
        label.color = textColor;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.rectTransform.sizeDelta = new Vector2(MaxWidth, 5f);
        label.sortingOrder = 42;
        label.ForceMeshUpdate();

        // Balonu metnin gerçek boyutuna göre kur (sığma payıyla ki son harfler kırpılmasın).
        Vector2 size = label.GetRenderedValues(false);
        size.x = Mathf.Min(size.x + 0.16f, MaxWidth);
        size.y += 0.10f;
        label.rectTransform.sizeDelta = size;
        label.ForceMeshUpdate();

        Vector2 box = size + Vector2.one * Padding * 2f;
        back.transform.localScale = new Vector3(box.x * 32f, box.y * 32f, 1f);
        border.transform.localScale = new Vector3((box.x + 0.0625f) * 32f, (box.y + 0.0625f) * 32f, 1f);
        tail.transform.localScale = new Vector3(4f, 4f, 1f);
        tail.transform.localPosition = new Vector3(0f, -box.y * 0.5f - 0.04f, 0f);

        // Balon tabanı kafanın üstünde dursun.
        offset.y += box.y * 0.5f;

        totalChars = label.textInfo.characterCount;
        label.maxVisibleCharacters = 0;
        shownAt = Time.unscaledTime;
        float typeDuration = totalChars / CharsPerSecond;
        float readDuration = Mathf.Max(1.8f, 1.1f + totalChars * 0.045f);
        duration = typeDuration + readDuration;
        LateUpdate();
    }

    private SpriteRenderer NewQuad(string name, Color color, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Fx.Pixel;
        if (Unlit != null) sr.sharedMaterial = Unlit;
        sr.color = color;
        sr.sortingOrder = order;
        return sr;
    }

    private void LateUpdate()
    {
        if (owner == null || !owner.gameObject.activeInHierarchy) { Destroy(gameObject); return; }

        // Piksel ızgarasına oturt: yazı titremesin.
        Vector3 p = owner.position + offset;
        transform.position = new Vector3(Mathf.Round(p.x * 32f) / 32f, Mathf.Round(p.y * 32f) / 32f, 0f);

        float age = Time.unscaledTime - shownAt;
        label.maxVisibleCharacters = Mathf.Min(totalChars, Mathf.CeilToInt(age * CharsPerSecond));

        float alpha = 1f - Mathf.Clamp01((age - duration) / 0.25f);
        SetAlpha(alpha);
        if (alpha <= 0f) Destroy(gameObject);
    }

    private void SetAlpha(float a)
    {
        foreach (var sr in new[] { back, border, tail })
        {
            Color c = sr.color; c.a = a; sr.color = c;
        }
        label.alpha = a;
    }

    private void OnDestroy()
    {
        if (owner != null && active.TryGetValue(owner, out var b) && b == this)
        {
            active.Remove(owner);
            if (owner.gameObject.activeInHierarchy && queues.TryGetValue(owner, out var q) && q.Count > 0)
            {
                QueuedBubble next = q.Dequeue();
                Spawn(owner, next.text, next.color, next.height);
            }
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        active.Clear();
        queues.Clear();
        unlit = null;
    }
}
