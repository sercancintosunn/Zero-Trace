using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// ZERO'nun oyuncuya yorumları: ekranın sol altında terminal yazısı gibi harf harf akar.
/// Bölüm sahnelerinde (GameManager olan sahnelerde) kendiliğinden kurulur. Olaylar: bölüm başı,
/// yakalanma (son hak ayrı), alarm, hack, şifre parçası, veri kopyalama, dolapta uzun bekleme.
/// </summary>
public class ZeroComms : MonoBehaviour
{
    public static ZeroComms Instance { get; private set; }

    private const float CharsPerSecond = 38f;
    private const float MinGap = 7f;          // yorumlar arası en az süre (yakalanma hariç)
    private const float PanelWidth = 760f;
    private const float MinPanelHeight = 96f;
    private const float MinReadDuration = 2.2f;
    private const float SecondsPerChar = 0.05f;
    private const int MaxQueueSize = 3;

    private TextMeshProUGUI label;
    private Image panel;
    private RectTransform panelRect;
    private Coroutine queueRoutine;
    private readonly Queue<string> pending = new Queue<string>();
    private string currentLine;
    private float lastSaid = -100f;
    private float hiddenSince = -1f;
    private bool hidingCommented, levelStartSaid;
    private GameManager game;
    private PlayerHiding hiding;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (Instance != null || GameManager.Instance == null) return;
        new GameObject("ZeroComms").AddComponent<ZeroComms>();
    }

    /// <summary>Bir yorumu belirli olasılıkla söyler (sık gelen olaylar için).</summary>
    public static void Maybe(string[] lines, float chance)
    {
        if (Instance != null && Random.value < chance) Instance.Say(Lines.Pick(lines));
    }

    public static void Comment(string[] lines, bool force = false)
    {
        if (Instance != null) Instance.Say(Lines.Pick(lines), force);
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        Build();
    }

    private void OnEnable()
    {
        if (Instance == null) Instance = this;
        SecurityEvents.PlayerCaught += OnCaught;
        SecurityEvents.AlarmRaised += OnAlarm;
    }

    private void OnDisable()
    {
        SecurityEvents.PlayerCaught -= OnCaught;
        SecurityEvents.AlarmRaised -= OnAlarm;
        if (game != null) game.DataCopiedChanged -= OnDataCopied;
        if (Instance == this) Instance = null;
    }

    private void Start()
    {
        game = GameManager.Instance;
        if (game != null) game.DataCopiedChanged += OnDataCopied;
        GameObject p = GameObject.FindWithTag("Player");
        if (p != null) hiding = p.GetComponent<PlayerHiding>();
    }

    private void Update()
    {
        if (game == null) return;

        // Bölüm başı: brifing ve asansör girişi bitip oyun başlayınca bir kez.
        if (!levelStartSaid && game.IsPlaying)
        {
            levelStartSaid = true;
            int i = Mathf.Clamp(game.LevelIndex, 0, Lines.ZeroLevelStart.Length - 1);
            if (game.LevelIndex >= 0) StartCoroutine(SayLater(Lines.ZeroLevelStart[i], 1.2f));
        }

        // Dolapta uzun süre kalırsa bir kez iğneler.
        bool hidden = hiding != null && hiding.IsHidden && game.IsPlaying;
        if (!hidden) { hiddenSince = -1f; hidingCommented = false; }
        else
        {
            if (hiddenSince < 0f) hiddenSince = Time.time;
            if (!hidingCommented && Time.time - hiddenSince > 20f)
            {
                hidingCommented = true;
                Comment(Lines.ZeroHidingLong);
            }
        }
    }

    private void OnCaught() => StartCoroutine(CaughtComment());

    private IEnumerator CaughtComment()
    {
        // GameManager hakları düşürsün, sonra kaç hak kaldığına bak.
        yield return new WaitForSecondsRealtime(0.5f);
        if (game == null || game.State == GameManager.GameState.GameOver) yield break;
        Say(Lines.Pick(game.Lives == 1 ? Lines.ZeroLastLife : Lines.ZeroCaught), force: true);
    }

    private void OnAlarm(Vector2 _) => Comment(Lines.ZeroAlarm);

    private void OnDataCopied()
    {
        if (game != null && game.DataCopied) StartCoroutine(SayLater(Lines.Pick(Lines.ZeroDataCopied), 1.5f, force: true));
    }

    private IEnumerator SayLater(string text, float delay, bool force = false)
    {
        yield return new WaitForSecondsRealtime(delay);
        Say(text, force);
    }

    public void Say(string text, bool force = false)
    {
        if (string.IsNullOrEmpty(text)) return;
        if (!force && Time.unscaledTime - lastSaid < MinGap) return;
        if (text == currentLine || pending.Contains(text)) return;

        lastSaid = Time.unscaledTime;
        if (pending.Count >= MaxQueueSize)
        {
            if (!force) return;
            pending.Dequeue();
        }
        pending.Enqueue(text);
        if (queueRoutine == null) queueRoutine = StartCoroutine(ProcessQueue());
    }

    private IEnumerator ProcessQueue()
    {
        while (pending.Count > 0)
        {
            currentLine = pending.Dequeue();
            yield return Type(currentLine);
            currentLine = null;
        }
        queueRoutine = null;
    }

    private IEnumerator Type(string text)
    {
        label.maxVisibleCharacters = 0;
        label.text = "<color=#3EC9E9>ZERO></color> " + text;
        SetAlpha(1f);
        panel.enabled = label.enabled = true;

        label.ForceMeshUpdate(ignoreActiveState: true);
        float preferredH = label.GetPreferredValues(label.text, PanelWidth - 36f, 0f).y;
        panelRect.sizeDelta = new Vector2(PanelWidth, Mathf.Max(MinPanelHeight, preferredH + 32f));
        LayoutRebuilder.ForceRebuildLayoutImmediate(panelRect);
        label.ForceMeshUpdate(ignoreActiveState: true);

        int total = label.textInfo.characterCount;
        if (total <= 0) total = text.Length + 6;

        float elapsed = 0f;
        int lastSfxChar = -1;
        while (elapsed * CharsPerSecond < total)
        {
            elapsed += Time.unscaledDeltaTime;
            int shown = Mathf.Min(total, Mathf.FloorToInt(elapsed * CharsPerSecond));
            label.maxVisibleCharacters = shown;
            if (shown > lastSfxChar && shown % 3 == 0)
            {
                lastSfxChar = shown;
                AudioManager.Play(SfxId.KeyPress, 0.25f, 1.4f);
            }
            yield return null;
        }
        label.maxVisibleCharacters = int.MaxValue;

        float readDuration = Mathf.Max(MinReadDuration, 1.6f + total * SecondsPerChar);
        yield return new WaitForSecondsRealtime(readDuration);

        for (float a = 1f; a > 0f; a -= Time.unscaledDeltaTime * 3f)
        {
            SetAlpha(a);
            yield return null;
        }
        panel.enabled = label.enabled = false;
    }

    private void SetAlpha(float a)
    {
        label.alpha = a;
        Color c = panel.color; c.a = 0.78f * a; panel.color = c;
    }

    private void Build()
    {
        var canvasGo = new GameObject("ZeroCommsCanvas");
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        var panelGo = new GameObject("Panel");
        panelGo.transform.SetParent(canvasGo.transform, false);
        panelRect = panelGo.AddComponent<RectTransform>();
        panelRect.anchorMin = panelRect.anchorMax = panelRect.pivot = new Vector2(0f, 0f);
        panelRect.anchoredPosition = new Vector2(32f, 32f);
        panelRect.sizeDelta = new Vector2(PanelWidth, MinPanelHeight);
        panel = panelGo.AddComponent<Image>();
        panel.color = new Color(0.02f, 0.03f, 0.06f, 0.78f);
        panel.raycastTarget = false;

        var textGo = new GameObject("Text");
        textGo.transform.SetParent(panelGo.transform, false);
        var trt = textGo.AddComponent<RectTransform>();
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(18f, 12f); trt.offsetMax = new Vector2(-18f, -12f);
        label = textGo.AddComponent<TextMeshProUGUI>();
        if (TMP_Settings.defaultFontAsset != null) label.font = TMP_Settings.defaultFontAsset;
        label.fontSize = 26f;
        label.color = new Color(0.75f, 0.95f, 0.9f);
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.overflowMode = TextOverflowModes.Overflow;
        label.raycastTarget = false;

        panel.enabled = label.enabled = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Instance = null;
}
