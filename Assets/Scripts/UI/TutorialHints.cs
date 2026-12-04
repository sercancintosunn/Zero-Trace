using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Kontrol eğitimi: hareket, Shift ile sessiz yürüme, E ile etkileşim, saklanma ve her yeni
/// güvenlik düzeneği için kısa ipuçları. Her ipucu oyuncu o şeyle ilk karşılaştığında bir kez çıkar
/// (PlayerPrefs'te tutulur); oyuncu söyleneni yapınca erkenden kaybolur.
/// GameManager her bölümde otomatik ekler; arayüz koddan kurulur.
/// </summary>
public class TutorialHints : MonoBehaviour
{
    private const string SeenPrefix = "zt.hint.";
    private const float MinShow = 2.5f;
    private const float MaxShow = 8f;
    private const float Gap = 0.8f;

    private class Hint
    {
        public string key, text;
        public Func<bool> trigger;
        public Func<bool> done;
    }

    private readonly List<Hint> hints = new List<Hint>();
    private Hint current;
    private float shownFor, gapTimer = 1.2f, movedFor, sneakFor;
    private bool ePressed;

    private PlayerController player;
    private PlayerInteraction interaction;
    private Transform playerTransform;

    private CanvasGroup group;
    private TextMeshProUGUI label;
    private RectTransform panel;

    /// <summary>Şu an gösterilen ipucunun anahtarı (testler için; yoksa boş).</summary>
    public static string CurrentKey { get; private set; } = "";

    /// <summary>Bütün ipuçlarını yeniden gösterilecek hale getirir.</summary>
    public static void ResetAll()
    {
        foreach (string key in AllKeys) PlayerPrefs.DeleteKey(SeenPrefix + key);
        PlayerPrefs.Save();
    }

    private static readonly string[] AllKeys = { "move", "sneak", "vision", "interact", "hide", "camera", "extract", "laser", "motion", "timeddoor", "relay" };

    private void Start()
    {
        GameObject p = GameObject.FindWithTag("Player");
        if (p != null)
        {
            player = p.GetComponent<PlayerController>();
            interaction = p.GetComponent<PlayerInteraction>();
            playerTransform = p.transform;
        }
        Build();
        Register();
    }

    private void Register()
    {
        Add("move", "<b>WASD</b> ya da <b>ok tuşları</b> ile hareket et.  <b>ESC</b> ile duraklat.",
            () => true, () => movedFor > 1f);
        Add("sneak", "<b>Shift</b> basılı tut: <b>sessiz yürü</b>. Normal adımlarının sesini muhafızlar duvar arkasından bile duyar.",
            () => Seen("move"), () => sneakFor > 1.2f);
        Add("vision", "Muhafızların <b>görüş konisine</b> girme. Koni <color=#FFCC33>sarı</color> olursa şüphelendi, <color=#FF4050>kırmızı</color> olursa seni gördü.",
            () => GuardNear(9f), null);
        Add("hide", "<b>E</b>: dolaba <b>saklan</b>. Girerken görmedilerse içeride seni bulamazlar. Çıkmak için yine <b>E</b>.",
            () => interaction != null && interaction.Focused is HidingSpot, () => ePressed);
        Add("interact", "<b>E</b>: yakındaki şeyle etkileşime geç. Anahtar al, kapı aç, terminali hackle.",
            () => interaction != null && interaction.Focused != null && !(interaction.Focused is HidingSpot), () => ePressed);
        Add("camera", "<b>Kameralar</b> seni görürse alarm çalar ve yakındaki muhafızlar o noktaya koşar. Taradığı alanın dışından geç.",
            () => Near<SecurityCamera>(10f), null);
        Add("extract", "Veri kopyalanırken <b>terminalin yanında kal</b>. Uzaklaşırsan ilerleme durur ama <b>silinmez</b>; tehlike geçince geri dön.",
            () => Terminal.ActiveExtraction != null, null);
        Add("laser", "<b>Lazere</b> değersen alarm çalar. Ritmini izle ya da yakındaki <b>şalterle</b> gücünü kes.",
            () => Near<LaserBarrier>(7f), null);
        Add("motion", "<b>Hareket sensörü</b>: içinde yürüdükçe dolar, Shift bile saklamaz. Dur, boşalmasını bekle, sonra devam et.",
            () => Near<MotionSensorZone>(7f), null);
        Add("timeddoor", "<b>Zamanlı kapı</b>: düğmeye bas, birkaç saniye açık kalır. Koşarsan ses çıkarırsın, Shift ile yetişemeyebilirsin.",
            () => Near<TimedDoor>(6f), null);
        Add("relay", "<b>Güvenlik rölesi</b>: hacklersen bağlı kameralar kısa süre kör olur. Ne zaman kullanacağını planla.",
            () => Near<RelayConsole>(6f), null);
    }

    private void Add(string key, string text, Func<bool> trigger, Func<bool> done) =>
        hints.Add(new Hint { key = key, text = text, trigger = trigger, done = done });

    private static bool Seen(string key) => PlayerPrefs.GetInt(SeenPrefix + key, 0) == 1;

    private void Update()
    {
        // Oyun açıkken scriptler yeniden yüklenirse liste (kaydedilmeyen alan) boşalır: yeniden kur.
        if (hints.Count == 0) Register();

        GameManager game = GameManager.Instance;
        bool playing = game == null || game.IsPlaying;
        float dt = Time.unscaledDeltaTime;

        if (playing && player != null)
        {
            if (player.IsMoving) movedFor += dt;
            if (player.IsMoving && player.IsSneaking) sneakFor += dt;
        }
        Keyboard keyboard = Keyboard.current;
        if (playing && keyboard != null && keyboard.eKey.wasPressedThisFrame) ePressed = true;

        // Oyun durduğunda (duraklatma, hack ekranı, ölüm ekranı) ipucu gizlenir ve süresi işlemez.
        float target = playing && current != null ? 1f : 0f;
        group.alpha = Mathf.MoveTowards(group.alpha, target, dt * 5f);
        if (!playing) return;

        if (current != null)
        {
            shownFor += dt;
            bool finished = current.done != null && shownFor >= MinShow && current.done();
            if (finished || shownFor >= MaxShow) Hide();
            return;
        }

        gapTimer -= dt;
        if (gapTimer > 0f) return;

        foreach (Hint hint in hints)
        {
            if (Seen(hint.key) || !hint.trigger()) continue;
            Show(hint);
            break;
        }
    }

    private void Show(Hint hint)
    {
        current = hint;
        CurrentKey = hint.key;
        shownFor = 0f;
        ePressed = false;
        label.text = hint.text;
        PlayerPrefs.SetInt(SeenPrefix + hint.key, 1);
        PlayerPrefs.Save();
        AudioManager.Play(SfxId.UiClick, 0.35f, 1.3f);
    }

    private void Hide()
    {
        current = null;
        CurrentKey = "";
        gapTimer = Gap;
    }

    private bool GuardNear(float radius)
    {
        if (playerTransform == null) return false;
        foreach (GuardAI guard in GuardAI.Active)
            if (guard != null && guard.isActiveAndEnabled && Vector2.Distance(guard.transform.position, playerTransform.position) < radius) return true;
        return false;
    }

    private float nextScan;
    private readonly Dictionary<Type, bool> nearCache = new Dictionary<Type, bool>();

    // Sahne taraması pahalı: her tür için saniyede dört kez bakılır.
    private bool Near<T>(float radius) where T : MonoBehaviour
    {
        if (playerTransform == null) return false;
        if (Time.unscaledTime >= nextScan)
        {
            nearCache.Clear();
            nextScan = Time.unscaledTime + 0.25f;
        }
        if (nearCache.TryGetValue(typeof(T), out bool cached)) return cached;

        bool found = false;
        foreach (T item in FindObjectsByType<T>())
        {
            if (item.isActiveAndEnabled && Vector2.Distance(item.transform.position, playerTransform.position) < radius) { found = true; break; }
        }
        nearCache[typeof(T)] = found;
        return found;
    }

    private void Build()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 120;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var root = new GameObject("Hint", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
        root.transform.SetParent(transform, false);
        panel = (RectTransform)root.transform;
        panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0f);
        panel.pivot = new Vector2(0.5f, 0f);
        panel.anchoredPosition = new Vector2(0f, 190f);
        panel.sizeDelta = new Vector2(980f, 96f);
        root.GetComponent<Image>().color = new Color(0.02f, 0.06f, 0.09f, 0.82f);
        root.GetComponent<Image>().raycastTarget = false;
        group = root.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;

        var accent = new GameObject("Accent", typeof(RectTransform), typeof(Image));
        accent.transform.SetParent(root.transform, false);
        var art = (RectTransform)accent.transform;
        art.anchorMin = new Vector2(0f, 0f);
        art.anchorMax = new Vector2(0f, 1f);
        art.pivot = new Vector2(0f, 0.5f);
        art.sizeDelta = new Vector2(6f, 0f);
        var accentImg = accent.GetComponent<Image>();
        accentImg.color = new Color(0.2f, 0.9f, 1f, 0.9f);
        accentImg.raycastTarget = false;

        var tag = NewText(root.transform, "Tag", "İPUCU", 17f, new Color(0.35f, 0.9f, 1f));
        tag.fontStyle = FontStyles.Bold;
        tag.characterSpacing = 8f;
        var tagRt = tag.rectTransform;
        tagRt.anchorMin = new Vector2(0f, 1f);
        tagRt.anchorMax = new Vector2(1f, 1f);
        tagRt.pivot = new Vector2(0.5f, 1f);
        tagRt.offsetMin = new Vector2(26f, -30f);
        tagRt.offsetMax = new Vector2(-20f, -8f);

        label = NewText(root.transform, "Text", "", 24f, new Color(0.92f, 0.96f, 1f));
        label.textWrappingMode = TextWrappingModes.Normal;
        var lrt = label.rectTransform;
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.offsetMin = new Vector2(26f, 10f);
        lrt.offsetMax = new Vector2(-20f, -32f);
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
        tmp.alignment = TextAlignmentOptions.TopLeft;
        tmp.raycastTarget = false;
        return tmp;
    }
}
