using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Oyunun finali: son bölümden asansörle kaçınca ZERO gerçeği anlar ve konuşur, oyuncu SİL ya da
/// BİRLEŞTİR seçer; seçime göre son metni ve jenerik gelir. Arayüz kodla kurulur.
/// Metinler Lines sınıfında (FinalReveal, EndingDelete, EndingMerge, Credits).
/// </summary>
public class EndingScreen : MonoBehaviour
{
    private static EndingScreen instance;

    private TextMeshProUGUI body;
    private GameObject choices, menuButton;
    private CanvasGroup group;
    private int choice = -1;

    public static bool IsShowing => instance != null;

    public static void Show()
    {
        if (instance != null) return;
        instance = new GameObject("EndingScreen").AddComponent<EndingScreen>();
    }

    private void Awake()
    {
        Build();
        StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        for (float a = 0f; a < 1f; a += Time.unscaledDeltaTime * 0.8f) { group.alpha = a; yield return null; }
        group.alpha = 1f;

        yield return TypeLines(Lines.FinalReveal, "<color=#3EC9E9>ZERO&gt;</color> ".Replace("&gt;", ">"), 1.1f);
        choices.SetActive(true);

        while (choice < 0)
        {
            Keyboard k = Keyboard.current;
            if (k != null && (k.digit1Key.wasPressedThisFrame || k.sKey.wasPressedThisFrame)) Choose(0);
            if (k != null && (k.digit2Key.wasPressedThisFrame || k.bKey.wasPressedThisFrame)) Choose(1);
            yield return null;
        }

        choices.SetActive(false);
        AudioManager.Play(choice == 0 ? SfxId.Caught : SfxId.DataCopied);
        GameFeel.Flash(choice == 0 ? new Color(1f, 1f, 1f, 0.6f) : new Color(0.3f, 1f, 0.9f, 0.5f));
        yield return new WaitForSecondsRealtime(1.2f);
        yield return TypeLines(choice == 0 ? Lines.EndingDelete : Lines.EndingMerge, "", 1.3f);
        yield return new WaitForSecondsRealtime(1.5f);

        body.alignment = TextAlignmentOptions.Center;
        body.text = Lines.Credits;
        body.maxVisibleCharacters = 99999;
        AudioManager.Play(SfxId.LevelComplete);
        menuButton.SetActive(true);
    }

    private IEnumerator TypeLines(string[] lines, string prefix, float pause)
    {
        body.text = "";
        foreach (string line in lines)
        {
            string start = body.text;
            string full = start + prefix + line + "\n\n";
            body.text = full;
            body.ForceMeshUpdate();
            int from = body.textInfo.characterCount - (prefix.Length + line.Length + 2);
            int total = body.textInfo.characterCount;
            for (int c = Mathf.Max(0, from); c <= total; c++)
            {
                body.maxVisibleCharacters = c;
                if (c % 3 == 0) AudioManager.Play(SfxId.KeyPress, 0.25f, 1.3f);
                yield return new WaitForSecondsRealtime(0.025f);
                if (SkipPressed()) { body.maxVisibleCharacters = total; break; }
            }
            yield return new WaitForSecondsRealtime(pause);
        }
    }

    private static bool SkipPressed()
    {
        Keyboard k = Keyboard.current;
        return k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame);
    }

    private void Choose(int c)
    {
        if (choice >= 0) return;
        choice = c;
    }

    private void Build()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 300;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        gameObject.AddComponent<GraphicRaycaster>();
        group = gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;

        var bg = NewRect("Background", transform, Vector2.zero, Vector2.one);
        var bgImg = bg.gameObject.AddComponent<Image>(); bgImg.color = new Color(0.01f, 0.02f, 0.04f, 1f);

        var textRt = NewRect("Body", transform, new Vector2(0.18f, 0.25f), new Vector2(0.82f, 0.88f));
        body = textRt.gameObject.AddComponent<TextMeshProUGUI>();
        if (TMP_Settings.defaultFontAsset != null) body.font = TMP_Settings.defaultFontAsset;
        body.fontSize = 34f; body.color = new Color(0.82f, 0.95f, 0.92f);
        body.alignment = TextAlignmentOptions.TopLeft; body.textWrappingMode = TextWrappingModes.Normal;

        choices = new GameObject("Choices", typeof(RectTransform));
        choices.transform.SetParent(transform, false);
        var crt = (RectTransform)choices.transform; crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 0.14f); crt.sizeDelta = new Vector2(900, 120);
        NewButton(choices.transform, "SİL  [1]", new Vector2(-220, 0), new Color(0.75f, 0.15f, 0.18f), () => Choose(0));
        NewButton(choices.transform, "BİRLEŞTİR  [2]", new Vector2(220, 0), new Color(0.15f, 0.55f, 0.6f), () => Choose(1));
        choices.SetActive(false);

        var menuHolder = new GameObject("MenuHolder", typeof(RectTransform));
        menuHolder.transform.SetParent(transform, false);
        var mrt = (RectTransform)menuHolder.transform; mrt.anchorMin = mrt.anchorMax = new Vector2(0.5f, 0.12f); mrt.sizeDelta = new Vector2(400, 100);
        menuButton = NewButton(menuHolder.transform, "Ana Menü", Vector2.zero, new Color(0.2f, 0.25f, 0.35f), () =>
        {
            instance = null;
            if (GameManager.Instance != null) GameManager.Instance.LoadMainMenu();
            else GameManager.LoadScene(GameManager.MainMenuScene);
        });
        menuButton.SetActive(false);
    }

    private static RectTransform NewRect(string name, Transform parent, Vector2 min, Vector2 max)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform; rt.anchorMin = min; rt.anchorMax = max; rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    private static GameObject NewButton(Transform parent, string label, Vector2 pos, Color color, UnityEngine.Events.UnityAction onClick)
    {
        var go = new GameObject(label, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform; rt.sizeDelta = new Vector2(360, 90); rt.anchoredPosition = pos;
        var img = go.AddComponent<Image>(); img.color = color;
        var b = go.AddComponent<Button>(); b.onClick.AddListener(onClick);
        b.onClick.AddListener(() => AudioManager.Play(SfxId.UiClick));
        var t = NewRect("Label", go.transform, Vector2.zero, Vector2.one).gameObject.AddComponent<TextMeshProUGUI>();
        if (TMP_Settings.defaultFontAsset != null) t.font = TMP_Settings.defaultFontAsset;
        t.text = label; t.fontSize = 34f; t.alignment = TextAlignmentOptions.Center; t.color = Color.white; t.raycastTarget = false;
        return go;
    }

    private void OnDestroy() { if (instance == this) instance = null; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => instance = null;
}
