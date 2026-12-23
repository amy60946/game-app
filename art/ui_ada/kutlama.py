# Ada Atölyesi — kutlama parçaları (Resources/Games/kt_*). Kullanım: <bpy python> art/ui_ada/kutlama.py [ad …] [--kur]
# Kutlama sahnesi oyunda bu parçalardan kurulur (UI/Celebration): lomboz + kapakları, deniz yıldızı, gemi çanı, pusula, asma rozet, baloncuk, konfeti.
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from takim import *

CIK = os.path.join(TMP, 'cikti', 'Kutlama'); HEDEF = os.path.join(RES, 'Games'); S = {}
def parca(gen, yuk, kb=130):
    def k(f): S[f.__name__] = (f, gen, yuk, kb); return f
    return k
def canlan(A): A = A.copy(); A[..., :3] = np.clip(A[..., :3], 0, 1) ** 0.80 * np.array([1.03, 1.0, 0.97], np.float32); A[..., :3] = np.clip(A[..., :3], 0, 1); return A      # pirinç oyunda donuk durmasın
def cember(R, n=64, z=0.0): return [(R * math.cos(a), R * math.sin(a), z) for a in np.linspace(0, 2 * math.pi, n, endpoint=False)]
def don_z(o, a): o.rotation_euler = (0, 0, math.radians(a)); return o

# ------------------------------------------------------------------ lomboz

@parca(512, 512, 330)
def cerceve():
    # on iki kaburgalı ahşap kasnak, içte pirinç bilezik, dışta halat
    n = 12; h = math.pi / n
    for i in range(n):
        sd = lambda x, y: np.maximum(np.abs(np.hypot(x, y) - 0.765) - 0.135, (np.abs(np.arctan2(x, y)) - h) * np.hypot(x, y) + 0.006)
        don_z(yukselti(sd, lambda x, y, d: 0.02 + 0.16 * yuv(d, 0.07) / 0.07 * (1 - 0.35 * ((np.hypot(x, y) - 0.765) / 0.135) ** 2), (-0.30, 0.55, 0.30, 0.95), 0.008, ahsap(('bal', 'kiremit', 'bal', 'acik')[i % 4], 'x', olcek=1.1, tohum=i * 3.1), {'aydin': lambda x, y, d: 0.22 * np.exp(-(d / 0.03) ** 2)}, etek=0.2), i * 30)
    pr = pirinc(); boru(cember(0.625, 64, 0.13), 0.050, pr, n=200, kapali=True, na=32); boru(cember(0.578, 64, 0.04), 0.022, metal('#c98a32', 0.35, '#7a4a12'), n=160, kapali=True)
    halat(cember(0.915, 64, 0.06), 0.062, halat_m(), kapali=True)
    for i in range(8): a = math.radians(22.5 + i * 45); civi(0.768 * math.cos(a), 0.768 * math.sin(a), 0.17, 0.042, pr)

def _kapak(i):
    # üçgen kapak: ortaya doğru yükselen yelpaze; boyalı ahşap, kenarında pirinç şerit
    s, c = math.sin(math.radians(29.2)), math.cos(math.radians(29.2)); R = 0.70; y = yumusat([(0, 0.018), (R * s, R * c), (-R * s, R * c)], [0.02, 0.03, 0.03])
    ton = ('turkuaz', 'acik')[i % 2]; yuks = lambda x, y_, d: 0.05 + 0.26 * np.clip(1 - y_ / 0.62, 0, 1) + 0.035 * yuv(d, 0.03) / 0.03
    don_z(yukselti(lambda x, y_: sd_cokgen(x, y_, y), yuks, (-0.40, 0, 0.40, 0.64), 0.006, ahsap(ton, 'y', olcek=0.75, tohum=i * 2.3, damar=0.55, puruz=0.45), {'aydin': lambda x, y_, d: 0.25 * np.exp(-(d / 0.02) ** 2) - 0.6 * np.exp(-((d - 0.045) / 0.010) ** 2)}, etek=0.12), -60 * i)
    a = math.radians(90 - 60 * i); civi(0.47 * math.cos(a), 0.47 * math.sin(a), 0.13, 0.032, pirinc())
for _i in range(6): S['kapak%d' % _i] = ((lambda i: lambda: _kapak(i))(_i), 384, 384, 60)

# ------------------------------------------------------------------ nesneler

@parca(256, 256, 90)
def yildiz():
    # deniz yıldızı: tombul kollar, sırtında krem benekler
    y = yumusat([((0.98 if i % 2 == 0 else 0.40) * math.sin(math.pi * i / 5 + (0.10 if i % 2 == 0 else 0)) , (0.98 if i % 2 == 0 else 0.40) * math.cos(math.pi * i / 5 + (0.10 if i % 2 == 0 else 0))) for i in range(10)], [0.20, 0.16] * 5, 10)
    yukselti(lambda a, b: sd_cokgen(a, b, y), lambda a, b, d: 0.34 * yuv(d, 0.34) / 0.34 + 0.022 * np.sin(a * 31) * np.sin(b * 29) * np.clip(d / 0.1, 0, 1), (-1, -1, 1, 1), 0.011, duz('#ff8038', 0.55, 0.25, 0.25), etek=0.1); bn = duz('#ffe3b0', 0.6, 0.1, 0.3)
    for i in range(5):
        for r, b in ((0.22, 0.060), (0.40, 0.052), (0.57, 0.042), (0.72, 0.032)): a = 2 * math.pi * i / 5 + 0.10 * r; kure((r * math.sin(a), r * math.cos(a), 0.34 - 0.13 * r), b, bn, (1, 1, 0.7), seg=20)
    kure((0, 0, 0.33), 0.075, bn, (1, 1, 0.7), seg=24)

@parca(384, 384, 170)
def can():
    # gemi çanı: pirinç gövde, ahşap boyunduruk
    donel(prof_yumusat([(0.001, 0.50), (0.20, 0.50), (0.34, 0.42), (0.42, 0.22), (0.46, -0.12), (0.56, -0.40), (0.74, -0.60), (0.78, -0.70), (0.70, -0.74), (0.001, -0.70)], 0.05), pirinc(), 96)
    for y, r in ((0.30, 0.405), (-0.30, 0.535), (-0.63, 0.765)): boru([(r * math.cos(a), y, r * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 48, endpoint=False)], 0.026, metal('#c98a32', 0.33, '#7a4a12'), n=120, kapali=True)
    kutu(1.18, 0.20, 0.26, ahsap('kiremit', olcek=1.0), 0.07, (0, 0.62, 0)); boru([(-0.12, 0.60, 0.13), (-0.12, 0.46, 0.17), (0.12, 0.46, 0.17), (0.12, 0.60, 0.13)], 0.045, pirinc(), n=40)
    levha(yildiz_yolu(0.20, 0.105, 0.05), 0.06, metal('#ffd873', 0.25, '#b57a22'), 0.02, yer=(0, 0.00, 0.44), don=(-6, 0, 0)); halat([(0, 0.70, 0), (0, 0.98, 0)], 0.055, halat_m()); grup(None, (7, 0, 0))

@parca(128, 192, 40)
def tokmak(): kure((0, -0.62, 0), 0.30, pirinc()); boru([(0, -0.40, 0), (0, 0.95, 0)], 0.075, metal('#c98a32', 0.33, '#7a4a12'), n=30)

@parca(512, 512, 260)
def pusula():
    pr = pirinc(); donel(prof_yumusat([(0.80, 0.02), (0.84, 0.16), (0.90, 0.20), (0.96, 0.14), (0.98, 0.0), (0.96, -0.1)], 0.03), pr, 120, 'z')
    yukselti(lambda x, y: sd_cember(x, y, 0.83), lambda x, y, d: 0.0 * x, (-0.85, -0.85, 0.85, 0.85), 0.02, parsomen())
    boru(cember(0.70, 64, 0.01), 0.010, duz('#7a4a22', 0.8), n=160, kapali=True); boru(cember(0.36, 48, 0.01), 0.008, duz('#7a4a22', 0.8), n=120, kapali=True); kh = duz('#5a3418', 0.8)
    for i in range(32): a = 2 * math.pi * i / 32; u = 0.75 if i % 4 else 0.70; boru([(u * math.sin(a), u * math.cos(a), 0.01), (0.79 * math.sin(a), 0.79 * math.cos(a), 0.01)], 0.010 if i % 4 else 0.016, kh, n=6, na=8, egri=False)
    for i in range(8):
        R = 0.66 if i % 2 == 0 else 0.42; w = 0.085 if i % 2 == 0 else 0.065
        for s, m in ((1, '#1f8e93' if i % 2 == 0 else '#d59a46'), (-1, '#0f5a62' if i % 2 == 0 else '#a8702a')): don_z(levha([(0, 0), (s * w, w * 1.3), (0, R)] if s > 0 else [(0, 0), (0, R), (s * w, w * 1.3)], 0.03, duz(m, 0.6), 0.006, yer=(0, 0, 0.02 if i % 2 else 0.035)), -45 * i)
    boru([(0, 0.93, 0.0), (0, 0.97, 0.0)], 0.10, pr, n=8)

@parca(96, 384, 50)
def ibre():
    # iki renkli iğne: tuval 1:4, iğne boyu tuvali doldurur
    for s in (1, -1):
        for k, r in ((1, '#f0563f' if s > 0 else '#fff1d2'), (-1, '#c23a28' if s > 0 else '#d9c39a')): levha([(0, 0), (k * 0.17, 0), (0, s * 0.93)] if k * s > 0 else [(0, 0), (0, s * 0.93), (k * 0.17, 0)], 0.10, duz(r, 0.45, 0.3), 0.02, yer=(0, 0, 0.1))
    kure((0, 0, 0.18), 0.105, pirinc(), (1, 1, 0.6))

@parca(512, 512, 260)
def pusula_kapak():
    pr = pirinc(); donel(prof_yumusat([(0.001, 0.30), (0.40, 0.27), (0.74, 0.17), (0.82, 0.13), (0.86, 0.19), (0.93, 0.18), (0.98, 0.05), (0.97, -0.06)], 0.03), pr, 120, 'z'); ky = metal('#ffd873', 0.25, '#b57a22')
    levha(yildiz_yolu(0.30, 0.15, 0.06), 0.06, ky, 0.02, yer=(0, 0.16, 0.31))
    for j in range(3): boru([(x, -0.22 - 0.13 * j + 0.035 * math.sin(x * 14 + j), 0.29 - 0.10 * (x * x + (0.22 + 0.13 * j) ** 2)) for x in np.linspace(-0.44 + 0.07 * j, 0.44 - 0.07 * j, 26)], 0.022, ky, n=70)
    for i in range(16): a = 2 * math.pi * i / 16; kure((0.72 * math.cos(a), 0.72 * math.sin(a), 0.185), 0.026, ky, seg=16)

@parca(512, 512, 260)
def rozet():
    # ağaç dilimi: kabuklu kenar, halkalı yüz, pirinç defne; üstte askı halkası
    kb = lambda a: 0.80 + 0.018 * np.sin(a * 5 + 1) + 0.012 * np.sin(a * 11); sd = lambda x, y: np.hypot(x, y + 0.08) - kb(np.arctan2(y + 0.08, x))
    yukselti(sd, lambda x, y, d: 0.10 * yuv(d, 0.05) / 0.05, (-0.9, -0.98, 0.9, 0.8), 0.012, kabuk(), etek=0.25); yukselti(lambda x, y: sd(x, y) + 0.085, lambda x, y, d: 0.11 + 0.02 * yuv(d, 0.03) / 0.03, (-0.8, -0.9, 0.8, 0.7), 0.012, kesit(merkez=(0.04, -0.05)))
    pr = pirinc()
    for s in (-1, 1):
        for i in range(8): a = math.radians(-78 + i * 20.5); x, y = 0.55 * math.cos(a), 0.55 * math.sin(a) - 0.08; yaprak(0.24, 0.080, pr, (s * x, y, 0.15), (0, 0, s * (math.degrees(a) + 8 - 0) if s > 0 else 180 - (math.degrees(a) + 8)), kiv=0.15, kat=0.3)
    boru(cember(0.075, 24, 0), 0.026, pr, n=60, kapali=True).location = (0, 0.80, 0.1); civi(0, 0.70, 0.12, 0.05, pr)

@parca(64, 256, 40)
def ip(): halat([(0, -1.2, 0), (0, 1.2, 0)], 0.105, halat_m())

# ------------------------------------------------------------------ konfeti (renk oyunda çarpanla gelir: açık tonda çizilir)

@parca(96, 96, 14)
def kon_kabuk():
    a0 = 1.02; sd = lambda x, y: np.maximum(np.hypot(x, y + 0.70) - 1.50 - 0.045 * np.cos(np.arctan2(x, y + 0.70) * 18), (np.abs(np.arctan2(x, y + 0.70)) - a0 * 0.62) * np.hypot(x, y + 0.70))
    yukselti(sd, lambda x, y, d: 0.24 * yuv(d, 0.35) / 0.35 + 0.075 * np.cos(np.arctan2(x, y + 0.70) * 18), (-1.1, -0.8, 1.1, 0.95), 0.014, duz('#fff0e4', 0.45, 0.3, 0.2), etek=0.05); kutu(0.42, 0.24, 0.2, duz('#ffe6d4', 0.45, 0.3), 0.08, (0, -0.68, 0.02))

@parca(96, 96, 14)
def kon_tac():
    sd = lambda x, y: np.maximum(sd_cember(x * 1.45, y + 0.02, 0.92), -sd_cember(x, y - 1.08, 0.26)); yukselti(sd, lambda x, y, d: 0.18 * yuv(d, 0.5) / 0.5 - 0.05 * np.exp(-(x / 0.05) ** 2) + 0.25 * x * x, (-0.8, -1, 0.8, 1), 0.014, duz('#fff3f3', 0.6, 0.1, 0.3))

@parca(96, 144, 16)
def kon_serit():
    t = np.linspace(-1, 1, 60); w = np.linspace(-0.16, 0.16, 7); P = np.stack([np.stack([0.34 * np.sin(q * 5.2) + 0 * w, q * 0.92 + w * 0.55, 0.34 * np.cos(q * 5.2) + w * 0.6], -1) for q in t]); o = izgara(P, duz('#ffffff', 0.7, 0.0, 0.0, 0.55)); o.rotation_euler = (0, 0, math.radians(14))

# ------------------------------------------------------------------ boyanan parçalar (Blender'sız)

def _ag(n): u = (np.arange(n) + 0.5) / n * 2 - 1; return np.meshgrid(u, -u)
def _renk(t, dur):
    P = np.array([d[0] for d in dur]); K = np.array([[int(d[1][i:i + 2], 16) / 255 for i in (1, 3, 5)] for d in dur]); return np.stack([np.interp(t, P, K[:, k]) for k in range(3)], -1)
def _gurultu(X, Y, f, tohum):
    r = np.random.RandomState(tohum); o = np.zeros_like(X)
    for k in range(6): a = r.uniform(0, 6.28); o += np.sin((X * math.cos(a) + Y * math.sin(a)) * f * (1 + k * 0.37) + r.uniform(0, 6.28)) / (1 + k * 0.4)
    return o / 3
def cam_ic(ad, dur, tohum):
    """Lombozun içi: ışıyan deniz camı; ortası aydınlık, su kırılımı çizgili, dibe doğru koyu."""
    X, Y = _ag(384); r = np.hypot(X, Y - 0.12); w = _gurultu(X, Y, 3.1, tohum); t = np.clip(r * 0.92 + 0.10 * w, 0, 1); C_ = _renk(t, dur); kv = np.abs(_gurultu(X + 0.2 * w, Y - 0.2 * w, 7.5, tohum + 3)); isil = np.clip(1 - kv * 7, 0, 1) ** 2 * np.clip(1.05 - r, 0, 1) * 0.30
    aci = np.arctan2(X, Y - 0.12); hz = np.clip(np.cos(aci * 9 + 0.6 * np.sin(aci * 2)), 0, 1) ** 3 * np.clip(r * 1.6, 0, 1) * np.clip(1.1 - r, 0, 1) * 0.16; C_ = C_ + (isil + hz)[..., None] * (1 - C_) ; C_ *= (1 - 0.22 * np.clip(-Y, 0, 1) ** 1.5)[..., None]
    for x, y, b in np.random.RandomState(tohum).uniform([-0.8, -0.9, 0.02], [0.8, 0.5, 0.055], (14, 3)): d = np.hypot(X - x, Y - y); C_ += (np.exp(-((d - b) / 0.010) ** 2) * 0.35 + np.exp(-(np.hypot(X - x + b * .4, Y - y - b * .4) / (b * .25)) ** 2) * 0.6)[..., None] * (1 - C_)
    return np.dstack([np.clip(C_, 0, 1), np.clip((0.995 - np.hypot(X, Y)) * 190, 0, 1)])
BOYA = {
    'cam_deniz': lambda: cam_ic('d', [(0, '#fff6cf'), (0.28, '#a8f0e0'), (0.58, '#35bfc0'), (0.82, '#137f97'), (1, '#0b4d6e')], 4),
    'cam_gun': lambda: cam_ic('g', [(0, '#fff8d6'), (0.28, '#ffd98a'), (0.58, '#ff9d5c'), (0.82, '#e4605a'), (1, '#8f3458')], 9),
    'cam_gece': lambda: cam_ic('n', [(0, '#f3ecff'), (0.28, '#b9b4ff'), (0.58, '#6d78e0'), (0.82, '#3b49a6'), (1, '#1d2560')], 14),
}
def _balon():
    """Büyüme baloncuğu: ortası neredeyse saydam, kenarı yanardöner, iki parlak yay."""
    X, Y = _ag(512); r = np.hypot(X, Y); a = np.arctan2(Y, X); k = np.clip(r / 0.97, 0, 1); C_ = _renk((np.sin(a * 2 + k * 3) * 0.5 + 0.5), [(0, '#8fe6ff'), (0.4, '#c9b6ff'), (0.7, '#ffd0ea'), (1, '#bff7e2')]); al = 0.10 + 0.62 * k ** 7
    for ac, ge, rr, g in ((2.25, 0.55, 0.80, 0.050), (-0.85, 0.34, 0.84, 0.030)): d = np.abs((a - ac + np.pi) % (2 * np.pi) - np.pi); s = np.exp(-((r - rr) / g) ** 2) * np.clip(1 - (d / ge) ** 2, 0, 1); C_ += s[..., None] * (1 - C_); al = np.maximum(al, s * 0.95)
    return np.dstack([np.clip(C_, 0, 1), al * np.clip((0.97 - r) * 250, 0, 1)])
BOYA['balon'] = _balon

if __name__ == '__main__':
    ar = sys.argv[1:]; kur = '--kur' in ar; ad = [a for a in ar if not a.startswith('--')] or list(S) + list(BOYA)
    for a in ad:
        try:
            if a in BOYA: A = BOYA[a]().astype(np.float32); kb0 = 200
            else:
                f, w, h, kb0 = S[a]; sahne(w, h, ust=2 if w > 300 else 3, ornek=56); f()
                if a not in ('cerceve', 'ibre', 'ip') and not a.startswith('kapak'): otur(0.955, oran=w / h)
                A = cek(a, w, h, kesk=0.6, doygun=1.05, son=canlan if a in ('can', 'tokmak', 'pusula', 'pusula_kapak', 'rozet', 'ibre') else None)
            kb = yaz(A, os.path.join(CIK, a + '.png'), kb0); log('   ', a, '%.0f KB' % kb)
            if kur: yaz(A, os.path.join(HEDEF, 'kt_' + a + '.png'), kb0)
        except Exception as e:
            import traceback; log('HATA', a, repr(e)[:160], traceback.format_exc().strip().splitlines()[-3:][0][:160])
