using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Hack ekranı: terminal açınca bulmacayı gösterir ve oyunu durdurur.
/// ESC ile çözmeden çıkılabilir; çözülünce kısa bir "ERİŞİM SAĞLANDI" mesajından sonra kapanır.
/// </summary>
public class HackingScreen : MonoBehaviour
{
    public static HackingScreen Instance { get; private set; }

    [SerializeField] private GameObject panel;
    [SerializeField] private Text titleText;
    [SerializeField] private Text instructionsText;
    [SerializeField] private Text statusText;
    [SerializeField] private NodeLinkPuzzle nodeLinkPuzzle;
    [SerializeField, Min(0f)] private float closeDelay = 0.8f;

    private HackingPuzzle activePuzzle;
    private Action onSolved;

    public bool IsOpen => panel != null && panel.activeSelf;
    public HackingPuzzle ActivePuzzle => activePuzzle;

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

        activePuzzle.Solved += HandleSolved;
        activePuzzle.Begin(config);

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

    private void Update()
    {
        if (!IsOpen || activePuzzle == null || activePuzzle.IsSolved) return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) Close();
    }

    private void HandleSolved()
    {
        statusText.text = "ERİŞİM SAĞLANDI";
        statusText.color = new Color(0.3f, 1f, 0.5f);
        StartCoroutine(CloseAfterDelay());
    }

    private IEnumerator CloseAfterDelay()
    {
        yield return new WaitForSecondsRealtime(closeDelay);
        Action callback = onSolved;
        Close();
        callback?.Invoke();
    }

    private HackingPuzzle GetPuzzle(PuzzleType type)
    {
        switch (type)
        {
            case PuzzleType.NodeLink: return nodeLinkPuzzle;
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
        }
    }
}
