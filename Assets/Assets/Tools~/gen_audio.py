"""Oyunun sentezlenmiş sesleri ve müzikleri (proje içinde üretildi, örnek/kayıt kullanılmadı).
Kullanım: python gen_audio.py <Assets/Assets klasörü>"""
import sys, os
import numpy as np
from scipy.io import wavfile
from scipy.signal import butter, lfilter

ROOT = sys.argv[1]
SR = 22050
rng = np.random.default_rng(7)

def t_(d): return np.arange(int(SR * d)) / SR
def env(n, a=0.005, r=0.2, total=None):
    """Hızlı atak, üstel sönüm."""
    x = np.arange(n) / SR
    e = np.minimum(1, x / max(a, 1e-4)) * np.exp(-x / max(r, 1e-4))
    return e
def lp(x, f, o=2): b, a = butter(o, f / (SR / 2), "low"); return lfilter(b, a, x)
def hp(x, f, o=2): b, a = butter(o, f / (SR / 2), "high"); return lfilter(b, a, x)
def bp(x, lo, hi, o=2): b, a = butter(o, [lo / (SR / 2), hi / (SR / 2)], "band"); return lfilter(b, a, x)
def note(f, d, kind="sine", r=0.3, a=0.005, vib=0.0):
    t = t_(d)
    ph = 2 * np.pi * f * t + (vib * np.sin(2 * np.pi * 5.5 * t))
    if kind == "sine": w = np.sin(ph)
    elif kind == "bell": w = np.sin(ph) + 0.5 * np.sin(2.76 * ph) + 0.25 * np.sin(5.4 * ph)
    elif kind == "pluck": w = sum(np.sin(k * ph) / k for k in range(1, 7)); w = lp(w, min(5000, f * 6))
    elif kind == "brass": w = lp(sum(np.sin(k * ph) / k for k in range(1, 12)), f * 5)
    elif kind == "pad": w = sum(np.sin(2 * np.pi * f * (1 + dt) * t) for dt in (-0.004, 0, 0.005)) / 3
    return w * env(len(t), a, r)
def mix(total, parts):
    out = np.zeros(int(SR * total))
    for start, sig in parts:
        i = int(SR * start); j = min(len(out), i + len(sig)); out[i:j] += sig[: j - i]
    return out
def hz(n): return 440.0 * 2 ** ((n - 69) / 12)   # MIDI nota -> Hz
def save(x, rel, peak=0.85):
    x = x / (np.max(np.abs(x)) + 1e-9) * peak
    p = os.path.join(ROOT, rel); wavfile.write(p, SR, (x * 32767).astype(np.int16)); print(p)

# ---------------------------------------------------------------- efektler
def click():
    n = rng.standard_normal(int(SR * 0.03)) * env(int(SR * 0.03), 0.0005, 0.006)
    return mix(0.06, [(0, hp(n, 2500) * 0.6), (0, note(1500, 0.05, "sine", 0.012, 0.0005) * 0.5)])
def alert():
    return mix(0.9, [(0, note(hz(76), 0.8, "bell", 0.35)), (0.14, note(hz(81), 0.75, "bell", 0.4))])
def win():
    seq = [72, 76, 79, 84]
    parts = [(i * 0.13, note(hz(n), 0.4, "brass", 0.25, 0.01)) for i, n in enumerate(seq)]
    chord = sum(note(hz(n), 1.6, "brass", 0.9, 0.02) for n in (72, 76, 79, 84))
    parts.append((0.55, chord * 0.8))
    parts += [(0.55 + k * 0.07, note(hz(96 + s), 0.5, "bell", 0.3) * 0.25) for k, s in enumerate((0, 4, 7, 12))]
    return mix(2.4, parts)
def lose():
    seq = [67, 63, 60, 55]
    parts = [(i * 0.32, note(hz(n), 0.9, "brass", 0.5, 0.03) * (1 - i * 0.12)) for i, n in enumerate(seq)]
    parts.append((1.2, sum(note(hz(n), 1.6, "pad", 0.9, 0.05) for n in (48, 51, 55)) * 0.6))
    return mix(3.0, parts)
def hit(big=False):
    d = 0.6 if big else 0.35
    t = t_(d); f = (40 if big else 55) + (110 if big else 90) * np.exp(-t * 18)
    body = np.sin(2 * np.pi * np.cumsum(f) / SR) * env(len(t), 0.002, 0.18 if big else 0.1)
    n = rng.standard_normal(len(t)) * env(len(t), 0.001, 0.05 if big else 0.03)
    crack = bp(n, 800, 4000) * (0.9 if big else 0.6)
    rumble = lp(rng.standard_normal(len(t)), 300) * env(len(t), 0.002, 0.25) * 0.8 if big else 0
    return body * 1.2 + crack + rumble
def heal():
    seq = [72, 76, 79, 83, 86]
    return mix(1.3, [(i * 0.08, note(hz(n), 0.8, "bell", 0.35, 0.01) * 0.6) for i, n in enumerate(seq)] +
               [(0, note(hz(60), 1.2, "pad", 0.6, 0.15) * 0.5)])
def ability():
    d = 0.55; t = t_(d)
    n = rng.standard_normal(len(t))
    sweep = np.zeros_like(n)
    # yükselen hışırtı: bant geçiren gürültünün merkez frekansı yükselir
    for k, c in enumerate(np.linspace(400, 3000, 8)):
        seg = slice(k * len(t) // 8, (k + 1) * len(t) // 8)
        sweep[seg] = bp(n, c * 0.6, c * 1.4)[seg]
    w = sweep * np.sin(np.pi * t / d) ** 2
    return mix(0.8, [(0, w * 0.8), (0.42, hit(False) * 0.7)])
def token_gain():
    return mix(0.8, [(k * 0.06, note(hz(n), 0.5, "bell", 0.18) * 0.5) for k, n in enumerate((88, 91, 95))])
def token_spend():
    d = 0.45; t = t_(d); f = 1800 * np.exp(-t * 4) + 300
    w = np.sin(2 * np.pi * np.cumsum(f) / SR) * env(len(t), 0.005, 0.15)
    return w * 0.6 + bp(rng.standard_normal(len(t)), 1000, 5000) * env(len(t), 0.002, 0.08) * 0.3

sfx = {"ui_click": click(), "turn_alert": alert(), "match_win": win(), "match_lose": lose(),
       "hit": hit(), "hit_big": hit(True), "heal": heal(), "ability": ability(),
       "token_gain": token_gain(), "token_spend": token_spend()}
for k, v in sfx.items(): save(v, f"Audio/SFX/{k}.wav")

# ---------------------------------------------------------------- müzik (döngü)
def loop_mix(total, parts):
    """Kuyruğu başa sararak dikişsiz döngü."""
    out = np.zeros(int(SR * total))
    for start, sig in parts:
        i = int(SR * start)
        idx = (np.arange(len(sig)) + i) % len(out)
        np.add.at(out, idx, sig)
    return out

def menu_music():
    # Am - F - C - G, yavaş pad + arp; 4 akor x 2 tur, akor başı 4 sn
    chords = [(57, 60, 64), (53, 57, 60), (48, 52, 55), (55, 59, 62)]
    bar = 4.0; total = bar * 8; parts = []
    for b in range(8):
        ch = chords[b % 4]; s = b * bar
        parts.append((s, sum(note(hz(n), bar + 1.5, "pad", 2.2, 0.8) for n in ch) * 0.35))
        parts.append((s, note(hz(ch[0] - 12), bar + 1, "sine", 2.0, 0.3) * 0.35))
        arp = [ch[0] + 12, ch[1] + 12, ch[2] + 12, ch[1] + 12, ch[0] + 24, ch[2] + 12, ch[1] + 12, ch[2] + 12]
        for k, n in enumerate(arp):
            parts.append((s + k * bar / 8, note(hz(n), 1.2, "pluck", 0.5, 0.004) * 0.22))
        if b % 2 == 1:   # ara sıra yüksek çan melodisi
            parts.append((s + 1.0, note(hz(ch[2] + 24), 1.6, "bell", 0.8) * 0.12))
    x = loop_mix(total, parts)
    return lp(x, 6000)

def match_music():
    # Dm - Bb - C - A, ritmik davul + ostinato; 4 akor x 2 tur, akor başı 2.4 sn (100 bpm)
    chords = [(50, 53, 57), (46, 50, 53), (48, 52, 55), (45, 49, 52)]
    beat = 0.6; bar = beat * 4; total = bar * 16; parts = []
    def drum(big):
        d = 0.4; t = t_(d); f = 50 + 80 * np.exp(-t * 25)
        return np.sin(2 * np.pi * np.cumsum(f) / SR) * env(len(t), 0.002, 0.12) * (1.0 if big else 0.55)
    def shaker():
        n = int(SR * 0.08); return hp(rng.standard_normal(n), 5000) * env(n, 0.002, 0.02) * 0.25
    for b in range(16):
        ch = chords[(b // 2) % 4]; s = b * bar
        parts.append((s, sum(note(hz(n), bar + 0.6, "pad", 1.2, 0.3) for n in ch) * 0.22))
        for k in range(4):
            parts.append((s + k * beat, drum(k in (0, 2))))
            parts.append((s + k * beat + beat / 2, shaker()))
        ost = [ch[0] + 12, ch[2] + 12, ch[1] + 12, ch[2] + 12] * 2
        for k, n in enumerate(ost):
            parts.append((s + k * beat / 2, note(hz(n), 0.4, "pluck", 0.18, 0.003) * 0.2))
        parts.append((s, note(hz(ch[0] - 12), bar, "pluck", 0.6, 0.004) * 0.45))
        if b >= 8 and b % 2 == 0:   # ikinci turda brass motif
            for k, n in enumerate((ch[0] + 12, ch[1] + 12, ch[2] + 12)):
                parts.append((s + k * beat, note(hz(n), beat * 1.5, "brass", 0.4, 0.02) * 0.16))
    return lp(loop_mix(total, parts), 7000)

save(menu_music(), "Audio/Music/music_menu.wav", 0.6)
save(match_music(), "Audio/Music/music_match.wav", 0.6)
