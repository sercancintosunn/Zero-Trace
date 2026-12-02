using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Ana bilgisayar terminali. E ile hack bulmacasını açar; çözülünce veri çıkarma başlar.
/// Çubuk yalnızca oyuncu terminalin yakınındayken (ve dolapta değilken) dolar.
/// </summary>
public class Terminal : MonoBehaviour, IInteractable
{
    public enum Phase { Locked, Extracting, Done }

    [SerializeField] private PuzzleType puzzleType = PuzzleType.NodeLink;
    [Tooltip("Bulmaca ayarı. Düğüm bağlama: harf = renk, nokta = boş kare. Şifre: parçalar | ile ayrılır (ör. 7F|4C|9A).")]
    [SerializeField, TextArea(3, 8)] private string puzzleConfig = "R.G.Y\n.....\n..B..\n.G...\nRB..Y";
    [SerializeField, Min(0.5f)] private float extractionDuration = 10f;
    [SerializeField, Min(0.5f)] private float extractionRadius = 2.5f;
    [Tooltip("Veri kopyalanınca terminalin alacağı görsel (boşsa değişmez).")]
    [SerializeField] private Sprite doneSprite;

    /// <summary>Şu an veri çıkarılan terminal (arayüz çubuğu bunu gösterir).</summary>
    public static Terminal ActiveExtraction { get; private set; }

    private Transform player;
    private PlayerHiding playerHiding;
    private float nextTick;

    public Phase CurrentPhase { get; private set; } = Phase.Locked;
    public float Progress { get; private set; }
    public bool PlayerInRange { get; private set; }
    public float ExtractionRadius => extractionRadius;

    // ---------- Şifre parçaları (PuzzleType.Password) ----------

    private bool[] revealedFragments;

    public bool UsesFragments => puzzleType == PuzzleType.Password;
    public string[] Fragments => puzzleConfig.Trim().Split('|');
    public bool IsFragmentRevealed(int index) =>
        revealedFragments != null && index >= 0 && index < revealedFragments.Length && revealedFragments[index];

    /// <summary>Haritadaki bir bilgisayar okununca çağrılır. Yakalanınca bilgi kaybolmaz.</summary>
    public void RevealFragment(int index)
    {
        string[] fragments = Fragments;
        if (revealedFragments == null || revealedFragments.Length != fragments.Length) revealedFragments = new bool[fragments.Length];
        if (index < 0 || index >= fragments.Length) return;
        revealedFragments[index] = true;
    }

    /// <summary>Bulmacaya giden ayar: şifre için hangi parçaların bulunduğu da eklenir ("7F|4C|9A#101").</summary>
    private string RuntimeConfig()
    {
        if (!UsesFragments) return puzzleConfig;

        string[] fragments = Fragments;
        var mask = new char[fragments.Length];
        for (int i = 0; i < fragments.Length; i++) mask[i] = IsFragmentRevealed(i) ? '1' : '0';
        return string.Join("|", fragments) + "#" + new string(mask);
    }

    public string Prompt
    {
        get
        {
            switch (CurrentPhase)
            {
                case Phase.Locked: return "Terminali hackle";
                case Phase.Extracting: return "Veri kopyalanıyor...";
                default: return "Veri kopyalandı";
            }
        }
    }

    private void Awake()
    {
        GameObject playerObject = GameObject.FindWithTag("Player");
        if (playerObject != null)
        {
            player = playerObject.transform;
            playerHiding = playerObject.GetComponent<PlayerHiding>();
        }
    }

    private void OnDisable()
    {
        if (ActiveExtraction == this) ActiveExtraction = null;
    }

    public void Interact(GameObject interactor)
    {
        switch (CurrentPhase)
        {
            case Phase.Locked:
                if (HackingScreen.Instance == null)
                {
                    Debug.LogError("Terminal: sahnede HackingScreen yok (GameUI prefab'ını ekle).", this);
                    return;
                }
                HackingScreen.Instance.Open(puzzleType, RuntimeConfig(), StartExtraction);
                break;
            case Phase.Extracting:
                ScreenMessage.Show("Veri kopyalanıyor... terminalin yakınında kal.");
                break;
            case Phase.Done:
                ScreenMessage.Show("Veri zaten kopyalandı. Çıkışa git!");
                break;
        }
    }

    private void StartExtraction()
    {
        CurrentPhase = Phase.Extracting;
        ActiveExtraction = this;
        ScreenMessage.Show("Veri çıkarma başladı. Terminalin yakınında kal!", new Color(0.6f, 1f, 0.7f));
    }

    private void Update()
    {
        if (CurrentPhase != Phase.Extracting || player == null) return;

        bool hidden = playerHiding != null && playerHiding.IsHidden;
        PlayerInRange = !hidden && Vector2.Distance(player.position, transform.position) <= extractionRadius;

        if (!PlayerInRange || !GameManager.InputAllowed) return;

        Progress = Mathf.Clamp01(Progress + Time.deltaTime / extractionDuration);
        if (Time.time >= nextTick)
        {
            // Veri aktıkça tıkırtı hızlanır ve incelir: ne kadar kaldığı kulaktan da anlaşılır.
            nextTick = Time.time + Mathf.Lerp(0.6f, 0.25f, Progress);
            AudioManager.Play(SfxId.ExtractTick, 0.35f, 1f + Progress * 0.6f);
        }
        if (Progress >= 1f) FinishExtraction();
    }

    private void FinishExtraction()
    {
        CurrentPhase = Phase.Done;
        if (ActiveExtraction == this) ActiveExtraction = null;
        if (GameManager.Instance != null) GameManager.Instance.SetDataCopied();
        ScreenMessage.Show("DATA COPIED SUCCESSFULLY", new Color(0.3f, 1f, 0.5f), 3.5f);
        if (doneSprite != null && TryGetComponent(out SpriteRenderer spriteRenderer)) spriteRenderer.sprite = doneSprite;
        var screenLight = GetComponentInChildren<Light2D>();
        if (screenLight != null)
        {
            screenLight.color = new Color(0.3f, 0.9f, 1f);
            StartCoroutine(LightBurst(screenLight));
        }
        AudioManager.Play(SfxId.DataCopied);
        Fx.Punch(transform, 0.2f, 0.35f);
        GameFeel.Flash(new Color(0.3f, 1f, 0.9f, 0.18f));
    }

    /// <summary>Veri kopyalanınca ekran ışığı bir an parlar, sonra yerine döner.</summary>
    private System.Collections.IEnumerator LightBurst(Light2D screenLight)
    {
        float baseIntensity = screenLight.intensity;
        float baseRadius = screenLight.pointLightOuterRadius;
        const float duration = 0.8f;
        for (float e = 0f; e < duration; e += Time.unscaledDeltaTime)
        {
            float k = 1f - e / duration;
            screenLight.intensity = baseIntensity * (1f + 2.5f * k * k);
            screenLight.pointLightOuterRadius = baseRadius * (1f + 0.8f * k);
            yield return null;
        }
        screenLight.intensity = baseIntensity;
        screenLight.pointLightOuterRadius = baseRadius;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.3f, 1f, 0.5f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, extractionRadius);
    }
}
