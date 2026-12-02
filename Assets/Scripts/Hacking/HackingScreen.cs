using System;
using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// Hack ekranı: terminal açınca bulmacayı gösterir ve oyunu durdurur.
/// ESC ile çözmeden çıkılabilir (ESC'yi PauseMenu yönetir); çözülünce kısa bir "ERİŞİM SAĞLANDI" mesajından sonra kapanır.
/// </summary>
public class HackingScreen : MonoBehaviour
{
    public static HackingScreen Instance { get; private set; }

    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text instructionsText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private NodeLinkPuzzle nodeLinkPuzzle;
    [SerializeField] private PasswordPuzzle passwordPuzzle;
    [SerializeField, Min(0f)] private float closeDelay = 0.8f;

    private HackingPuzzle activePuzzle;
    private Action onSolved;

    public bool IsOpen => panel != null && panel.activeSelf;
    public HackingPuzzle ActivePuzzle => activePuzzle;

    /// <summary>Bulmaca açık ve henüz çözülmediyse ESC ile kapatılabilir.</summary>
    public bool CanCancel => IsOpen && activePuzzle != null && !activePuzzle.IsSolved;

    private void OnEnable() => Instance = this;

    private void OnDisable()
    {
        if (Instance == this) Instance = null;
    }

    private void Awake()
    {
        if (panel != null) panel.SetActive(false);
    }

    public void Open(PuzzleType type, string config, Action solvedCallback)
    {
        activePuzzle = GetPuzzle(type);
        if (activePuzzle == null)
        {
            Debug.LogError("HackingScreen: bu bulmaca türü için arayüz yok: " + type, this);
            return;
        }

        onSolved = solvedCallback;
        panel.SetActive(true);
        SetTexts(type);
        statusText.text = "BAĞLANTI BEKLENİYOR...";
        statusText.color = new Color(0.6f, 1f, 0.7f);

        SetPuzzleVisible(nodeLinkPuzzle, activePuzzle == nodeLinkPuzzle);
        SetPuzzleVisible(passwordPuzzle, activePuzzle == passwordPuzzle);
        activePuzzle.Solved += HandleSolved;
        activePuzzle.Begin(config);
        AudioManager.Play(SfxId.HackOpen);

        if (GameManager.Instance != null) GameManager.Instance.SetState(GameManager.GameState.Hacking);
    }

    public void Close()
    {
        if (!IsOpen) return;

        if (activePuzzle != null) activePuzzle.Solved -= HandleSolved;
        activePuzzle = null;
        onSolved = null;
        panel.SetActive(false);

        if (GameManager.Instance != null && GameManager.Instance.State == GameManager.GameState.Hacking)
        {
            GameManager.Instance.SetState(GameManager.GameState.Playing);
        }
    }

    private void HandleSolved()
    {
        statusText.text = "ERİŞİM SAĞLANDI";
        AudioManager.Play(SfxId.HackSuccess);
        statusText.color = new Color(0.3f, 1f, 0.5f);
        StartCoroutine(CloseAfterDelay());
    }

    private IEnumerator CloseAfterDelay()
    {
        yield return new WaitForSecondsRealtime(closeDelay);
        Action callback = onSolved;
        Close();
        callback?.Invoke();
        ZeroComms.Comment(Lines.ZeroHackSolved);
    }

    private static void SetPuzzleVisible(HackingPuzzle puzzle, bool visible)
    {
        if (puzzle != null) puzzle.gameObject.SetActive(visible);
    }

    private HackingPuzzle GetPuzzle(PuzzleType type)
    {
        switch (type)
        {
            case PuzzleType.NodeLink: return nodeLinkPuzzle;
            case PuzzleType.Password: return passwordPuzzle;
            default: return null;
        }
    }

    private void SetTexts(PuzzleType type)
    {
        switch (type)
        {
            case PuzzleType.NodeLink:
                titleText.text = "TERMİNAL // DÜĞÜM BAĞLAMA";
                instructionsText.text = "Aynı renkteki düğümleri fareyle sürükleyerek bağla. Hatlar kesişemez.\nESC: çık";
                break;
            case PuzzleType.Password:
                titleText.text = "TERMİNAL // ŞİFRE GİRİŞİ";
                instructionsText.text = "Haritadaki bilgisayarlardan topladığın şifre parçalarını sırayla gir.\nKlavyeden 0-9 / A-F yazabilirsin. Enter: gir, ESC: çık";
                break;
        }
    }
}
