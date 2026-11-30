using System.Collections;
using UnityEngine;

/// <summary>
/// Hedef objeleri veri kopyalanana kadar gizler; kopyalanınca ortaya çıkarır ve mesaj gösterir.
/// Örnek: çıkış anahtarı en son alınsın diye "DATA COPIED" sonrasında belirir.
/// </summary>
public class RevealOnDataCopied : MonoBehaviour
{
    [SerializeField] private GameObject[] targets;
    [SerializeField] private string message = "Çıkış anahtarı ortaya çıktı!";
    [Tooltip("Mesajın DATA COPIED mesajıyla üst üste binmemesi için bekleme.")]
    [SerializeField, Min(0f)] private float messageDelay = 2.5f;

    private bool revealed;

    private void Start()
    {
        SetTargets(false);
        if (GameManager.Instance == null) Debug.LogError("RevealOnDataCopied: sahnede GameManager yok.", this);
    }

    // Olaya abone olmak yerine her kare bakıyoruz: ucuz ve oyun açıkken scriptler yeniden yüklense bile çalışır.
    private void Update()
    {
        if (revealed) return;

        GameManager game = GameManager.Instance;
        if (game == null || !game.DataCopied) return;

        revealed = true;
        SetTargets(true);
        if (!string.IsNullOrEmpty(message)) StartCoroutine(ShowMessageLater());
    }

    private IEnumerator ShowMessageLater()
    {
        yield return new WaitForSecondsRealtime(messageDelay);
        ScreenMessage.Show(message, new Color(0.2f, 0.9f, 1f), 3f);
    }

    private void SetTargets(bool active)
    {
        foreach (GameObject target in targets)
        {
            if (target != null) target.SetActive(active);
        }
    }
}
