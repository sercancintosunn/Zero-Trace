using UnityEngine;

/// <summary>
/// E ile okunan ofis notu, e-posta ya da pano yazısı. Okurken oyun durmaz: muhafızlar yürümeye devam eder.
/// Not, tekrar E'ye basınca, oyuncu uzaklaşınca ya da oyun durumu değişince kapanır.
/// </summary>
public class ReadableNote : MonoBehaviour, IInteractable
{
    [SerializeField] private string title = "Not";
    [SerializeField, TextArea(3, 8)] private string body = "";
    [SerializeField, Min(0.5f)] private float closeDistance = 2.6f;

    public string Prompt => NoteViewer.IsShowing(this) ? "Notu kapat" : $"Oku: {title}";

    public void Configure(string noteTitle, string noteBody)
    {
        title = noteTitle;
        body = noteBody;
    }

    public void Interact(GameObject player)
    {
        if (NoteViewer.IsShowing(this)) { NoteViewer.Hide(); return; }
        NoteViewer.Show(this, title, body, player.transform, closeDistance);
        AudioManager.Play(SfxId.FragmentRead, 0.5f, 0.8f);
    }
}
