using UnityEngine;
using UnityEngine.UI;

/// <summary>Bir muhafız seni kovalarken ekran kenarlarını kırmızı parlatır.</summary>
public class AlertVignette : MonoBehaviour
{
    [SerializeField] private Image[] edges;
    [SerializeField, Range(0f, 1f)] private float maxAlpha = 0.55f;
    [SerializeField, Min(0.1f)] private float fadeSpeed = 4f;

    private float intensity;

    /// <summary>Şu an kovalanıyor mu (testler ve diğer sistemler için).</summary>
    public static bool AnyGuardChasing
    {
        get
        {
            foreach (GuardAI guard in GuardAI.Active)
            {
                if (guard != null && guard.IsAlerted) return true;
            }
            return false;
        }
    }

    private void Update()
    {
        GameManager game = GameManager.Instance;
        bool chasing = (game == null || game.IsPlaying) && AnyGuardChasing;

        intensity = Mathf.MoveTowards(intensity, chasing ? 1f : 0f, fadeSpeed * Time.unscaledDeltaTime);
        float pulse = 0.75f + Mathf.Sin(Time.unscaledTime * 6f) * 0.25f;
        float alpha = intensity * pulse * maxAlpha;

        foreach (Image edge in edges)
        {
            if (edge == null) continue;
            Color color = edge.color;
            color.a = alpha;
            edge.color = color;
            if (edge.enabled != alpha > 0.001f) edge.enabled = alpha > 0.001f;
        }
    }
}
