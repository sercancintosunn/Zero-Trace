using UnityEngine;

/// <summary>
/// Haritaya dağılmış bilgisayar: E ile okununca terminal şifresinin bir parçasını açığa çıkarır.
/// Parçanın metni terminalin ayarından gelir; tek doğru kaynak terminaldir.
/// </summary>
public class CodeFragment : MonoBehaviour, IInteractable
{
    [SerializeField] private Terminal terminal;
    [Tooltip("Şifredeki sıra (0 = ilk parça).")]
    [SerializeField, Min(0)] private int fragmentIndex;
    [SerializeField] private Color readColor = new Color(0.45f, 0.55f, 0.6f);

    private SpriteRenderer spriteRenderer;

    public bool IsRead => terminal != null && terminal.IsFragmentRevealed(fragmentIndex);
    public string Prompt => IsRead ? "Bilgisayar (okundu)" : "Bilgisayarı oku";

    private void Awake() => spriteRenderer = GetComponent<SpriteRenderer>();

    public void Interact(GameObject player)
    {
        if (terminal == null)
        {
            Debug.LogError("CodeFragment: terminal atanmamış.", this);
            return;
        }

        string[] fragments = terminal.Fragments;
        if (fragmentIndex >= fragments.Length) return;

        terminal.RevealFragment(fragmentIndex);
        AudioManager.Play(SfxId.FragmentRead);
        ZeroComms.Maybe(Lines.ZeroFragment, 0.6f);
        Fx.Punch(transform, 0.15f);
        ScreenMessage.Show($"Şifre parçası {fragmentIndex + 1}/{fragments.Length}: <b>{fragments[fragmentIndex]}</b>",
                           new Color(0.4f, 0.9f, 1f), 3.5f);

        // Okunduğunu görsel olarak belli et (vurgu kalktığında bu renk kalsın diye highlight'a da bildir).
        if (spriteRenderer != null) spriteRenderer.color = readColor;
        var highlight = GetComponent<InteractableHighlight>();
        if (highlight != null) highlight.SetBaseColor(readColor);
    }
}
