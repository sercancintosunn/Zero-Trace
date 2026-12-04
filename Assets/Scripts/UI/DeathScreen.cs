using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Yakalanınca 3 saniyelik ölüm ekranı: "TESPİT EDİLDİN", kalan haklar ve geri sayım.
/// Bu sırada oyun zamanı durur; süre dolunca oyuncu kontrol noktasında doğar.
/// Arayüz koddan kurulur, sahneye bir şey eklemek gerekmez.
/// </summary>
public class DeathScreen : MonoBehaviour
{
    public const float Duration = 3f;

    private static DeathScreen instance;

    private CanvasGroup group;
    private RectTransform titleRect;
    private TextMeshProUGUI title, livesText, countdownText;
    private Image glitchBar;
    private Coroutine running;

    /// <summary>Ölüm ekranı şu an açık mı (testler için).</summary>
    public static bool IsShowing => instance != null && instance.running != null;

    public static void Show(int livesLeft, int maxLives, Action onFinished)
    {
        if (instance == null) instance = new GameObject("Death Screen").AddComponent<DeathScreen>();
        if (instance.running != null) instance.StopCoroutine(instance.running);
        instance.running = instance.StartCoroutine(instance.Play(livesLeft, maxLives, onFinished));
    }

    private void Awake() => Build();

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private IEnumerator Play(int livesLeft, int maxLives, Action onFinished)
    {
        group.gameObject.SetActive(true);
        livesText.text = $"KALAN YAKALANMA HAKKI:  <b>{livesLeft} / {maxLives}</b>";
        livesText.color = livesLeft <= 1 ? new Color(1f, 0.4f, 0.4f) : new Color(0.85f, 0.9f, 0.95f);

        for (float t = 0f; t < Duration; t += Time.unscaledDeltaTime)
        {
            // Hızlı kararma, sonda yumuşak açılma: oyuncu doğduğu yeri hemen görsün.
            float fadeIn = Mathf.Clamp01(t / 0.25f);
            float fadeOut = Mathf.Clamp01((Duration - t) / 0.35f);
            group.alpha = Mathf.Min(fadeIn, fadeOut);

            // Başlıkta ilk anlarda bozulma titremesi, sonra sakinleşir.
            float glitch = Mathf.Clamp01(1f - t / 0.9f);
            float jitter = (Mathf.PerlinNoise(t * 40f, 0.3f) - 0.5f) * 26f * glitch;
            titleRect.anchoredPosition = new Vector2(jitter, 60f);
            title.characterSpacing = Mathf.Lerp(18f, 6f, Smooth(Mathf.Clamp01(t / 0.6f)));

            float barY = Mathf.Repeat(t * 0.8f, 1f);
            glitchBar.rectTransform.anchorMin = new Vector2(0f, barY);
            glitchBar.rectTransform.anchorMax = new Vector2(1f, barY + 0.012f);

            int left = Mathf.CeilToInt(Duration - t);
            countdownText.text = $"Kontrol noktasına dönülüyor   <b>{Mathf.Max(1, left)}</b>";
            yield return null;
        }

        group.alpha = 0f;
        group.gameObject.SetActive(false);
        running = null;
        onFinished?.Invoke();
    }

    private static float Smooth(float x) => x * x * (3f - 2f * x);

    private void Build()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 150; // HUD'un üstünde, duraklatma menüsünün altında kalması önemli değil: o sırada açılamaz
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var root = new GameObject("Root", typeof(RectTransform), typeof(CanvasGroup));
        root.transform.SetParent(transform, false);
        Stretch((RectTransform)root.transform);
        group = root.GetComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;

        // Koyu kırmızıya çalan perde: arkadaki sahne hafifçe seçilir.
        var bg = NewImage(root.transform, "Backdrop", new Color(0.09f, 0.01f, 0.02f, 0.86f));
        Stretch(bg.rectTransform);

        glitchBar = NewImage(root.transform, "Glitch", new Color(1f, 0.2f, 0.25f, 0.08f));

        title = NewText(root.transform, "Title", "TESPİT EDİLDİN", 96f, new Color(1f, 0.22f, 0.25f));
        title.fontStyle = FontStyles.Bold;
        titleRect = title.rectTransform;
        titleRect.anchoredPosition = new Vector2(0f, 60f);

        livesText = NewText(root.transform, "Lives", "", 30f, Color.white);
        livesText.rectTransform.anchoredPosition = new Vector2(0f, -40f);

        countdownText = NewText(root.transform, "Countdown", "", 26f, new Color(0.7f, 0.75f, 0.8f));
        countdownText.rectTransform.anchoredPosition = new Vector2(0f, -100f);

        root.SetActive(false);
    }

    private static Image NewImage(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    private static TextMeshProUGUI NewText(Transform parent, string name, string text, float size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        if (TMP_Settings.defaultFontAsset != null) tmp.font = TMP_Settings.defaultFontAsset;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        var rt = tmp.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(1600f, 120f);
        return tmp;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }
}
