using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Oyun hissi: yakalanınca kısa donma (hit-stop) ve ekran sarsıntısı, alarmda kırmızı flaş,
/// sessiz yürürken ekran kenarlarının kararması. AudioManager prefab'ında yaşar.
/// </summary>
public class GameFeel : MonoBehaviour
{
    public static GameFeel Instance { get; private set; }

    [SerializeField, Min(0f)] private float caughtFreeze = 0.14f;
    [SerializeField, Min(0f)] private float caughtShake = 0.6f;
    [SerializeField, Min(0f)] private float alarmShake = 0.4f;
    [SerializeField, Range(0f, 1f)] private float sneakVignette = 0.38f;
    [SerializeField] private Color alarmFlash = new Color(1f, 0.15f, 0.15f, 0.35f);
    [SerializeField] private Color caughtFlash = new Color(1f, 1f, 1f, 0.45f);

    private float trauma;          // 0..1, karesi sarsıntı genliği
    [SerializeField, HideInInspector] private Image flash, vignette;
    private bool subscribed;
    private float flashAlpha;
    private Color flashColor;
    private float vignetteAlpha;
    private PlayerController player;

    /// <summary>Kameranın bu kareye eklemesi gereken sarsıntı (dünya birimi).</summary>
    public static Vector2 ShakeOffset { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
        if (flash == null) BuildOverlay();
    }

    private void OnEnable()
    {
        if (Instance != null && Instance != this) return;
        Instance = this;
        if (subscribed) return;
        subscribed = true;
        SecurityEvents.PlayerCaught += OnCaught;
        SecurityEvents.AlarmRaised += OnAlarm;
    }

    private void OnDisable()
    {
        if (!subscribed) return;
        subscribed = false;
        SecurityEvents.PlayerCaught -= OnCaught;
        SecurityEvents.AlarmRaised -= OnAlarm;
    }

    public static void Shake(float amount)
    {
        if (Instance != null) Instance.trauma = Mathf.Clamp01(Instance.trauma + amount);
    }

    public static void Flash(Color color)
    {
        if (Instance == null) return;
        Instance.flashColor = color;
        Instance.flashAlpha = color.a;
    }

    private void OnCaught()
    {
        Shake(caughtShake);
        Flash(caughtFlash);
        StartCoroutine(HitStop(caughtFreeze));
    }

    private void OnAlarm(Vector2 _)
    {
        Shake(alarmShake);
        Flash(alarmFlash);
    }

    private IEnumerator HitStop(float duration)
    {
        GameManager game = GameManager.Instance;
        if (game == null || !game.IsPlaying || duration <= 0f) yield break;
        Time.timeScale = 0f;
        yield return new WaitForSecondsRealtime(duration);
        // Bu arada oyun durumu değiştiyse (duraklatma, oyun bitti) zamana dokunma.
        if (GameManager.Instance != null && GameManager.Instance.IsPlaying) Time.timeScale = 1f;
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;

        // Sarsıntı: rastgele gürültü, genlik trauma^2 (küçük sarsıntılar yumuşak kalır).
        trauma = Mathf.MoveTowards(trauma, 0f, dt * 1.2f);
        float amp = trauma * trauma; // 0.4 -> ~5 piksel, 0.6 -> ~11 piksel
        float t = Time.unscaledTime * 30f;
        ShakeOffset = amp > 0.0001f
            ? new Vector2(Mathf.PerlinNoise(t, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, t) - 0.5f) * 2f * amp
            : Vector2.zero;

        flashAlpha = Mathf.MoveTowards(flashAlpha, 0f, dt * 1.4f);
        if (flash != null)
        {
            Color c = flashColor; c.a = flashAlpha;
            flash.color = c;
            flash.enabled = flashAlpha > 0.001f;
        }

        if (player == null) player = FindFirstObjectByType<PlayerController>();
        GameManager game = GameManager.Instance;
        bool sneaking = player != null && player.IsSneaking && (game == null || game.IsPlaying);
        vignetteAlpha = Mathf.MoveTowards(vignetteAlpha, sneaking ? sneakVignette : 0f, dt * 1.8f);
        if (vignette != null)
        {
            vignette.color = new Color(0f, 0f, 0.02f, vignetteAlpha);
            vignette.enabled = vignetteAlpha > 0.001f;
        }
    }

    private void BuildOverlay()
    {
        var canvasGo = new GameObject("FeelOverlay");
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -1; // arayüzün (HUD) altında kalsın

        vignette = FullScreenImage(canvasGo.transform, "SneakVignette", RadialTexture());
        flash = FullScreenImage(canvasGo.transform, "Flash", null);
    }

    private static Image FullScreenImage(Transform parent, string name, Texture2D texture)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var image = go.AddComponent<Image>();
        image.raycastTarget = false;
        if (texture != null) image.sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
        image.enabled = false;
        return image;
    }

    /// <summary>Ortası şeffaf, kenarlara doğru koyulaşan doku.</summary>
    private static Texture2D RadialTexture()
    {
        const int size = 128;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy) / 1.414f;
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 1f, d));
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        tex.SetPixels32(px);
        tex.Apply();
        return tex;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { Instance = null; ShakeOffset = Vector2.zero; }
}
