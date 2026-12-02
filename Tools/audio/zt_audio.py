"""
ZERO TRACE ses üreticisi.

Oyunun bütün ses efektlerini ve katmanlı müziğini sıfırdan sentezler (dışarıdan örnek yok).
Çalıştırma (proje kökünde):  py -3 Tools/audio/zt_audio.py
Çıktı: Assets/Audio/SFX/*.wav ve Assets/Audio/Music/*.wav (44.1 kHz, 16 bit, mono).

Bir sesi değiştirmek için aşağıdaki ilgili fonksiyonu düzenleyip betiği yeniden çalıştır;
Unity dosyaları yeniden içe aktarır, sahnelerdeki bağlantılar kopmaz (dosya adları aynı kalır).
"""
import os
import numpy as np
from scipy.io import wavfile
from scipy.signal import butter, lfilter

SR = 44100
RNG = np.random.default_rng(7)
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SFX_DIR = os.path.join(ROOT, "Assets", "Audio", "SFX")
MUSIC_DIR = os.path.join(ROOT, "Assets", "Audio", "Music")


# ---------------------------------------------------------------- yapı taşları

def t_axis(dur):
    return np.arange(int(dur * SR)) / SR


def note(name):
    """'D4' gibi nota adını frekansa çevirir."""
    names = {"C": 0, "C#": 1, "D": 2, "D#": 3, "E": 4, "F": 5, "F#": 6, "G": 7, "G#": 8, "A": 9, "A#": 10, "B": 11}
    key, octave = name[:-1], int(name[-1])
    midi = 12 * (octave + 1) + names[key]
    return 440.0 * 2 ** ((midi - 69) / 12)


def osc(freq, dur, shape="sine", phase=0.0):
    """freq sabit sayı ya da örnek başına frekans dizisi olabilir (kayan perde)."""
    n = int(dur * SR)
    f = np.full(n, freq, dtype=float) if np.isscalar(freq) else np.asarray(freq, dtype=float)[:n]
    ph = phase + 2 * np.pi * np.cumsum(f) / SR
    if shape == "sine":
        return np.sin(ph)
    if shape == "square":
        return np.sign(np.sin(ph))
    if shape == "pulse25":
        return np.where((ph / (2 * np.pi)) % 1.0 < 0.25, 1.0, -1.0)
    if shape == "saw":
        return 2 * ((ph / (2 * np.pi)) % 1.0) - 1
    if shape == "tri":
        return 2 * np.abs(2 * ((ph / (2 * np.pi)) % 1.0) - 1) - 1
    raise ValueError(shape)


def noise(dur):
    return RNG.uniform(-1, 1, int(dur * SR))


def sweep(f0, f1, dur, curve="exp"):
    n = int(dur * SR)
    x = np.linspace(0, 1, n)
    return f0 * (f1 / f0) ** x if curve == "exp" else f0 + (f1 - f0) * x


def env(dur, a=0.005, d=0.1, s=0.0, r=0.05, hold=0.0):
    """ADSR zarfı; toplam uzunluk dur'a kırpılır/doldurulur."""
    n = int(dur * SR)
    parts = [np.linspace(0, 1, max(1, int(a * SR))),
             np.linspace(1, s, max(1, int(d * SR))),
             np.full(max(0, int(hold * SR)), s),
             np.linspace(s, 0, max(1, int(r * SR)))]
    e = np.concatenate(parts)
    return np.pad(e, (0, max(0, n - len(e))))[:n]


def decay(dur, k=8.0):
    return np.exp(-k * t_axis(dur))


def lp(x, cutoff, order=2):
    b, a = butter(order, min(cutoff, SR / 2 - 100) / (SR / 2), "low")
    return lfilter(b, a, x)


def sweep_lp(x, cutoff):
    """Kesim frekansı örnek örnek değişen iki kademeli alçak geçiren süzgeç (tıksız)."""
    a = 1 - np.exp(-2 * np.pi * np.asarray(cutoff) / SR)
    y1 = y2 = 0.0
    out = np.empty(len(x))
    for i in range(len(x)):
        y1 += a[i] * (x[i] - y1)
        y2 += a[i] * (y1 - y2)
        out[i] = y2
    return out


def hp(x, cutoff, order=2):
    b, a = butter(order, cutoff / (SR / 2), "high")
    return lfilter(b, a, x)


def bp(x, lo, hi, order=2):
    b, a = butter(order, [lo / (SR / 2), min(hi, SR / 2 - 100) / (SR / 2)], "band")
    return lfilter(b, a, x)


def crush(x, bits=6, hold=4):
    """Bit ve örnek düşürme: dijital, kirli bir doku verir."""
    y = np.repeat(x[::hold], hold)[:len(x)]
    q = 2 ** bits
    return np.round(y * q) / q


def drive(x, amount=3.0):
    """Yumuşak distorsiyon (tanh): bas ve vuruşlara kirli, endüstriyel bir doku verir."""
    return np.tanh(x * amount) / np.tanh(amount)


def mix(*parts):
    n = max(len(p) for p in parts)
    out = np.zeros(n)
    for p in parts:
        out[:len(p)] += p
    return out


def seq(*parts, gap=0.0):
    pad = np.zeros(int(gap * SR))
    out = []
    for p in parts:
        out += [p, pad]
    return np.concatenate(out)


def echo(x, delay=0.12, feedback=0.35, taps=4):
    d = int(delay * SR)
    out = np.pad(x, (0, d * taps))
    for i in range(1, taps + 1):
        out[d * i:d * i + len(x)] += x * feedback ** i
    return out


def fade_tail(x, ms=8):
    n = min(len(x), int(ms * SR / 1000))
    x = x.copy()
    x[-n:] *= np.linspace(1, 0, n)
    return x


def fade_head(x, ms=2):
    n = min(len(x), int(ms * SR / 1000))
    x = x.copy()
    x[:n] *= np.linspace(0, 1, n)
    return x


def save(path, x, peak=0.85):
    x = np.asarray(x, dtype=float)
    m = np.max(np.abs(x)) or 1.0
    x = x / m * peak
    os.makedirs(os.path.dirname(path), exist_ok=True)
    wavfile.write(path, SR, (x * 32767).astype(np.int16))


# ---------------------------------------------------------------- ses efektleri

def sfx_step(i):
    # yumuşak taban sesi: süzülmüş gürültü + alçak tok vuruş
    dur = 0.11
    cutoff = [900, 1100, 800, 1000][i]
    body = lp(noise(dur), cutoff) * decay(dur, 45)
    thump = osc(sweep(140 + 15 * i, 60, dur), dur) * decay(dur, 60) * 0.6
    return fade_tail(body + thump)


def sfx_pickup():
    notes = ["C6", "E6", "G6", "C7"]
    parts = [osc(note(n), 0.07, "pulse25") * env(0.07, 0.002, 0.06, 0.0, 0.01) for n in notes]
    return lp(echo(seq(*parts), 0.09, 0.25, 2), 6000)


def sfx_door_open():
    dur = 0.42
    whoosh = bp(noise(dur), 300, 1600) * np.sin(np.linspace(0, np.pi, int(dur * SR))) ** 1.5
    servo = lp(osc(sweep(110, 230, dur), dur, "saw"), 900) * 0.35 * env(dur, 0.02, 0.1, 0.8, 0.08, 0.2)
    clunk = lp(noise(0.06), 600) * decay(0.06, 50) * 1.2
    return mix(whoosh + servo, np.concatenate([np.zeros(int(0.36 * SR)), clunk]))


def sfx_door_locked():
    blip = lp(osc(110, 0.09, "square"), 1400) * env(0.09, 0.002, 0.02, 0.8, 0.02, 0.05)
    return seq(blip, blip, gap=0.05)


def sfx_locker(up):
    dur = 0.3
    t = t_axis(dur)
    partials = [(410, 1.0), (1130, 0.6), (2370, 0.35), (3420, 0.2)]
    k = 1.06 if up else 1.0
    metal = sum(a * np.sin(2 * np.pi * f * k * t) * np.exp(-t * (14 + f / 300)) for f, a in partials)
    hit = lp(noise(dur), 2500) * decay(dur, 70)
    return fade_tail(metal * 0.6 + hit)


def sfx_alert_suspicious():
    a = osc(660, 0.06) * env(0.06, 0.003, 0.05, 0, 0.01)
    b = osc(880, 0.09) * env(0.09, 0.003, 0.08, 0, 0.01)
    return seq(a, b, gap=0.02)


def sfx_alert_spotted():
    dur = 0.45
    stab = sum(osc(sweep(note(n) * 1.02, note(n), 0.05).tolist() + [note(n)] * int((dur - 0.05) * SR), dur, "square")
               for n in ["D5", "A5"]) * decay(dur, 7)
    stab = lp(stab, 3500)
    boom = osc(sweep(120, 45, dur), dur) * decay(dur, 9) * 1.4
    hiss = hp(noise(0.12), 3000) * decay(0.12, 30) * 0.4
    return mix(stab * 0.5 + boom, hiss)


def sfx_detect_tick():
    return osc(1250, 0.035, "tri") * env(0.035, 0.001, 0.03, 0, 0.004)


def sfx_alarm():
    """
    Alçak, nabız gibi atan dijital uyarı (tiz siren değil), 1.2 sn döngü.
    Re2 ve Re#2 arasında gidip gelen distorsiyonlu bas + her vuruşta kısa dijital kırılma.
    Döngü iki tur üretilip ikinci tur alınır: süzgeç ısınmış olur, dikiş yerinde atlama olmaz.
    """
    dur = 1.2
    total = dur * 2
    t = t_axis(total)
    pulse_len = 0.3
    phase = (t % pulse_len) / pulse_len
    gate = np.clip(1 - phase * 1.15, 0, 1) ** 1.5 * np.clip(phase / 0.04, 0, 1)  # her 0.3 sn'de bir vuruş, tıksız başlangıç
    f = np.where((t % 0.6) < 0.3, note("D2"), note("D#2"))
    body = drive(lp(osc(f, total, "saw") + osc(f * 0.5, total, "square") * 0.5, 650), 2.5)
    grit = lp(crush(lp(osc(f * 2, total, "square"), 1400), 5, 6), 2500) * 0.2
    out = (body + grit) * gate
    return out[int(dur * SR):]


def sfx_caught():
    """
    Yakalanma: müziğin tonunda (Re minör) gerilimli bir an.
    1) 0.3 sn kabarma: süzgeci açılan akor kümesi ve hışırtı (birden patlamasın),
    2) uyumsuz akor vuruşu (D, F, G#, A#: tritonlu, tedirgin),
    3) üst nota teyp yavaşlıyormuş gibi aşağı kayar, süzgeç kapanır, ses kararıp söner.
    """
    swell_d, hit_d = 0.3, 1.9
    sw = t_axis(swell_d)
    cluster = sum(osc(note(n), swell_d, "saw") for n in ["D4", "G#4", "A#4"])
    swell = lp(cluster, 1800) * (sw / swell_d) ** 2.2 * 0.35 + bp(noise(swell_d), 2000, 7000) * (sw / swell_d) ** 3 * 0.25

    t = t_axis(hit_d)
    cutoff_env = 3200 * np.exp(-t * 2.2) + 350
    chord = np.zeros(len(t))
    for n, amp in [("D3", 1.0), ("F3", 0.7), ("G#3", 0.8), ("A#3", 0.6), ("D4", 0.5)]:
        for det in (0.996, 1.004):
            chord += osc(note(n) * det, hit_d, "saw") * amp
    chord = sweep_lp(chord, cutoff_env) * env(hit_d, 0.004, 0.4, 0.55, 1.2, 0.3) * 0.22

    tape = osc(note("A5") * np.exp(-t * 1.6) + 40, hit_d, "square")  # teyp yavaşlaması
    tape = lp(tape, 2500) * env(hit_d, 0.004, 0.2, 0.5, 0.9, 0.5) * 0.18
    sub = osc(sweep(note("D2"), note("D1"), hit_d), hit_d) * decay(hit_d, 2.2) * 0.9
    tremolo = 1 - 0.25 * (0.5 + 0.5 * np.sin(2 * np.pi * 6 * t))
    hit = (chord + tape) * tremolo + sub
    return np.concatenate([swell, hit])


def sfx_checkpoint():
    a = osc(note("G5"), 0.25) * decay(0.25, 10)
    b = osc(note("D6"), 0.45) * decay(0.45, 6)
    return echo(seq(a * 0.7, b * 0.7, gap=0.0), 0.15, 0.3, 3)


def sfx_hack_open():
    dur = 0.25
    s = crush(osc(sweep(180, 1400, dur), dur, "square"), 5, 3) * env(dur, 0.005, 0.1, 0.6, 0.05, 0.1)
    return lp(s, 5000) * 0.7


def sfx_hack_node():
    return osc(880, 0.045, "tri") * env(0.045, 0.001, 0.04, 0, 0.004)


def sfx_hack_line():
    a = osc(note("E6"), 0.05, "tri") * decay(0.05, 30)
    b = osc(note("B6"), 0.09, "tri") * decay(0.09, 20)
    return seq(a, b)


def sfx_hack_success():
    notes = ["D5", "F5", "A5", "C6", "E6"]
    arp = seq(*[osc(note(n), 0.08, "pulse25") * decay(0.08, 20) for n in notes])
    shimmer = sum(osc(note(n), 0.7) for n in ["A5", "E6"]) * decay(0.7, 4) * 0.4
    return lp(mix(arp, np.concatenate([np.zeros(int(0.3 * SR)), shimmer])), 7000)


def sfx_hack_wrong():
    dur = 0.28
    return lp(osc(sweep(320, 140, dur), dur, "square"), 1800) * env(dur, 0.002, 0.05, 0.7, 0.05, 0.15) * 0.8


def sfx_key_press():
    click = hp(noise(0.015), 2500) * decay(0.015, 200)
    tone = osc(1500, 0.02, "tri") * decay(0.02, 150) * 0.4
    return mix(click, tone)


def sfx_extract_tick():
    return osc(1000, 0.05) * env(0.05, 0.002, 0.045, 0, 0.003)


def sfx_data_copied():
    chord_notes = ["D5", "F#5", "A5", "D6"]
    arp = seq(*[osc(note(n), 0.07, "pulse25") * decay(0.07, 18) for n in chord_notes * 2])
    pad = sum(lp(osc(note(n), 1.2, "saw"), 2200) for n in chord_notes) * env(1.2, 0.05, 0.3, 0.5, 0.5, 0.35) * 0.25
    return lp(mix(arp, np.concatenate([np.zeros(int(0.45 * SR)), pad])), 4500)


def sfx_fragment_read():
    parts = []
    for i in range(7):
        f = RNG.choice([1200, 1500, 1800, 2200, 900])
        parts.append(osc(f, 0.035, "square") * env(0.035, 0.001, 0.03, 0, 0.004) * 0.5)
    return lp(seq(*parts, gap=0.012), 5000)


def sfx_motion_tick():
    return lp(osc(520, 0.045, "square"), 2000) * env(0.045, 0.002, 0.04, 0, 0.004) * 0.7


def sfx_ui_click():
    return mix(hp(noise(0.02), 2000) * decay(0.02, 180) * 0.6, osc(2000, 0.025, "tri") * decay(0.025, 120) * 0.5)


def sfx_level_complete():
    seq_notes = [("D5", 0.14), ("F5", 0.14), ("A5", 0.14), ("G5", 0.14), ("A5", 0.14), ("D6", 0.6)]
    mel = seq(*[osc(note(n), d, "pulse25") * env(d, 0.003, d * 0.6, 0.3, d * 0.3) for n, d in seq_notes])
    bass = seq(*[lp(osc(note(n), 0.42, "saw"), 600) * env(0.42, 0.005, 0.3, 0.2, 0.1) for n in ["D3", "A#2", "A2"]])
    return lp(echo(mix(mel * 0.6, bass * 0.5), 0.18, 0.25, 2), 6000)


def sfx_game_over():
    seq_notes = ["A4", "F4", "D4", "C#4"]
    mel = seq(*[lp(osc(note(n), 0.35, "square"), 1500) * env(0.35, 0.005, 0.2, 0.4, 0.1) for n in seq_notes])
    drone = lp(osc(note("D2"), 1.6, "saw"), 400) * env(1.6, 0.1, 0.5, 0.5, 0.6, 0.4) * 0.6
    return mix(mel * 0.6, drone)


# ---------------------------------------------------------------- müzik (3 katman, aynı uzunluk)

BPM = 96
BEAT = 60.0 / BPM
BARS = 4
LOOP = BARS * 4 * BEAT                # 10 sn
PROGRESSION = [["D", "F", "A"], ["D", "F", "A"], ["A#", "D", "F"], ["A", "C#", "E"]]
ROOTS = ["D", "D", "A#", "A"]


def loopf(f):
    """Frekansı döngüye tam sayıda dalga sığacak şekilde yuvarlar (dikiş yerinde tık olmasın)."""
    return round(f * LOOP) / LOOP


def loop_drone(notes, cutoff, detune=(0.996, 1.004), shape="saw"):
    """Döngü boyunca çalan süzülmüş drone. İki tur üretilir, süzgeci ısınmış ikinci tur alınır."""
    n = int(LOOP * SR)
    x = sum(osc(loopf(note(nm) * d), LOOP * 2, shape) for nm in notes for d in detune)
    return lp(x, cutoff)[n:2 * n]


def place(buf, x, start):
    """Sesi döngüye yerleştirir; sona taşan kısım başa sarılır (dikişsiz döngü)."""
    i = int(start * SR) % len(buf)
    end = i + len(x)
    if end <= len(buf):
        buf[i:end] += x
    else:
        k = len(buf) - i
        buf[i:] += x[:k]
        buf[:len(x) - k] += x[k:]


def music_base():
    buf = np.zeros(int(LOOP * SR))
    for bar in range(BARS):
        root = ROOTS[bar]
        for eighth in range(8):
            octave = 1 if eighth % 2 == 0 else 2
            d = BEAT / 2
            b = lp(osc(note(root + str(octave)), d, "saw"), 260 + 80 * (eighth % 2)) * env(d, 0.004, d * 0.7, 0.25, d * 0.2)
            place(buf, b * 0.8, bar * 4 * BEAT + eighth * d)
        chord = PROGRESSION[bar]
        dur = 4 * BEAT + 0.6
        pad = sum(lp(osc(note(n + "3") * det, dur, "saw"), 700) for n in chord for det in (0.997, 1.003))
        place(buf, pad * env(dur, 0.6, 0.5, 0.7, 0.6, 2.0) * 0.12, bar * 4 * BEAT)
    hum = lp(noise(LOOP), 180) * 0.05
    return buf + hum[:len(buf)]


def music_tension():
    """Koyu nabız (kalp gibi iki vuruş), uyumsuz ince drone (küçük ikili) ve dijital tıkırtılar."""
    buf = np.zeros(int(LOOP * SR))
    for bar in range(BARS):
        t0 = bar * 4 * BEAT
        root = ROOTS[bar]
        for beat in range(4):
            for k, delay in enumerate((0.0, 0.16)):
                d = 0.22
                thump = drive(lp(osc(sweep(note(root + "2") * 1.5, note(root + "1"), d), d), 300), 1.8) * decay(d, 14)
                place(buf, thump * (0.9 if k == 0 else 0.55), t0 + beat * BEAT + delay)
        for s16 in range(16):
            if RNG.random() < 0.35:
                tick = lp(crush(hp(noise(0.02), 1500), 4, 3), 4000) * decay(0.02, 160) * 0.12
                place(buf, tick, t0 + s16 * BEAT / 4)
    t = t_axis(LOOP)
    # alçak, uyumsuz drone: Re3 ile Mib3 (küçük ikili) yavaşça kabarıp söner
    drone = loop_drone(("D3", "D#3"), 700)
    drone *= (0.5 + 0.5 * np.sin(2 * np.pi * t / LOOP * 2)) * 0.05
    return buf + drone


def music_chase():
    """
    Kovalama katmanı: karanlık, bas ağırlıklı, amansız.
    Gerilim tiz vuruşlardan değil alttan gelir (enerjinin çoğu 250 Hz altında):
    - 144 BPM (96'nın 1.5 katı: 10 sn'de 24 vuruş, öbür katmanlarla senkron),
    - Re pedalı üzerinde oktav atlayan, yarım ton komşulara (Re#, Do#) dokunup dönen bas,
    - vurgular vuruş aralarındaki 16'lıklarda (dörtnala, senkoplu his),
    - kesintisiz yuvarlanan sub-bas, derin kick, koyu tom/snare, çok kısık shaker,
    - alçak, titreyen yaylı benzeri drone.
    """
    bpm = 144
    beat = 60.0 / bpm
    s16 = beat / 4
    n16 = int(round(LOOP / s16))                       # 96 adet 16'lık
    buf = np.zeros(int(LOOP * SR))

    # 16'lık başına bas notası: pedal Re, komşular nadiren ve vurgulu yerlerde
    pattern = ["D1", "D2", "D#2", "D1", "D1", "D2", "D2", "C#2",
               "D1", "D2", "D#2", "D1", "D1", "D2", "F2", "D#2"]
    accent = [0.55, 0.6, 1.0, 0.9, 0.55, 0.6, 1.0, 0.9, 0.55, 0.6, 1.0, 0.9, 0.55, 0.6, 1.0, 0.95]
    for k in range(n16):
        i = k % 16
        d = s16 * 1.05
        n = pattern[i]
        if (k // 16) % 3 == 2 and i in (14, 15):       # her üçüncü ölçüde farklı bir dönüş
            n = ["C#2", "D2"][i - 14]
        f0 = note(n)
        body = osc(f0, d, "saw") + osc(f0 * 1.008, d, "saw") * 0.7
        body = drive(lp(body, 650 + 450 * accent[i]), 3.2) * env(d, 0.008, d * 0.5, 0.8, 0.02) * (0.6 + 0.4 * accent[i])
        place(buf, body * 0.38, k * s16)
        sub = osc(note(n[:-1] + "1"), d, "sine") * env(d, 0.01, d * 0.5, 0.9, 0.02)
        place(buf, sub * 0.85, k * s16)
        shaker = lp(hp(noise(0.03), 4000), 8000) * decay(0.03, 120) * (0.6 if i % 2 else 0.35)
        place(buf, shaker, k * s16)

    for b in range(int(round(LOOP / beat))):
        kick = drive(lp(osc(sweep(120, 38, 0.3), 0.3), 400) * decay(0.3, 11), 1.8)
        place(buf, kick * 1.2, b * beat)
        if b % 2 == 1:                                    # koyu tom/snare: tiz değil, gövdeli
            d = 0.3
            tt = t_axis(d)
            tom = np.sin(2 * np.pi * np.cumsum(np.full(len(tt), 1.0) * (150 * np.exp(-tt * 6) + 70)) / SR) * np.exp(-tt * 9)
            snap = lp(bp(noise(d), 300, 2500), 2500) * decay(d, 20) * 0.35
            place(buf, drive(tom * 0.8 + snap, 1.5) * 0.6, b * beat)

    # sidechain: her vuruşta bas ve drone hafifçe çekilip geri gelir (pompalama)
    t = t_axis(LOOP)
    pump = 0.55 + 0.45 * np.clip(((t % beat) / beat) * 2.5, 0, 1)
    pump = lp(np.tile(pump, 2), 40)[len(t):]          # ani düşüşleri yumuşat (tık olmasın), döngüye sarılı
    drone = loop_drone(("D2", "A2", "D3"), 900, (0.995, 1.005))
    drone *= (0.7 + 0.3 * np.sin(2 * np.pi * 7 * t)) * 0.22        # titreşen yaylı hissi
    # orta bantta kısık, hızlı titreyen yaylı benzeri doku (tremolo): gerilimi diri tutar
    strings = loop_drone(("D4", "A4", "D#5"), 2600)
    strings *= (0.55 + 0.45 * np.sin(2 * np.pi * (bpm / 60 * 4) * t)) * 0.15   # 16'lık yumuşak tremolo
    return (buf + drone + strings) * pump


def sfx_heartbeat():
    """Kalp atışı döngüsü (lub-dub), 0.75 sn = 80 vuruş/dk. Oyunda hızı perdeyle artırılır."""
    dur = 0.75
    out = np.zeros(int(dur * SR))
    for start, amp in ((0.0, 1.0), (0.17, 0.7)):
        d = 0.16
        thump = lp(osc(sweep(85, 38, d), d) + noise(d) * 0.08, 220) * decay(d, 18) * amp
        i = int(start * SR)
        out[i:i + len(thump)] += thump
    return out


def sfx_elevator_arrive():
    """Asansör kabininin yavaşlayarak durması: alçalan motor uğultusu + mekanik fren tok sesi."""
    dur = 1.15
    tt = t_axis(dur)
    hum_freq = sweep(138, 62, dur, "exp")
    hum = (osc(hum_freq, dur, "saw") * 0.35 + osc(hum_freq * 0.5, dur, "sine") * 0.65)
    hum = lp(hum, 260) * env(dur, a=0.06, d=0.1, s=0.75, hold=0.75, r=0.22)
    cable = bp(noise(dur), 320, 1200) * 0.14 * env(dur, a=0.05, d=0.1, s=0.6, hold=0.75, r=0.2)
    out = hum + cable
    # Sonda tok mekanik fren / durma darbesi
    d_clunk = 0.22
    clunk = lp(osc(sweep(115, 36, d_clunk), d_clunk) * 0.9 + bp(noise(d_clunk), 180, 900) * 0.35, 420) * decay(d_clunk, 18)
    idx = int(0.92 * SR)
    out[idx:idx + len(clunk)] += clunk[:len(out) - idx]
    return drive(out, 1.4)


def sfx_elevator_ding():
    """Klasik tesis asansörü varış zili: iki metalik armonik çınlama."""
    dur = 0.85
    out = np.zeros(int(dur * SR))
    for start, base_f, amp in ((0.0, note("G5"), 0.85), (0.14, note("C6"), 1.0)):
        d = dur - start
        tt = t_axis(d)
        bell = (np.sin(2 * np.pi * base_f * tt) * np.exp(-tt * 4.8)
                + 0.42 * np.sin(2 * np.pi * base_f * 2.01 * tt) * np.exp(-tt * 7.5)
                + 0.18 * np.sin(2 * np.pi * base_f * 3.03 * tt) * np.exp(-tt * 12.0))
        hit = bp(noise(0.025), 2400, 6500) * decay(0.025, 140) * 0.25
        sig = mix(bell * amp, hit)
        i = int(start * SR)
        out[i:i + len(sig)] += sig[:len(out) - i]
    return out


def sfx_elevator_doors():
    """Çelik asansör kapılarının kayarak açılması/kapanması: pnömatik tıslama + ray sürtünmesi + kilit."""
    dur = 0.55
    hiss = bp(noise(dur), 1600, 5200) * 0.28 * env(dur, a=0.03, d=0.12, s=0.35, hold=0.22, r=0.16)
    rail = bp(noise(dur), 240, 850) * 0.45 * env(dur, a=0.04, d=0.1, s=0.65, hold=0.25, r=0.15)
    motor = lp(osc(sweep(190, 145, dur), dur, "tri"), 380) * 0.22 * env(dur, a=0.03, d=0.08, s=0.5, hold=0.28, r=0.14)
    out = hiss + rail + motor
    d_latch = 0.08
    latch = bp(noise(d_latch), 700, 2600) * decay(d_latch, 45) * 0.5 + osc(sweep(160, 75, d_latch), d_latch) * decay(d_latch, 35) * 0.4
    idx = int(0.45 * SR)
    out[idx:idx + len(latch)] += latch[:len(out) - idx]
    return out


# ---------------------------------------------------------------- çalıştır

SFX = {
    "step_1": lambda: sfx_step(0), "step_2": lambda: sfx_step(1), "step_3": lambda: sfx_step(2), "step_4": lambda: sfx_step(3),
    "pickup": sfx_pickup, "door_open": sfx_door_open, "door_locked": sfx_door_locked,
    "locker_in": lambda: sfx_locker(False), "locker_out": lambda: sfx_locker(True),
    "alert_suspicious": sfx_alert_suspicious, "alert_spotted": sfx_alert_spotted, "detect_tick": sfx_detect_tick,
    "alarm": sfx_alarm, "caught": sfx_caught, "checkpoint": sfx_checkpoint,
    "hack_open": sfx_hack_open, "hack_node": sfx_hack_node, "hack_line": sfx_hack_line,
    "hack_success": sfx_hack_success, "hack_wrong": sfx_hack_wrong, "key_press": sfx_key_press,
    "extract_tick": sfx_extract_tick, "data_copied": sfx_data_copied, "fragment_read": sfx_fragment_read,
    "motion_tick": sfx_motion_tick, "ui_click": sfx_ui_click,
    "level_complete": sfx_level_complete, "game_over": sfx_game_over,
    "heartbeat": sfx_heartbeat,
    "elevator_arrive": sfx_elevator_arrive,
    "elevator_ding": sfx_elevator_ding,
    "elevator_doors": sfx_elevator_doors,
}
LOOPING = {"alarm", "heartbeat"}
RESOURCES_SFX = {"heartbeat", "elevator_arrive", "elevator_ding", "elevator_doors"}
MUSIC = {"music_base": music_base, "music_tension": music_tension, "music_chase": music_chase}

if __name__ == "__main__":
    for name, fn in SFX.items():
        x = fn()
        if name not in LOOPING:
            x = fade_tail(fade_head(x, 2), 6)  # tık sesi olmasın
        save(os.path.join(SFX_DIR, name + ".wav"), x)
    # Resources/Audio altından doğrudan yüklenen klipler (AudioManager & ElevatorEntrance).
    import shutil
    res = os.path.join(ROOT, "Assets", "Resources", "Audio")
    os.makedirs(res, exist_ok=True)
    for name in RESOURCES_SFX:
        shutil.move(os.path.join(SFX_DIR, name + ".wav"), os.path.join(res, name + ".wav"))
    for name, fn in MUSIC.items():
        save(os.path.join(MUSIC_DIR, name + ".wav"), fn(), peak=0.7)
    print(f"{len(SFX)} efekt, {len(MUSIC)} müzik katmanı yazıldı ({LOOP:.2f} sn döngü).")
