using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Veri çıkarma sırasında ekranın üstünde ilerleme çubuğu ve yüzde gösterir.</summary>
public class ExtractionBarUI : MonoBehaviour
{
    [SerializeField] private GameObject root;
    [SerializeField] private Image fill;
    [SerializeField] private TMP_Text label;

    private void Update()
    {
        Terminal terminal = Terminal.ActiveExtraction;
        bool visible = terminal != null;
        if (root.activeSelf != visible) root.SetActive(visible);
        if (!visible) return;

        fill.fillAmount = terminal.Progress;
        int percent = Mathf.FloorToInt(terminal.Progress * 100f);
        if (terminal.PlayerInRange)
        {
            label.text = $"VERİ KOPYALANIYOR... %{percent}";
            label.color = new Color(0.6f, 1f, 0.7f);
        }
        else
        {
            label.text = $"BAĞLANTI KESİLDİ — TERMİNALE DÖN  %{percent}";
            label.color = new Color(1f, 0.75f, 0.3f);
        }
    }
}
