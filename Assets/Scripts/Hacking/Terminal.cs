using UnityEngine;

/// <summary>
/// Ana bilgisayar terminali. E ile hack bulmacasını açar; çözülünce veri çıkarma başlar.
/// Çubuk yalnızca oyuncu terminalin yakınındayken (ve dolapta değilken) dolar.
/// </summary>
public class Terminal : MonoBehaviour, IInteractable
{
    public enum Phase { Locked, Extracting, Done }

    [SerializeField] private PuzzleType puzzleType = PuzzleType.NodeLink;
    [Tooltip("Bulmaca ayarı. Düğüm bağlama için: harf = renk, nokta = boş kare.")]
    [SerializeField, TextArea(3, 8)] private string puzzleConfig = "R.G.Y\n.....\n..B..\n.G...\nRB..Y";
    [SerializeField, Min(0.5f)] private float extractionDuration = 10f;
    [SerializeField, Min(0.5f)] private float extractionRadius = 2.5f;

    /// <summary>Şu an veri çıkarılan terminal (arayüz çubuğu bunu gösterir).</summary>
    public static Terminal ActiveExtraction { get; private set; }

    private Transform player;
    private PlayerHiding playerHiding;

    public Phase CurrentPhase { get; private set; } = Phase.Locked;
    public float Progress { get; private set; }
    public bool PlayerInRange { get; private set; }
    public float ExtractionRadius => extractionRadius;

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
                HackingScreen.Instance.Open(puzzleType, puzzleConfig, StartExtraction);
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
        if (Progress >= 1f) FinishExtraction();
    }

    private void FinishExtraction()
    {
        CurrentPhase = Phase.Done;
        if (ActiveExtraction == this) ActiveExtraction = null;
        if (GameManager.Instance != null) GameManager.Instance.SetDataCopied();
        ScreenMessage.Show("DATA COPIED SUCCESSFULLY", new Color(0.3f, 1f, 0.5f), 3.5f);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.3f, 1f, 0.5f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, extractionRadius);
    }
}
