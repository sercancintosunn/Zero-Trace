using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Not okuma paneli (ekranın alt ortası). Kodla kurulur, sahnede ayrıca bir şey gerekmez.</summary>
public class NoteViewer : MonoBehaviour
{
    private static NoteViewer instance;
    private ReadableNote current;
    private Transform reader;
    private float closeDistance;
    private TextMeshProUGUI titleText, bodyText;
    private GameObject panel;

    public static bool IsShowing(ReadableNote note) => instance != null && instance.current == note && instance.panel.activeSelf;

    public static void Show(ReadableNote note, string title, string body, Transform reader, float closeDistance)
    {
        if (instance == null) instance = new GameObject("NoteViewer").AddComponent<NoteViewer>();
        instance.current = note;
        instance.reader = reader;
        instance.closeDistance = closeDistance;
        instance.titleText.text = title;
        instance.bodyText.text = body + "\n\n<size=70%><color=#8899AA>[E] kapat</color></size>";
        instance.panel.SetActive(true);
    }

    public static void Hide()
    {
        if (instance == null) return;
        instance.panel.SetActive(false);
        instance.current = null;
    }

    private void Awake() => Build();

    private void Update()
    {
        if (!panel.activeSelf) return;
        bool far = current == null || reader == null || Vector2.Distance(reader.position, current.transform.position) > closeDistance;
        bool notPlaying = GameManager.Instance != null && !GameManager.Instance.IsPlaying;
        if (far || notPlaying) Hide();
    }

    private void Build()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 60;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        panel = new GameObject("Panel");
        panel.transform.SetParent(transform, false);
        var rt = panel.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 150f);
        rt.sizeDelta = new Vector2(820f, 300f);
        var bg = panel.AddComponent<Image>();
        bg.color = new Color(0.93f, 0.91f, 0.82f, 0.97f);   // kâğıt rengi
        bg.raycastTarget = false;
        var outline = panel.AddComponent<Outline>();
        outline.effectColor = new Color(0.05f, 0.05f, 0.08f, 1f);
        outline.effectDistance = new Vector2(4f, -4f);

        titleText = NewText(panel.transform, new Vector2(28f, -22f), new Vector2(-28f, -70f), 30f, FontStyles.Bold, true);
        bodyText = NewText(panel.transform, new Vector2(28f, -76f), new Vector2(-28f, -300f + 22f), 25f, FontStyles.Normal, false);
        panel.SetActive(false);
    }

    private static TextMeshProUGUI NewText(Transform parent, Vector2 topLeft, Vector2 bottomRight, float size, FontStyles style, bool title)
    {
        var go = new GameObject(title ? "Title" : "Body");
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f); rt.pivot = new Vector2(0.5f, 1f);
        rt.offsetMin = new Vector2(topLeft.x, bottomRight.y);
        rt.offsetMax = new Vector2(bottomRight.x, topLeft.y);
        var t = go.AddComponent<TextMeshProUGUI>();
        if (TMP_Settings.defaultFontAsset != null) t.font = TMP_Settings.defaultFontAsset;
        t.fontSize = size;
        t.fontStyle = style;
        t.color = new Color(0.12f, 0.11f, 0.1f);
        t.alignment = TextAlignmentOptions.TopLeft;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.raycastTarget = false;
        return t;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => instance = null;
}
