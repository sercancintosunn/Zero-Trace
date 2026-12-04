using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Giriş sinematiğinin "canlılık" katmanı: görsellerin üzerindeki ışıklar (titreyen ekranlar, dönen alarm lambaları,
/// nabızla atan vizör), toz / yükselen zerre / kıvılcım parçacıkları, vinyet ve film greni.
/// Işıklar sahne katmanının içinde durur; böylece kamera kaydıkça görselle birlikte hareket eder.
/// </summary>
public partial class OpeningCinematic
{
    private enum LightMode { Breath, Flicker, Blink, Beacon, Pulse, Fluorescent, Sweep, Glint }

    private enum DustKind { None, Drift, Rising, Shaft }

    private static readonly Color Cyan = new Color(0.35f, 0.85f, 1f, 1f);
    private static readonly Color Green = new Color(0.35f, 1f, 0.6f, 1f);
    private static readonly Color Red = new Color(1f, 0.16f, 0.12f, 1f);
    private static readonly Color Amber = new Color(1f, 0.62f, 0.22f, 1f);
    private static readonly Color Violet = new Color(0.62f, 0.45f, 1f, 1f);

    /// <summary>Görselin üstündeki tek bir ışık: konum ve boyut görsel oranı cinsinden (0-1, sol alt köşe).</summary>
    private struct LightCue
    {
        public Vector2 uv;
        public Vector2 size;
        public Color color;
        public LightMode mode;
        public float speed;
        public float phase;
        public float min, max;
        public float start, rampIn;
        public Vector2 sweepTo;
        public float swellAt, swellGain;

        public LightCue From(float startTime, float ramp)
        {
            start = startTime;
            rampIn = ramp;
            return this;
        }

        public LightCue Sweep(float toX, float toY)
        {
            sweepTo = new Vector2(toX, toY);
            return this;
        }

        public LightCue Swell(float at, float gain)
        {
            swellAt = at;
            swellGain = gain;
            return this;
        }
    }

    private static LightCue Lamp(float x, float y, float w, float h, Color color, LightMode mode, float speed, float min, float max, float phase = 0f)
    {
        return new LightCue
        {
            uv = new Vector2(x, y),
            size = new Vector2(w, h),
            color = color,
            mode = mode,
            speed = speed,
            min = min,
            max = max,
            phase = phase,
            sweepTo = new Vector2(x, y)
        };
    }

    private struct Particle
    {
        public bool alive;
        public bool spark;
        public DustKind kind;
        public Vector2 pos, vel;
        public float age, life, size, alpha, seed;
        public Color color;
    }

    private const int ParticlePoolSize = 110;

    private Material additiveMat;
    private Texture2D glowTex;
    private Texture2D dotTex;
    private Texture2D grainTex;
    private Texture2D vignetteTex;
    private RectTransform particleRoot;
    private readonly List<RawImage> particleImages = new List<RawImage>();
    private readonly Particle[] particles = new Particle[ParticlePoolSize];
    private DustKind dustKind;
    private int dustTarget;
    private Color dustColor;
    private RawImage grainImage;
    private RawImage vignetteImage;
    private float grainTimer;

    // ------------------------------------------------------------------ kurulum

    private void EnsureFxResources()
    {
        if (additiveMat != null) return;
        Shader sh = Resources.Load<Shader>("Cinematic/ZTAdditiveUI");
        if (sh == null) sh = Shader.Find("UI/Default");
        additiveMat = new Material(sh) { name = "CinematicAdditive" };
        glowTex = BuildGlowTexture();
        dotTex = BuildDotTexture();
    }

    private Shot CreateShot(RectTransform parent, string name)
    {
        EnsureFxResources();
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var shot = new Shot { root = go.AddComponent<RectTransform>() };
        shot.root.anchorMin = shot.root.anchorMax = shot.root.pivot = new Vector2(0.5f, 0.5f);
        shot.root.sizeDelta = new Vector2(ReferenceWidth, ReferenceHeight);
        shot.group = go.AddComponent<CanvasGroup>();
        shot.group.blocksRaycasts = false;
        shot.group.interactable = false;

        var artGo = new GameObject("Art");
        artGo.transform.SetParent(go.transform, false);
        shot.image = artGo.AddComponent<RawImage>();
        shot.image.raycastTarget = false;
        Stretch(shot.image.rectTransform);

        go.SetActive(false);
        return shot;
    }

    private void ConfigureLights(Shot shot)
    {
        LightCue[] cues = shot.def.lights;
        int n = cues != null ? cues.Length : 0;
        while (shot.lights.Count < n)
        {
            var go = new GameObject("Light" + shot.lights.Count);
            go.transform.SetParent(shot.root, false);
            var img = go.AddComponent<RawImage>();
            img.texture = glowTex;
            img.material = additiveMat;
            img.raycastTarget = false;
            img.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            shot.lights.Add(img);
        }
        for (int i = 0; i < shot.lights.Count; i++)
        {
            bool on = i < n;
            shot.lights[i].gameObject.SetActive(on);
            if (on) shot.lights[i].color = Color.clear;
        }
    }

    // ------------------------------------------------------------------ ışıklar

    private void UpdateLights(Shot shot, float t)
    {
        LightCue[] cues = shot.def.lights;
        if (cues == null) return;
        Vector2 art = shot.root.sizeDelta;
        for (int i = 0; i < cues.Length && i < shot.lights.Count; i++)
        {
            LightCue c = cues[i];
            Vector2 uv = c.uv;
            float k = LightIntensity(c, t, shot.seed + i * 1.7f, ref uv);
            RawImage img = shot.lights[i];
            RectTransform rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = uv;
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(c.size.x * art.x, c.size.y * art.y);
            img.color = new Color(c.color.r, c.color.g, c.color.b, Mathf.Clamp01(k));
        }
    }

    private static float LightIntensity(LightCue c, float t, float seed, ref Vector2 uv)
    {
        if (t < c.start) return 0f;
        float ramp = c.rampIn > 0f ? Smooth01((t - c.start) / c.rampIn) : 1f;
        float k;
        switch (c.mode)
        {
            case LightMode.Breath:
                k = 0.5f + 0.5f * Mathf.Sin((t * c.speed + c.phase) * Mathf.PI * 2f);
                break;
            case LightMode.Flicker:
                // Perlin: yumuşak ama düzensiz; aynı phase'i paylaşan ışıklar birlikte titrer.
                k = Mathf.Clamp01((Mathf.PerlinNoise(t * c.speed, c.phase * 7.3f + 0.5f) - 0.15f) / 0.7f);
                break;
            case LightMode.Blink:
            {
                float cyc = t * c.speed + c.phase;
                bool lit = Mathf.Repeat(cyc, 1f) < 0.55f && Mathf.PerlinNoise(Mathf.Floor(cyc) * 0.37f, c.phase * 10f + seed) > 0.32f;
                k = lit ? 1f : 0f;
                break;
            }
            case LightMode.Beacon:
                k = Mathf.Pow(Mathf.Max(0f, Mathf.Cos(Mathf.Repeat(t * c.speed + c.phase, 1f) * Mathf.PI * 2f)), 6f);
                break;
            case LightMode.Pulse:
            {
                // Kalp atışı: "küt-küt" (ikinci vuruş daha zayıf)
                float ph = Mathf.Repeat(t * c.speed + c.phase, 1f);
                k = Mathf.Exp(-ph * 14f) + (ph >= 0.24f ? 0.6f * Mathf.Exp(-(ph - 0.24f) * 16f) : 0f);
                break;
            }
            case LightMode.Fluorescent:
                k = FluorescentLevel(t, c.speed, c.phase);
                break;
            case LightMode.Sweep:
            {
                float p = Mathf.Repeat((t - c.start) * c.speed + c.phase, 1f);
                uv = Vector2.Lerp(c.uv, c.sweepTo, p);
                k = Mathf.Sin(p * Mathf.PI);
                break;
            }
            case LightMode.Glint:
                k = Mathf.Exp(-(t - c.start) * 2.4f);
                break;
            default:
                k = 1f;
                break;
        }

        float swell = c.swellGain > 0f ? 1f + c.swellGain * Smooth01((t - c.swellAt) / 1.6f) : 1f;
        return ramp * Mathf.Lerp(c.min, c.max, Mathf.Clamp01(k)) * swell;
    }

    /// <summary>Eski floresan: çoğunlukla tam yanar, ara sıra hızlı hızlı takılır.</summary>
    private static float FluorescentLevel(float t, float speed, float phase)
    {
        float n = Mathf.PerlinNoise(t * speed, phase * 5.1f + 11f);
        if (n > 0.3f) return 1f;
        return Mathf.Repeat(t * 23f, 1f) < 0.5f ? 0.15f : 0.8f;
    }

    /// <summary>Görselin genel parlaklığı: ilk sahnede ekranlar açılıyormuş gibi, alarmda kırmızıyla nabız, floresan takıldıkça kararır.</summary>
    private static float ArtBrightness(int index, float t)
    {
        switch (index)
        {
            case 0:
            {
                float on = 0.3f + 0.7f * Smooth01((t - 0.3f) / 2.8f);
                if (t < 3.2f && Mathf.PerlinNoise(t * 13f, 0.4f) < 0.36f) on *= 0.7f;
                return on;
            }
            case 1:
                return 0.95f + 0.05f * Mathf.PerlinNoise(t * 8f, 1.9f);
            case 2:
                return 0.86f + 0.14f * Mathf.Pow(Mathf.Max(0f, Mathf.Cos(Mathf.Repeat(t * 0.85f + 0.15f, 1f) * Mathf.PI * 2f)), 6f);
            case 4:
                return 0.94f + 0.06f * Mathf.PerlinNoise(t * 6f, 2f * 7.3f + 0.5f);
            case 6:
                return 0.82f + 0.18f * FluorescentLevel(t, 1.3f, 1f);
            default:
                return 1f;
        }
    }

    // ------------------------------------------------------------------ parçacıklar

    private void BuildParticleLayer(RectTransform parent)
    {
        EnsureFxResources();
        var go = new GameObject("Particles");
        go.transform.SetParent(parent, false);
        particleRoot = go.AddComponent<RectTransform>();
        Stretch(particleRoot);
        for (int i = 0; i < ParticlePoolSize; i++)
        {
            var p = new GameObject("p" + i);
            p.transform.SetParent(particleRoot, false);
            var img = p.AddComponent<RawImage>();
            img.texture = dotTex; // parçacıklar keskin çekirdekli: yumuşak parıltı ince çizgide kaybolur
            img.material = additiveMat;
            img.raycastTarget = false;
            img.rectTransform.anchorMin = img.rectTransform.anchorMax = img.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            img.enabled = false;
            particleImages.Add(img);
        }
    }

    private void SetParticleMode(DustKind kind, int count, Color color)
    {
        // Önceki sahnenin tozu birden kaybolmasın: kısa sürede sönsün.
        for (int i = 0; i < particles.Length; i++)
        {
            if (particles[i].alive && !particles[i].spark && particles[i].kind != kind)
                particles[i].life = Mathf.Min(particles[i].life, particles[i].age + 0.9f);
        }

        bool fresh = kind != dustKind;
        dustKind = kind;
        dustTarget = kind == DustKind.None ? 0 : Mathf.Min(count, ParticlePoolSize - 40);
        dustColor = color;

        // Sahne açıldığında hava zaten tozlu olsun: rastgele yaşlarla doldur.
        if (fresh)
        {
            for (int n = 0; n < dustTarget; n++)
            {
                int slot = FreeParticle();
                if (slot < 0) break;
                SpawnDust(slot);
                particles[slot].age = Random.Range(0f, particles[slot].life * 0.8f);
            }
        }
    }

    private int FreeParticle()
    {
        for (int i = 0; i < particles.Length; i++)
            if (!particles[i].alive) return i;
        return -1;
    }

    private void SpawnDust(int slot)
    {
        Vector2 view = viewportRect.rect.size;
        var p = new Particle
        {
            alive = true,
            kind = dustKind,
            color = dustColor,
            seed = Random.value * 100f
        };
        switch (dustKind)
        {
            case DustKind.Rising:
                p.pos = new Vector2(Random.Range(-0.5f, 0.5f) * view.x, Random.Range(-0.5f, 0.15f) * view.y);
                p.vel = new Vector2(Random.Range(-4f, 4f), Random.Range(18f, 42f));
                p.size = Random.Range(4f, 8f);
                p.alpha = Random.Range(0.25f, 0.6f);
                p.life = Random.Range(4f, 8f);
                break;
            case DustKind.Shaft:
                p.pos = new Vector2(Random.Range(-0.2f, 0.2f) * view.x, Random.Range(-0.45f, 0.5f) * view.y);
                p.vel = new Vector2(Random.Range(-3f, 3f), Random.Range(-14f, -5f));
                p.size = Random.Range(3.5f, 7f);
                p.alpha = Random.Range(0.18f, 0.45f);
                p.life = Random.Range(6f, 10f);
                break;
            default:
                p.pos = new Vector2(Random.Range(-0.5f, 0.5f) * view.x, Random.Range(-0.5f, 0.5f) * view.y);
                p.vel = new Vector2(Random.Range(-6f, 6f), Random.Range(-5f, 3f));
                p.size = Random.Range(3.5f, 7.5f);
                p.alpha = Random.Range(0.12f, 0.36f);
                p.life = Random.Range(5f, 9f);
                break;
        }
        particles[slot] = p;
    }

    /// <summary>Görseldeki bir noktadan (ör. çatlayan göz) dışarı saçılan kıvılcımlar.</summary>
    private void BurstSparks(Vector2 uv, int count)
    {
        if (currentShot == null) return;
        Vector2 origin = UvToViewport(currentShot, uv);
        for (int n = 0; n < count; n++)
        {
            int slot = FreeParticle();
            if (slot < 0) return;
            float ang = Random.Range(-25f, 205f) * Mathf.Deg2Rad;
            float speed = Random.Range(380f, 950f);
            Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            particles[slot] = new Particle
            {
                alive = true,
                spark = true,
                // Gözün parlak merkezinden değil kenarından çıksın; yoksa ışığın içinde kaybolur.
                pos = origin + dir * Random.Range(70f, 150f),
                vel = dir * speed,
                life = Random.Range(0.6f, 1.4f),
                size = Random.Range(7f, 12f),
                alpha = 1f,
                color = Random.value < 0.65f ? new Color(1f, 0.82f, 0.55f, 1f) : new Color(0.6f, 0.95f, 1f, 1f)
            };
        }
    }

    private Vector2 UvToViewport(Shot shot, Vector2 uv)
    {
        Vector2 local = Vector2.Scale(uv - new Vector2(0.5f, 0.5f), shot.root.sizeDelta);
        local = (Vector2)(Quaternion.Euler(0f, 0f, shot.root.localEulerAngles.z) * local);
        return local * shot.root.localScale.x + shot.root.anchoredPosition;
    }

    private void UpdateParticles(float dt)
    {
        if (particleRoot == null) return;

        int dustAlive = 0;
        for (int i = 0; i < particles.Length; i++)
            if (particles[i].alive && !particles[i].spark && particles[i].kind == dustKind) dustAlive++;
        // Eksik tozu yavaşça tamamla (aynı karede yığılmasın).
        if (dustAlive < dustTarget && Random.value < dt * 6f)
        {
            int slot = FreeParticle();
            if (slot >= 0) SpawnDust(slot);
        }

        for (int i = 0; i < particles.Length; i++)
        {
            RawImage img = particleImages[i];
            if (!particles[i].alive)
            {
                if (img.enabled) img.enabled = false;
                continue;
            }

            ref Particle p = ref particles[i];
            p.age += dt;
            if (p.age >= p.life)
            {
                p.alive = false;
                img.enabled = false;
                continue;
            }

            RectTransform rt = img.rectTransform;
            float u = p.age / p.life;
            if (p.spark)
            {
                p.vel.y -= 900f * dt;
                p.vel *= Mathf.Max(0f, 1f - 0.9f * dt);
                p.pos += p.vel * dt;
                float sp = p.vel.magnitude;
                rt.anchoredPosition = p.pos;
                rt.sizeDelta = new Vector2(p.size + sp * 0.07f, p.size * 0.75f);
                rt.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(p.vel.y, p.vel.x) * Mathf.Rad2Deg);
                float a = (1f - u) * (1f - u);
                img.color = new Color(p.color.r, p.color.g, p.color.b, a);
            }
            else
            {
                float sway = (Mathf.PerlinNoise(p.seed, p.age * 0.35f) - 0.5f) * 14f;
                p.pos += (p.vel + new Vector2(sway, 0f)) * dt;
                // Toz kameraya görselden daha yakın: kamera kaydıkça biraz daha fazla kayar (derinlik).
                rt.anchoredPosition = p.pos + cameraPan * 0.45f;
                rt.sizeDelta = new Vector2(p.size, p.size);
                rt.localEulerAngles = Vector3.zero;
                img.color = new Color(p.color.r, p.color.g, p.color.b, p.alpha * Mathf.Sin(u * Mathf.PI));
            }
            if (!img.enabled) img.enabled = true;
        }
    }

    // ------------------------------------------------------------------ film katmanları

    private void BuildFilmLayers(Transform parent)
    {
        vignetteTex = BuildVignetteTexture();
        var vg = new GameObject("Vignette");
        vg.transform.SetParent(parent, false);
        vignetteImage = vg.AddComponent<RawImage>();
        vignetteImage.texture = vignetteTex;
        vignetteImage.raycastTarget = false;
        Stretch(vignetteImage.rectTransform);

        grainTex = BuildGrainTexture();
        var gr = new GameObject("FilmGrain");
        gr.transform.SetParent(parent, false);
        grainImage = gr.AddComponent<RawImage>();
        grainImage.texture = grainTex;
        grainImage.color = new Color(1f, 1f, 1f, 0.035f);
        grainImage.raycastTarget = false;
        Stretch(grainImage.rectTransform);
        grainImage.uvRect = new Rect(0f, 0f, ReferenceWidth / 256f, ReferenceHeight / 256f);
    }

    /// <summary>Gren saniyede 24 kez yer değiştirir (film kare hızı); her karede değil, yoksa kaynar gibi görünür.</summary>
    private void UpdateFilmGrain(float dt)
    {
        if (grainImage == null || !grainImage.isActiveAndEnabled) return;
        grainTimer -= dt;
        if (grainTimer > 0f) return;
        grainTimer = 1f / 24f;
        Rect r = grainImage.uvRect;
        r.position = new Vector2(Random.value, Random.value);
        grainImage.uvRect = r;
    }

    private void SetFilmLayersVisible(bool visible)
    {
        if (grainImage != null) grainImage.gameObject.SetActive(visible);
        if (vignetteImage != null) vignetteImage.gameObject.SetActive(visible);
    }

    private void DestroyFxResources()
    {
        if (additiveMat != null) Destroy(additiveMat);
        if (glowTex != null) Destroy(glowTex);
        if (dotTex != null) Destroy(dotTex);
        if (grainTex != null) Destroy(grainTex);
        if (vignetteTex != null) Destroy(vignetteTex);
    }

    private static Texture2D BuildGlowTexture()
    {
        const int n = 64;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f;
                float dy = (y + 0.5f) / n * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float edge = Mathf.Clamp01(1f - r);
                float a = edge * edge * Mathf.Exp(-r * r * 2.2f);
                px[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        return tex;
    }

    private static Texture2D BuildDotTexture()
    {
        const int n = 32;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f;
                float dy = (y + 0.5f) / n * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Pow(Mathf.Clamp01(1f - r), 0.6f);
                px[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        return tex;
    }

    private static Texture2D BuildGrainTexture()
    {
        const int n = 128;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Repeat
        };
        var px = new Color32[n * n];
        var rng = new System.Random(1337);
        for (int i = 0; i < px.Length; i++)
        {
            // Yarısı koyu, yarısı açık benek: ortalama parlaklık değişmez, siyahlar griye kaçmaz.
            float v = (float)rng.NextDouble();
            byte c = v < 0.5f ? (byte)0 : (byte)255;
            byte a = (byte)Mathf.RoundToInt(Mathf.Abs(v - 0.5f) * 2f * 255f);
            px[i] = new Color32(c, c, c, a);
        }
        tex.SetPixels32(px);
        tex.Apply();
        return tex;
    }

    private static Texture2D BuildVignetteTexture()
    {
        const int n = 128;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f;
                float dy = ((y + 0.5f) / n * 2f - 1f) * 0.85f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1.35f, r)) * 0.72f;
                px[y * n + x] = new Color32(2, 3, 6, (byte)Mathf.RoundToInt(a * 255f));
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        return tex;
    }
}
