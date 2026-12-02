using System.Collections;
using UnityEngine;

/// <summary>
/// Küçük görsel geri bildirimler: eşya alınınca zıplayıp parlayan kopya, adım tozu, ölçek vuruşu.
/// Hepsi geçici nesnelerdir, iş bitince kendini yok eder.
/// </summary>
public class Fx : MonoBehaviour
{
    private static Fx runner;
    private static Sprite pixel;

    private static Fx Runner
    {
        get
        {
            if (runner == null)
            {
                var go = new GameObject("Fx");
                runner = go.AddComponent<Fx>();
            }
            return runner;
        }
    }

    /// <summary>1x1 beyaz piksel (32 PPU: dünyada 1/32 birim).</summary>
    public static Sprite Pixel
    {
        get
        {
            if (pixel == null)
            {
                var tex = new Texture2D(1, 1) { filterMode = FilterMode.Point };
                tex.SetPixel(0, 0, Color.white);
                tex.Apply();
                pixel = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 32f);
            }
            return pixel;
        }
    }

    /// <summary>Görselin bir kopyası yukarı zıplar, büyür ve kaybolur (eşya alma).</summary>
    public static void Pop(Sprite sprite, Vector3 position, Color tint, int sortingOrder = 30)
    {
        if (sprite == null) return;
        var go = new GameObject("PopFx");
        go.transform.position = position;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = sortingOrder;
        Runner.StartCoroutine(PopRoutine(go.transform, sr, tint));
    }

    private static IEnumerator PopRoutine(Transform t, SpriteRenderer sr, Color tint)
    {
        Vector3 start = t.position;
        const float duration = 0.45f;
        for (float e = 0f; e < duration && t != null; e += Time.unscaledDeltaTime)
        {
            float k = e / duration;
            t.position = start + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.5f + k * 0.3f);
            t.localScale = Vector3.one * (1f + k * 0.6f);
            Color c = Color.Lerp(Color.white, tint, k); c.a = 1f - k * k;
            sr.color = c;
            yield return null;
        }
        if (t != null) Destroy(t.gameObject);
    }

    /// <summary>Ayak altında birkaç piksellik toz bulutu.</summary>
    public static void Dust(Vector3 position, Color color, int count = 3)
    {
        for (int i = 0; i < count; i++)
        {
            var go = new GameObject("DustFx");
            go.transform.position = position + new Vector3(Random.Range(-0.12f, 0.12f), Random.Range(-0.05f, 0.05f));
            go.transform.localScale = Vector3.one * Random.Range(1, 3); // 1-2 piksel
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Pixel;
            sr.color = color;
            sr.sortingOrder = 4;
            Vector3 drift = new Vector3(Random.Range(-0.25f, 0.25f), Random.Range(0.05f, 0.25f));
            Runner.StartCoroutine(DustRoutine(go.transform, sr, drift, color));
        }
    }

    private static IEnumerator DustRoutine(Transform t, SpriteRenderer sr, Vector3 drift, Color color)
    {
        const float duration = 0.35f;
        for (float e = 0f; e < duration && t != null; e += Time.deltaTime)
        {
            t.position += drift * Time.deltaTime;
            Color c = color; c.a = color.a * (1f - e / duration);
            sr.color = c;
            yield return null;
        }
        if (t != null) Destroy(t.gameObject);
    }

    /// <summary>Nesneyi kısa süre büyütüp geri bırakır (dikkat çekme).</summary>
    public static void Punch(Transform target, float amount = 0.25f, float duration = 0.25f)
    {
        if (target == null) return;
        Runner.StartCoroutine(PunchRoutine(target, amount, duration));
    }

    private static IEnumerator PunchRoutine(Transform t, float amount, float duration)
    {
        Vector3 baseScale = t.localScale;
        for (float e = 0f; e < duration && t != null; e += Time.unscaledDeltaTime)
        {
            float k = e / duration;
            t.localScale = baseScale * (1f + amount * Mathf.Sin(k * Mathf.PI) * (1f - k));
            yield return null;
        }
        if (t != null) t.localScale = baseScale;
    }

    /// <summary>Nesneyi yatayda titretir (kilitli kapı).</summary>
    public static void Wobble(Transform target, float amount = 0.06f, float duration = 0.25f)
    {
        if (target == null) return;
        Runner.StartCoroutine(WobbleRoutine(target, amount, duration));
    }

    private static IEnumerator WobbleRoutine(Transform t, float amount, float duration)
    {
        Vector3 basePos = t.position;
        for (float e = 0f; e < duration && t != null; e += Time.unscaledDeltaTime)
        {
            float k = 1f - e / duration;
            t.position = basePos + Vector3.right * Mathf.Sin(e * 70f) * amount * k;
            yield return null;
        }
        if (t != null) t.position = basePos;
    }

    /// <summary>
    /// Kapı açılınca görselin bir kopyası uzun ekseni boyunca bir uca doğru kayıp kaybolur.
    /// Asıl kapı hemen kapanır (oynanış beklemez), bu yalnız görüntüdür.
    /// </summary>
    public static void SlideOpen(SpriteRenderer source)
    {
        if (source == null || source.sprite == null) return;
        var go = new GameObject("DoorSlideFx");
        go.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
        go.transform.localScale = source.transform.lossyScale;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = source.sprite;
        sr.color = source.color;
        sr.sortingLayerID = source.sortingLayerID;
        sr.sortingOrder = source.sortingOrder;
        sr.drawMode = SpriteDrawMode.Tiled;
        Vector2 size = source.drawMode == SpriteDrawMode.Simple ? (Vector2)source.sprite.bounds.size : source.size;
        sr.size = size;
        Runner.StartCoroutine(SlideRoutine(go.transform, sr, size));
    }

    private static IEnumerator SlideRoutine(Transform t, SpriteRenderer sr, Vector2 size)
    {
        bool vertical = size.y > size.x;
        Vector3 start = t.position;
        const float duration = 0.28f;
        for (float e = 0f; e < duration && t != null; e += Time.unscaledDeltaTime)
        {
            float k = e / duration;
            float shrink = 1f - k * k;
            Vector2 s = vertical ? new Vector2(size.x, size.y * shrink) : new Vector2(size.x * shrink, size.y);
            sr.size = s;
            // Kısalan kapı bir ucuna (üst ya da sol) yaslı kalsın: duvarın içine kayıyor gibi.
            Vector3 shift = vertical ? new Vector3(0f, (size.y - s.y) * 0.5f) : new Vector3(-(size.x - s.x) * 0.5f, 0f);
            t.position = start + t.rotation * shift;
            yield return null;
        }
        if (t != null) Destroy(t.gameObject);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { runner = null; pixel = null; }
}
