"""Metro Kapisi ses efektleri: tamami sentez (dis kayit yok), CC0.
Her dosya K-agirlikli (BS.1770) 200 ms en yuksek pencere duzeyine gore ayni hedefe cekilir.
Kullanim: python3 ses_uret.py <cikti klasoru>
"""
import math, os, sys, wave
import numpy as np
from scipy.signal import lfilter, butter, sosfilt

SR = 44100
rng = np.random.default_rng(11)
HEDEF = -19.0   # LUFS benzeri, 200 ms en yuksek pencere
TEPE = 0.89     # -1 dBFS


def t_(sure): return np.arange(int(sure * SR)) / SR
def gurultu(sure): return rng.uniform(-1, 1, int(sure * SR))
def bant(x, lo, hi, n=2): return sosfilt(butter(n, [lo, hi], btype='band', fs=SR, output='sos'), x)
def alcak(x, f, n=2): return sosfilt(butter(n, f, btype='low', fs=SR, output='sos'), x)
def yuksek(x, f, n=2): return sosfilt(butter(n, f, btype='high', fs=SR, output='sos'), x)
def us(t, tau): return np.exp(-t / tau)
def giris(t, a=0.004): return np.minimum(1.0, t / a)
def supur(f0, f1, sure, egri=1.0):
    t = t_(sure); u = (t / sure) ** egri; f = f0 * (f1 / f0) ** u
    return np.sin(2 * np.pi * np.cumsum(f) / SR), t


def kar(*parcalar):
    """(gecikme_sn, dizi) ciftlerini toplar."""
    n = max(int(g * SR) + len(x) for g, x in parcalar); y = np.zeros(n)
    for g, x in parcalar:
        i = int(g * SR); y[i:i + len(x)] += x
    return y


def can(f, sure, tau, kismi=((1, 1.0), (2.76, 0.45), (5.4, 0.22), (8.9, 0.1))):
    t = t_(sure); y = np.zeros(len(t))
    for k, a in kismi: y += a * np.sin(2 * np.pi * f * k * t) * us(t, tau / (0.6 + 0.4 * k))
    return y * giris(t, 0.002)


def nota(f, sure, tau=0.28):
    t = t_(sure)
    return (np.sin(2 * np.pi * f * t) + 0.32 * np.sin(2 * np.pi * 2 * f * t) + 0.12 * np.sin(2 * np.pi * 4 * f * t)) * us(t, tau) * giris(t, 0.003)


def it():
    g, t = supur(150, 62, 0.14, 0.6); govde = g * us(t, 0.045) * giris(t, 0.002)
    tn = t_(0.07); kumas = bant(gurultu(0.07), 500, 3200) * us(tn, 0.016) * 0.9
    tk = t_(0.012); tik = yuksek(gurultu(0.012), 2500) * us(tk, 0.003) * 0.5
    return kar((0, govde), (0, kumas), (0, tik))


def it_bos():
    n = gurultu(0.16); t = t_(0.16)
    zarf = np.sin(np.pi * np.minimum(1, t / 0.16)) ** 1.5
    a = bant(n, 350, 1400) * zarf; b = bant(n, 900, 3800) * zarf * (t / 0.16)
    return a + 0.6 * b


def tekme():
    g, t = supur(120, 36, 0.36, 0.5); govde = g * us(t, 0.11) * giris(t, 0.002)
    g2, t2 = supur(64, 30, 0.42, 0.5); alt = g2 * us(t2, 0.16) * 0.8
    tc = t_(0.05); catlak = bant(gurultu(0.05), 900, 6000) * us(tc, 0.009) * 1.1
    tm = t_(0.34); metal = sum(a * np.sin(2 * np.pi * f * tm + p) * us(tm, tau) for f, a, tau, p in ((412, .5, .09, 0), (668, .4, .07, 1), (1043, .3, .05, 2), (1571, .22, .04, .5), (2290, .14, .03, 1.7))) * 0.42
    ts = t_(0.3); tak = bant(gurultu(0.3), 200, 900) * us(ts, 0.07) * np.abs(np.sin(2 * np.pi * 23 * ts)) * 0.6
    return kar((0, govde), (0, alt), (0, catlak), (0.012, metal), (0.03, tak))


def giris_():
    g, t = supur(520, 980, 0.09, 0.7); a = g * us(t, 0.04) * giris(t, 0.003)
    tn = t_(0.09); h = bant(gurultu(0.09), 1200, 5000) * us(tn, 0.025) * 0.35
    return kar((0, a), (0, h))


def kusursuz(): return kar((0, nota(1046.5, 0.16, 0.07)), (0.055, nota(1318.5, 0.16, 0.07)), (0.11, nota(1568, 0.3, 0.11)))


def fis(sure, ters=False):
    t = t_(sure); u = t / sure; zarf = (u ** 0.4) * (1 - u) ** 1.4 if not ters else (1 - u) ** 0.5 * u ** 0.3
    return bant(gurultu(sure), 1800, 7500) * zarf


def kapi_ac(): return kar((0, fis(0.55) * 0.7), (0.02, can(1318.5, 0.5, 0.25) * 0.55), (0.24, can(1046.5, 0.6, 0.3) * 0.55), (0.42, alcak(gurultu(0.12), 260) * us(t_(0.12), 0.03) * 1.2))


def kapi_kapan():
    g, t = supur(110, 55, 0.16, 0.6); tok = g * us(t, 0.05)
    return kar((0, fis(0.42, True) * 0.6), (0.36, tok * 1.3), (0.36, bant(gurultu(0.06), 600, 3000) * us(t_(0.06), 0.012) * 0.6))


def kapi_uyari():
    p = []
    for i in range(3):
        t = t_(0.09); b = (np.sin(2 * np.pi * 1975 * t) + 0.4 * np.sin(2 * np.pi * 2637 * t)) * giris(t, 0.004) * np.minimum(1, (0.09 - t) / 0.01)
        p.append((i * 0.17, b))
    return kar(*p)


def duduk():
    sure = 0.62; t = t_(sure)
    titre = 1 + 0.035 * np.sin(2 * np.pi * 31 * t)
    faz = 2 * np.pi * np.cumsum(2850 * titre * (1 + 0.03 * us(t, 0.03))) / SR
    y = (np.sin(faz) + 0.35 * np.sin(2 * faz) + 0.12 * np.sin(3 * faz)) * (0.72 + 0.28 * np.sin(2 * np.pi * 31 * t + 1))
    nefes = bant(gurultu(sure), 2000, 6000) * 0.22
    zarf = giris(t, 0.012) * np.minimum(1, (sure - t) / 0.05)
    return (y + nefes) * zarf


def zil(): return kar((0, can(880, 0.9, 0.42)), (0.32, can(698.5, 1.1, 0.5)))


def melodi():
    # ozgun kisa kalkis ezgisi (Re major, kendi yazdigim dizi)
    D5, E5, Fs5, G5, A5, B5, D6, E6 = 587.33, 659.25, 739.99, 783.99, 880.0, 987.77, 1174.66, 1318.51
    dizi = [(A5, 1), (Fs5, 1), (D5, 1), (A5, 1), (B5, 1), (G5, 1), (E5, 1), (B5, 1), (A5, 1), (D6, 1), (E6, 1), (D6, 1), (B5, 1), (A5, 1), (Fs5, 1), (D6, 3)]
    p = []; g = 0.0; vurus = 0.17
    for f, u in dizi:
        p.append((g, nota(f, vurus * u + 0.35, 0.3))); p.append((g, nota(f / 2, vurus * u + 0.25, 0.2) * 0.35)); g += vurus * u
    return kar(*p)


def tik():
    t = t_(0.06); return np.sin(2 * np.pi * 1480 * t) * us(t, 0.012) * giris(t, 0.001)


def sikisma():
    p = []
    for i, g in enumerate((0, 0.07, 0.15, 0.21)):
        tm = t_(0.12); m = sum(a * np.sin(2 * np.pi * f * (1 + 0.02 * i) * tm) * us(tm, 0.03) for f, a in ((530, .6), (910, .5), (1730, .3), (2600, .2)))
        p.append((g, m * (1 - 0.15 * i))); p.append((g, bant(gurultu(0.03), 800, 5000) * us(t_(0.03), 0.006) * 0.7))
    return kar(*p)


def pop():
    g, t = supur(380, 950, 0.07, 0.6); return g * us(t, 0.03) * giris(t, 0.002)


def para(): return kar((0, can(1760, 0.18, 0.06, ((1, 1), (2.4, .5), (4.1, .3)))), (0.07, can(2349, 0.4, 0.14, ((1, 1), (2.4, .5), (4.1, .3)))))


def hata():
    def b(f, sure):
        t = t_(sure); return alcak(np.sign(np.sin(2 * np.pi * f * t)), 1400) * giris(t, 0.004) * np.minimum(1, (sure - t) / 0.02)
    return kar((0, b(233, 0.1)), (0.11, b(175, 0.16)))


def tren_gelis():
    sure = 4.2; t = t_(sure); u = t / sure
    zarf = np.clip(u / 0.75, 0, 1) ** 2 * np.clip((1 - u) / 0.22, 0, 1) ** 0.8
    ugultu = alcak(gurultu(sure), 240, 3) * 3.2 * zarf
    ray = bant(gurultu(sure), 300, 1600) * zarf * 0.5 * (0.6 + 0.4 * np.sign(np.sin(2 * np.pi * np.cumsum(9 * (1 - u * 0.85) + 0.5) / SR)))
    fren = np.sin(2 * np.pi * np.cumsum(2600 - 500 * u) / SR) * np.clip((u - 0.62) / 0.1, 0, 1) * np.clip((1 - u) / 0.2, 0, 1) * 0.07
    return ugultu + ray + fren


def tren_kalkis():
    sure = 5.2; t = t_(sure); u = t / sure
    zarf = np.clip(u / 0.08, 0, 1) * np.clip((1 - u) / 0.5, 0, 1)
    f = 140 * (1 + 2.8 * u ** 1.3); faz = 2 * np.pi * np.cumsum(f) / SR
    motor = (np.sin(faz) + 0.5 * np.sin(2 * faz) + 0.25 * np.sin(3.01 * faz)) * 0.22 * zarf
    ugultu = alcak(gurultu(sure), 220, 3) * 3.0 * zarf * (0.4 + 0.6 * u)
    ray = bant(gurultu(sure), 300, 1500) * zarf * 0.4 * (0.6 + 0.4 * np.sign(np.sin(2 * np.pi * np.cumsum(1 + 11 * u) / SR)))
    return motor + ugultu + ray


def ortam():
    sure = 9.0; gec = 1.5; n = int((sure + gec) * SR)
    x = alcak(rng.uniform(-1, 1, n), 420, 2) * 2 + bant(rng.uniform(-1, 1, n), 500, 1800) * 0.16
    t = np.arange(n) / SR; x *= 0.8 + 0.2 * np.sin(2 * np.pi * 0.21 * t) * np.sin(2 * np.pi * 0.13 * t + 1)
    x += 0.05 * np.sin(2 * np.pi * 100 * t) + 0.03 * np.sin(2 * np.pi * 200 * t)   # havalandirma/trafo ugultusu
    m = int(gec * SR); k = np.linspace(0, 1, m); y = x[:int(sure * SR)].copy()
    y[:m] = y[:m] * np.sqrt(k) + x[int(sure * SR):int(sure * SR) + m] * np.sqrt(1 - k)   # dikissiz dongu
    return y


def k_agirlik(x):
    # BS.1770 K-agirlik (48 kHz katsayilarinin 44.1 kHz karsiligi, bilineer yeniden hesap)
    def raf():
        f0, G, Q = 1681.974450955533, 3.999843853973347, 0.7071752369554196
        K = math.tan(math.pi * f0 / SR); Vh = 10 ** (G / 20); Vb = Vh ** 0.4996667741545416
        a0 = 1 + K / Q + K * K
        return [(Vh + Vb * K / Q + K * K) / a0, 2 * (K * K - Vh) / a0, (Vh - Vb * K / Q + K * K) / a0], [1, 2 * (K * K - 1) / a0, (1 - K / Q + K * K) / a0]
    def yg():
        f0, Q = 38.13547087602444, 0.5003270373238773
        K = math.tan(math.pi * f0 / SR); a0 = 1 + K / Q + K * K
        return [1, -2, 1], [1, 2 * (K * K - 1) / a0, (1 - K / Q + K * K) / a0]
    b, a = raf(); x = lfilter(b, a, x); b, a = yg(); return lfilter(b, a, x)


def duzey(x):
    """K-agirlikli 200 ms en yuksek pencere (LUFS benzeri)."""
    y = k_agirlik(np.concatenate([x, np.zeros(int(0.2 * SR))])); w = int(0.2 * SR)
    c = np.concatenate([[0], np.cumsum(y * y)]); ort = (c[w:] - c[:-w]) / w
    return -0.691 + 10 * math.log10(max(1e-12, ort.max()))


def yaz(yol, x):
    with wave.open(yol, 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((np.clip(x, -1, 1) * 32767).astype('<i2').tobytes())


SESLER = {'it': it, 'it_bos': it_bos, 'tekme': tekme, 'giris': giris_, 'kusursuz': kusursuz, 'kapi_ac': kapi_ac, 'kapi_kapan': kapi_kapan, 'kapi_uyari': kapi_uyari,
          'duduk': duduk, 'zil': zil, 'melodi': melodi, 'tik': tik, 'sikisma': sikisma, 'pop': pop, 'para': para, 'hata': hata,
          'tren_gelis': tren_gelis, 'tren_kalkis': tren_kalkis, 'ortam': ortam}
# algisal denge: cok tiz ya da cok kisa olanlar bir miktar asagi, agir vuruslar bir miktar yukari
FARK = {'tekme': 1.5, 'duduk': -2.0, 'tik': -3.0, 'pop': -1.5, 'giris': -1.5, 'it_bos': -2.5, 'ortam': -6.0, 'kapi_uyari': -2.0}

# oyundaki ses kimligi -> Assets/Audio altindaki dosya adi (AudioLibrary ayni eslemeyi kullanir)
DOSYA = {'it': 'SFX_Push', 'it_bos': 'SFX_PushMiss', 'tekme': 'SFX_Kick', 'giris': 'SFX_Board', 'kusursuz': 'SFX_Perfect',
         'kapi_ac': 'SFX_DoorOpen', 'kapi_kapan': 'SFX_DoorClose', 'kapi_uyari': 'SFX_DoorWarning', 'duduk': 'SFX_Whistle', 'zil': 'SFX_Bell',
         'melodi': 'SFX_DepartureMelody', 'tik': 'SFX_Tick', 'sikisma': 'SFX_Jam', 'pop': 'SFX_Pop', 'para': 'SFX_Money', 'hata': 'SFX_Error',
         'tren_gelis': 'SFX_TrainArrive', 'tren_kalkis': 'SFX_TrainDepart', 'ortam': 'SFX_StationAmbience'}

if __name__ == '__main__':
    cikti = sys.argv[1]; os.makedirs(cikti, exist_ok=True); satirlar = []
    for ad, f in SESLER.items():
        x = np.asarray(f(), dtype=float); x -= x.mean()
        if ad != 'ortam':
            n = min(len(x), int(0.012 * SR)); x[-n:] *= np.linspace(1, 0, n)
        hedef = HEDEF + FARK.get(ad, 0.0)
        x *= 10 ** ((hedef - duzey(x)) / 20)
        tepe = np.abs(x).max()
        if tepe > TEPE: x = np.tanh(x / TEPE * 1.0) * TEPE if tepe < TEPE * 1.6 else x * (TEPE / tepe)
        yaz(os.path.join(cikti, DOSYA.get(ad, ad) + '.wav'), x)
        satirlar.append('%-12s sure=%.2f sn  duzey=%6.1f  hedef=%6.1f  tepe=%5.1f dBFS' % (ad, len(x) / SR, duzey(x), hedef, 20 * math.log10(np.abs(x).max())))
    print('\n'.join(satirlar))
