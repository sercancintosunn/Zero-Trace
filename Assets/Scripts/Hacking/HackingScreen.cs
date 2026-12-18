using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Hack ekranı: terminal açınca bulmacayı gösterir ve oyunu durdurur.
/// ESC ile çözmeden çıkılabilir (ESC'yi PauseMenu yönetir); çözülünce kısa bir "ERİŞİM SAĞLANDI" mesajından sonra kapanır.
/// Bulmacalar türlerine göre bulunur; panelde olmayan bulmaca sınıfları açılışta kodla oluşturulur
/// (yeni bulmaca eklemek için bkz. HackingPuzzle açıklaması).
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
    private readonly List<HackingPuzzle> puzzles = new List<HackingPuzzle>();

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
        CollectPuzzles();
        if (panel != null) panel.SetActive(false);
    }

    /// <summary>Paneldeki bulmacaları toplar, eksik bulmaca sınıflarını oluşturur.</summary>
    private void CollectPuzzles()
    {
        puzzles.Clear();
        if (nodeLinkPuzzle != null) puzzles.Add(nodeLinkPuzzle);
        if (passwordPuzzle != null) puzzles.Add(passwordPuzzle);
        if (panel != null)
            foreach (HackingPuzzle p in panel.GetComponentsInChildren<HackingPuzzle>(true))
                if (!puzzles.Contains(p)) puzzles.Add(p);

        var present = new HashSet<Type>();
        foreach (HackingPuzzle p in puzzles) present.Add(p.GetType());

        foreach (Type t in typeof(HackingPuzzle).Assembly.GetTypes())
        {
            if (t.IsAbstract || !typeof(HackingPuzzle).IsAssignableFrom(t) || present.Contains(t)) continue;
            puzzles.Add(CreatePuzzle(t));
        }
    }

    private HackingPuzzle CreatePuzzle(Type type)
    {
        var go = new GameObject(type.Name, typeof(RectTransform));
        go.SetActive(false);
        var rt = (RectTransform)go.transform;
        // Düğüm bağlama bulmacasıyla aynı alanı kaplasın (başlık ve durum yazısının arası).
        if (nodeLinkPuzzle != null && nodeLinkPuzzle.transform is RectTransform reference)
        {
            rt.SetParent(reference.parent, false);
            rt.anchorMin = reference.anchorMin;
            rt.anchorMax = reference.anchorMax;
            rt.pivot = reference.pivot;
            rt.sizeDelta = reference.sizeDelta;
            rt.anchoredPosition = reference.anchoredPosition;
        }
        else
        {
            rt.SetParent(panel != null ? panel.transform : transform, false);
            rt.anchorMin = new Vector2(0.15f, 0.15f);
            rt.anchorMax = new Vector2(0.85f, 0.8f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
        return (HackingPuzzle)go.AddComponent(type);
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
        bool customLayout = activePuzzle.UsesCustomLayout;
        if (titleText != null) { titleText.gameObject.SetActive(!customLayout); titleText.text = activePuzzle.Title; }
        if (instructionsText != null) { instructionsText.gameObject.SetActive(!customLayout); instructionsText.text = activePuzzle.Instructions; }
        if (statusText != null)
        {
            statusText.gameObject.SetActive(!customLayout);
            statusText.text = "BAĞLANTI BEKLENİYOR...";
            statusText.color = new Color(0.6f, 1f, 0.7f);
        }
        var panelBg = panel.GetComponent<UnityEngine.UI.Image>();
        if (panelBg != null) panelBg.enabled = !customLayout;

        foreach (HackingPuzzle p in puzzles) SetPuzzleVisible(p, p == activePuzzle);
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
        if (puzzles.Count == 0) CollectPuzzles();
        foreach (HackingPuzzle p in puzzles)
            if (p != null && p.Kind == type) return p;
        return null;
    }
}
