# Ada Atölyesi — 9 dilimli arayüz parçaları (Resources/UI).
# Kullanım: <bpy python> art/ui_ada/parcalar.py [ad …] [--kur]      (--kur: Resources/UI'ye de yazar; yoksa yalnız geçici klasör)
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from takim import *

CIK = os.path.join(TMP, 'cikti', 'UI'); HEDEF = os.path.join(RES, 'UI'); P = {}
def parca(gen, yuk, birim=2.0, **ek):
    def d(f): P[f.__name__] = (f, gen, yuk, birim, ek); return f
    return d

def orta_duz(A, sol, sag, ust=0, alt=0, yumusak=22, s=34):
    """Uzayan bölgeyi uzama yönünde düzler: yatay uzayan sütunlarda yatay, dikey uzayan satırlarda dikey ayrıntı kalmaz."""
    X = A.copy(); X[..., :3] *= X[..., 3:]; H, W = X.shape[:2]
    if sol + sag:
        a, b = int(sol), W - int(sag); x = np.arange(a, b); w = ss(0, yumusak, np.minimum(x - a, b - 1 - x))[None, :, None]; X[:, a:b] = X[:, a:b] * (1 - w) + bula(X[:, a:b], s, (1,)) * w
    if ust + alt:
        a, b = int(ust), H - int(alt); y = np.arange(a, b); w = ss(0, yumusak, np.minimum(y - a, b - 1 - y))[:, None, None]; X[a:b] = X[a:b] * (1 - w) + bula(X[a:b], s, (0,)) * w
    al = X[..., 3:]; X[..., :3] = np.where(al > 1e-4, X[..., :3] / np.maximum(al, 1e-4), 0); return np.clip(X, 0, 1)

def gri(A):
    """Renkle çarpılacak parça: tam nötr, en açık yeri beyaza yakın."""
    A = A.copy(); g = A[..., :3] @ np.array([.3, .59, .11], np.float32); A[..., :3] = np.clip(g * 1.06, 0, 1)[..., None]; return A

# ------------------------------------------------------------------ düğmeler: ahşap kasa + deniz camı yüz

def kasa(w, h, r, cy, wi, hi, ri, mat, yuk=0.26, oyma=True, hs=0.011, ad='kasa'):
    dis = lambda x, y: sd_kutu(x, y, w, h, r); ic = lambda x, y: sd_kutu(x, y - cy, wi, hi, ri)
    def z(x, y, d):
        e = ic(x, y); k = np.minimum(yuv(d, 0.13) / 0.13, np.clip(yuv(np.maximum(e, 0), 0.06) / 0.06, 0, 1)); q = 0.02 + yuk * k
        return q - (0.035 * np.exp(-((e - 0.115) / 0.02) ** 2) if oyma else 0)
    def ay(x, y, d): e = ic(x, y); return 0.30 * np.exp(-(d / 0.07) ** 2) + 0.18 * np.exp(-((e - 0.07) / 0.03) ** 2) - 0.75 * np.exp(-(np.maximum(e, 0) / 0.035) ** 2) - (0.42 * np.exp(-((e - 0.115) / 0.02) ** 2) if oyma else 0)
    return yukselti(dis, z, (-w, -h, w, h), hs, mat, {'aydin': ay}, etek=0.1, ad=ad)

def yuz(wi, hi, ri, cy, mat, yuk=0.17, taban=0.05, r=0.17, bombe=0.05, hs=0.011):
    return yukselti(lambda x, y: sd_kutu(x, y - cy, wi, hi, ri), lambda x, y, d: taban + yuk * yuv(d, r) / r + bombe * (1 - ((y - cy) / hi) ** 2), (-wi, cy - hi, wi, cy + hi), hs, mat, {'ic': lambda x, y, d: np.clip(d / 0.4, 0, 1), 'dik': lambda x, y, d: np.clip((y - cy) / hi, -1, 1) + 0.9 * np.exp(-(((y - cy) / hi - 0.60) / 0.16) ** 2) * -1.1 * ss(0.06, 0.22, d)}, ad='yuz')

def dugme(ton, tohum=1):
    W, H = 1.79, 0.965; cy = 0.055; kasa(W, H, 0.60, cy, W - 0.235, H - 0.265, 0.40, ahsap('bal', budak=((-1.62, 0.62, 0.05),), tohum=tohum, olcek=1.1))
    yuz(W - 0.265, H - 0.295, 0.38, cy, cam(ton, duz=True, isik=0.26)); ip = halat_m()
    for s in (-1, 1): sarim((s * (W - 0.118), cy - 0.17, 0.12), (s * (W - 0.118), cy + 0.17, 0.12), 0.135, 0.040, 4.5, ip, Ry=0.18)
    ym = yaprak_m(); yosun([(-1.50, -0.80, 0.24, 1.0), (-1.37, -0.86, 0.22, 0.75), (-1.61, -0.70, 0.22, 0.7)], yosun_m(), 0.085, tohum, 70); dal(1.47, -0.78, 0.30, 72, ym, 0.85, 2, tohum=tohum); dal(1.47, -0.78, 0.32, -40, ym, 0.62, 1, tohum=tohum + 5)

def d_son(yuk): return lambda A: orta_duz(A, yuk * 0.48 + 1, yuk * 0.48 + 1)
@parca(512, 281, son=d_son(281))
def btn_green(): dugme('yesil', 1)
@parca(512, 281, son=d_son(281))
def btn_blue(): dugme('mavi', 2)
@parca(512, 281, son=d_son(281))
def btn_orange(): dugme('turuncu', 3)
@parca(512, 281, son=d_son(281))
def btn_pink(): dugme('pembe', 4)

# ------------------------------------------------------------------ oluk ve dolgular

@parca(512, 338, son=d_son(338))
def track_dark():
    W, H = 1.500, 0.985; dis = lambda x, y: sd_kutu(x, y, W, H, H - 0.001); ic = lambda x, y: sd_kutu(x, y, W - 0.19, H - 0.19, H - 0.191)
    def z(x, y, d): e = ic(x, y); return np.where(e > 0, 0.24 * np.minimum(yuv(d, 0.10) / 0.10, yuv(np.maximum(e, 0), 0.07) / 0.07), -0.22 * ss(0, 0.16, -e))
    yukselti(dis, z, (-W, -H, W, H), 0.011, ahsap('koyu', tohum=5, kabart=0.5), {'aydin': lambda x, y, d: 0.75 * np.exp(-((d - 0.05) / 0.07) ** 2) - 0.42 * ss(0, 0.06, -ic(x, y))}, etek=0.1)

def dolgu(gen, yuk, ton):
    W, H = gen / yuk * 0.985, 0.975; yuz(W, H, H - 0.001, 0, cam(ton, duz=True, isik=0.30), yuk=0.42, taban=0, r=0.46, bombe=0.06)
@parca(512, 274, son=d_son(274), doygun=1.15)
def fill_orange(): dolgu(512, 274, 'bal')
@parca(512, 176, son=d_son(176), doygun=1.12)
def fill_blue(): dolgu(512, 176, 'deniz')

# ------------------------------------------------------------------ kart (parşömen)

def kosebent(sx, sy, cx, cy, mat, pr, boy=1.12, en=0.36):
    """Köşe parçası: oyma ahşap L + pirinç çivi. (cx, cy): dış köşe."""
    def sd(x, y): u, v = -sx * (x - cx), -sy * (y - cy); a = sd_kutu(u - boy / 2, v - en / 2, boy / 2, en / 2, en * 0.46); b = sd_kutu(u - en / 2, v - boy / 2, en / 2, boy / 2, en * 0.46); c = sd_kutu(u - 0.29, v - 0.29, 0.29, 0.29, 0.2); return yum(yum(a, b, 0.12), c, 0.08)
    yukselti(sd, lambda x, y, d: 0.20 + 0.15 * yuv(d, 0.11) / 0.11 - 0.05 * np.exp(-((d - 0.13) / 0.022) ** 2), (min(cx, cx - sx * 1.3), min(cy, cy - sy * 1.3), max(cx, cx - sx * 1.3), max(cy, cy - sy * 1.3)), 0.016, mat, {'aydin': lambda x, y, d: 0.3 * np.exp(-(d / 0.06) ** 2) - 0.5 * np.exp(-((d - 0.13) / 0.025) ** 2)}, etek=0.2)
    civi(cx - sx * 0.27, cy - sy * 0.27, 0.35, 0.115, pr)

@parca(532, 640, birim=10.0, son=lambda A: orta_duz(A, 107, 107, 107, 107, 30, 60))
def card():
    W, H = 3.98, 4.82; R = 10.0
    def kose(x, y): return np.minimum(ss(2.55, 3.05, np.abs(x)), ss(3.40, 3.90, np.abs(y)))
    def sd(x, y, t=0.0): return sd_kutu(x, y, W, H, 0.30) + kose(x, y) * (0.10 * fbm(x * 1.7 + t, y * 1.7, 1.0, 3, 3) + 0.03)
    yn = lambda x, y, d: np.clip(0.62 * np.exp(-d / 0.06) + 0.36 * np.exp(-d / 0.30) + 0.16 * np.exp(-d / 1.0) + kose(x, y) * np.exp(-d / 0.7) * (0.22 + 0.35 * fbm(x, y, 1.6, 8, 3)), 0, 1)
    yukselti(lambda x, y: sd(x, y + 0.075, 4.0) - 0.03, lambda x, y, d: -0.12 + 0.05 * yuv(d, 0.06) / 0.06, (-W, -H - 0.1, W, H), 0.032, parsomen(('#94602e', '#b98a4e', '#cfa468', '#dcb67c', '#e6c690')), {'yanik': yn}, etek=0.05)
    yukselti(sd, lambda x, y, d: 0.10 * yuv(d, 0.09) / 0.09 + 0.05 * np.exp(-d / 0.25), (-W, -H, W, H), 0.026, parsomen(), {'yanik': yn}, etek=0.08)
    ah = ahsap('bal', olcek=1.3, tohum=7); pr = pirinc()
    for sx in (-1, 1):
        for sy in (-1, 1): kosebent(sx, sy, sx * 4.08, sy * 4.92, ah, pr, 1.18, 0.40)
    ym = yaprak_m(); [(o.scale.__setitem__(2, 0.45)) for o in dal(-3.04, 4.62, 0.17, -88, ym, 1.30, 2, tohum=2) + dal(-3.80, 3.84, 0.17, 176, ym, 1.15, 1, tohum=3) + dal(3.04, -4.60, 0.17, 92, ym, 1.30, 2, tohum=4) + dal(3.80, -3.84, 0.17, -4, ym, 1.15, 1, tohum=5)]
    yosun([(3.42, -4.56, 0.36, 1.0), (3.24, -4.64, 0.34, .7), (-3.42, 4.56, 0.36, .9)], yosun_m(), 0.15, 3)

# ------------------------------------------------------------------ yuvarlak düğme

def halka_yolu(r, z, n=64): a = np.linspace(0, 2 * np.pi, n, endpoint=False); return np.stack([r * np.cos(a), r * np.sin(a), np.full(n, z)], -1)
def disk(r, z, mat, hs=0.012, ozn=None, etek=0.1): return yukselti(lambda x, y: sd_cember(x, y, r), z, (-r, -r, r, r), hs, mat, ozn, etek=etek)

def halka_ahsap(R, r, mat, yuk=0.2, oyma=None, hs=0.010):
    """Ahşap halka: damarı çevreyi izler (öznitelik yerine dönel ağ: u = açı)."""
    n, m = 40, 220; t = np.linspace(0, 1, n); a = np.linspace(0, 2 * np.pi, m, endpoint=False); T, A = np.meshgrid(t, a, indexing='ij'); q = r + (R - r) * T; k = np.sqrt(np.maximum(1 - np.abs(2 * T - 1) ** 2.6, 0)); Z = yuk * k
    if oyma: Z = Z - 0.03 * np.exp(-((T - oyma) / 0.07) ** 2)
    return izgara(np.stack([q * np.cos(A), q * np.sin(A), Z], -1)[::-1], mat, {'aydin': (0.30 * np.exp(-((T - 1) / 0.16) ** 2) - 0.5 * np.exp(-(T / 0.10) ** 2) - (0.45 * np.exp(-((T - oyma) / 0.07) ** 2) if oyma else 0))[::-1], 'acos': np.cos(A)[::-1], 'asin': np.sin(A)[::-1], 'yari': q[::-1]}, True, 'halka')

def cevre_ahsap(ton='bal', tohum=0.0, sik=1.0):
    """Halka için ahşap: lifler çevre boyunca (acos, asin, yari öznitelikleri)."""
    c = AHSAP[ton] if isinstance(ton, str) else ton; m, g = new_mat('cevre'); r = g.attr('yari'); cb = g.n.new('ShaderNodeCombineXYZ'); g._in(cb.inputs[0], g.math('MULTIPLY', g.attr('acos'), 0.5)); g._in(cb.inputs[1], g.math('MULTIPLY', g.attr('asin'), 0.5)); g._in(cb.inputs[2], g.math('MULTIPLY_ADD', r, 3.2 * sik, tohum)); q = cb.outputs[0]
    iri = g.noise(q, 2.2, 3); cz = g.rng(g.math('SINE', g.math('MULTIPLY', g.math('ADD', iri, g.math('MULTIPLY', r, 0.7)), 42.0)), -0.2, 1.0); lif = g.noise(q, 11.0, 4, 0.65); f = g.math('ADD', g.math('ADD', g.math('MULTIPLY', iri, 0.55), g.math('MULTIPLY', cz, 0.18)), g.math('MULTIPLY', lif, 0.42)); f = g.math('ADD', f, g.math('MULTIPLY', g.attr('aydin'), 0.5))
    g.out(g.ramp(f, [(0.22, c[0]), (0.44, c[1]), (0.68, c[2]), (0.98, c[3])]), 0.5, g.bump(g.math('ADD', g.math('MULTIPLY', cz, 0.4), g.math('MULTIPLY', lif, 0.7)), 0.35, 0.03)); g.b.inputs['Coat Weight'].default_value = 0.12; g.b.inputs['Coat Roughness'].default_value = 0.35; return m

@parca(496, 512)
def round():
    halka_ahsap(0.955, 0.725, cevre_ahsap('bal', 2.0), 0.20, 0.62); disk(0.955, lambda x, y, d: -0.05, ahsap('koyu'), etek=0.03)
    disk(0.73, lambda x, y, d: 0.02 + 0.05 * ss(0, 0.12, d) - 0.02 * np.exp(-(np.hypot(x, y) / 0.5) ** 2), tas(), ozn={'aydin': lambda x, y, d: -0.35 * np.exp(-(d / 0.07) ** 2)})
    halat(halka_yolu(0.715, 0.10), 0.042, halat_m(), kapali=True, sar=2.6)
    ym = yaprak_m(); dal(0.70, -0.63, 0.22, 62, ym, 0.78, 2, tohum=8); yosun([(-0.60, -0.62, 0.17, 1.0), (-0.69, -0.52, 0.16, .8), (-0.49, -0.70, 0.16, .7)], yosun_m(), 0.085, 4, 70)

# ------------------------------------------------------------------ şeritler (dokuma kumaş)

def serit_desen(c1, c2, a=0.74, b=0.86):
    def f(g, x, y, col):
        s = g.math('ABSOLUTE', g.attr('s')); k = g.math('MULTIPLY', g.rng(s, a - 0.02, a), g.rng(s, b, b + 0.02, 1.0, 0.0)); return g.mix(g.math('MULTIPLY', k, 0.85), col, g.mix(g.attr('aydin2'), c1, c2))
    return f

@parca(512, 186, son=lambda A: orta_duz(A, 512 * .27 + 1, 512 * .27 + 1, yumusak=16))
def ribbon():
    yc, h = 0.2, 0.60; m1 = kumas(('#0d3f7c', '#1f7fbe', '#4fb7dc'), 46, 0.16, serit_desen('#0f5f74', '#a8f0e2')); n = 140
    # ön bant: düz, uçta arkaya yuvarlanır
    X = np.linspace(-2.0, 2.0, 260); S = np.linspace(-1, 1, 40); xx, sg = np.meshgrid(X, S, indexing='ij'); u = np.clip((np.abs(xx) - 1.52) / 0.48, 0, 1); zz = 0.42 - 0.30 * u ** 2.4 + 0.02 * (1 - sg ** 2)
    izgara(np.stack([xx, yc + h * sg + 0.05 * u ** 2, zz], -1), m1, {'s': sg, 'aydin': -0.35 * u ** 2 + 0.10 * np.exp(-((u - 0.25) / 0.2) ** 2) * (u > 0), 'aydin2': np.full(xx.shape, 0.75) - 0.5 * u}).modifiers.new('k', 'SOLIDIFY').thickness = 0.03
    for q in (-1, 1):
        # kıvrım (arkaya dönen koyu parça)
        T = np.linspace(0, 1, 40); tt, sg = np.meshgrid(T, S, indexing='ij'); x = q * (2.0 - 0.52 * tt); dy = -0.30 * ss(0, 1, tt); P3 = np.stack([x, yc + h * sg + 0.05 + dy, 0.12 - 0.10 * tt], -1); izgara(P3 if q < 0 else P3[::-1], m1, {'s': sg if q < 0 else sg[::-1], 'aydin': np.full(tt.shape, -0.62), 'aydin2': np.full(tt.shape, 0.1)})
        # kuyruk: V çentikli uç, hafif dalga
        tt, sg = np.meshgrid(np.linspace(0, 1, 90), S, indexing='ij'); uc = 1.20 - 0.30 * (1 - np.abs(sg)); x = q * (1.48 + uc * tt); P3 = np.stack([x, yc - 0.26 + h * sg + 0.05 * np.sin(tt * 3.4) + 0.02 * tt, -0.02 + 0.10 * np.sin(tt * 5.2 + 0.4)], -1); ya = -0.18 + 0.30 * np.cos(tt * 5.2 + 0.4) * q * -0.5 - 0.35 * np.exp(-((tt - 0.30) / 0.16) ** 2)
        izgara(P3 if q > 0 else P3[::-1], m1, {'s': sg if q > 0 else sg[::-1], 'aydin': ya if q > 0 else ya[::-1], 'aydin2': np.full(tt.shape, 0.55)}).modifiers.new('k', 'SOLIDIFY').thickness = 0.03

@parca(512, 128, son=lambda A: gri(orta_duz(A, 53, 53, yumusak=30)))
def gk_ribbon():
    n = 0.47; m = kumas(('#b4b4b4', '#e2e2e2', '#ffffff'), 32, 0.14, lambda g, x, y, col: g.mix(g.math('MULTIPLY', g.math('MULTIPLY', g.rng(g.math('ABSOLUTE', y), 0.68, 0.71), g.rng(g.math('ABSOLUTE', y), 0.80, 0.83, 1.0, 0.0)), 0.55), col, '#9a9a9a'))
    dis = lambda x, y: sd_cokgen(x, y, [(-3.98, -0.965), (3.98, -0.965), (3.98 - n, 0), (3.98, 0.965), (-3.98, 0.965), (-3.98 + n, 0)])
    yukselti(dis, lambda x, y, d: 0.12 * yuv(d, 0.12) / 0.12 + 0.07 * (1 - y ** 2) + 0.05 * np.cos(np.clip((np.abs(x) - 3.0) / 0.9, 0, 1) * 3.1), (-4, -1, 4, 1), 0.018, m, {'aydin': lambda x, y, d: 0.18 * np.exp(-(d / 0.05) ** 2) + 0.10 * y}, etek=0.1)

# ------------------------------------------------------------------ tahta, çarpı, yıldız

@parca(512, 217, son=d_son(217))
def plank():
    W, H = 2.30, 0.95; ton = ('#6d4a2d', '#a97c4e', '#d0a673', '#ecd2a4')
    def sd(x, y): u = ss(1.42, 1.9, np.abs(x)); return sd_kutu(x, y, W, H, 0.16) + u * (0.13 * np.maximum(fbm(y * 2.3 + np.sign(x) * 5, x * 0.6, 1.0, 5, 3), -0.15) + 0.05) * (np.abs(x) > 1.2)
    yukselti(sd, lambda x, y, d: 0.20 * yuv(d, 0.13) / 0.13 - 0.05 * np.exp(-((y - 0.36) / 0.025) ** 2) * ss(1.25, 1.7, np.abs(x)) * (x < 0) - 0.05 * np.exp(-((y + 0.30) / 0.022) ** 2) * ss(1.3, 1.7, x), (-2.4, -1, 2.4, 1), 0.011, ahsap(ton, budak=((-1.72, 0.02, 0.17), (1.76, 0.34, 0.12)), olcek=0.9, kabart=0.7, tohum=9), {'aydin': lambda x, y, d: 0.42 * np.exp(-(d / 0.06) ** 2) - 0.6 * np.exp(-((y - 0.36) / 0.03) ** 2) * ss(1.25, 1.7, np.abs(x)) * (x < 0) - 0.6 * np.exp(-((y + 0.30) / 0.03) ** 2) * ss(1.3, 1.7, x)}, etek=0.12)
    pr = pirinc()
    for x, y in ((-2.03, 0.66), (2.03, 0.66), (-2.03, -0.66), (2.03, -0.66)): civi(x, y, 0.2, 0.075, pr)
    yosun([(1.72, -0.80, 0.18, 1.0), (1.55, -0.86, 0.17, .8), (1.88, -0.84, 0.17, .7)], yosun_m(), 0.11, 6)

def _dondur(x, y, a): c, s = math.cos(a), math.sin(a); return x * c + y * s, -x * s + y * c

@parca(475, 512)
def close():
    def sd(x, y): a = sd_kutu(*_dondur(x, y, math.radians(47)), 1.13, 0.285, 0.20); b = sd_kutu(*_dondur(x, y, math.radians(-47)), 1.13, 0.285, 0.20); return yum(a, b, 0.10)
    yukselti(sd, lambda x, y, d: 0.22 * yuv(d, 0.16) / 0.16 - 0.045 * np.exp(-((d - 0.155) / 0.02) ** 2), (-0.95, -1, 0.95, 1), 0.011, ahsap('krem', olcek=0.9, tohum=3, damar=0.6), {'aydin': lambda x, y, d: 0.30 * np.exp(-(d / 0.05) ** 2) - 0.62 * np.exp(-((d - 0.155) / 0.025) ** 2)}, etek=0.12)

@parca(512, 491)
def star_big():
    yol = yildiz_yolu(1.04, 0.56, 0.24); y0 = -0.075; sd = lambda x, y: sd_cokgen(x, y - y0, yol)
    yukselti(sd, lambda x, y, d: 0.18 * yuv(d, 0.10) / 0.10 + 0.40 * np.clip(d - 0.16, 0, 1) ** 0.9 - 0.05 * np.exp(-((d - 0.14) / 0.022) ** 2), (-1.04, -1, 1.04, 1), 0.010, ahsap('altin', olcek=0.9, tohum=2, damar=0.7, cila=0.35, puruz=0.45), {'aydin': lambda x, y, d: 0.25 * np.exp(-(d / 0.05) ** 2) - 0.6 * np.exp(-((d - 0.14) / 0.026) ** 2) + 0.35 * np.clip(d - 0.16, 0, 1)}, etek=0.15)

# ------------------------------------------------------------------ gösterge takımı (GoldKit yerine)

def cerceve_kapsul(W, H, r, ah=0.15, pr=0.065, hs=0.010, ton='acik'):
    dis = lambda x, y: sd_kutu(x, y, W, H, r)
    yukselti(dis, lambda x, y, d: np.where(d < ah, 0.13 * np.minimum(yuv(d, 0.07) / 0.07, yuv(np.maximum(ah + 0.01 - d, 0), 0.05) / 0.05), 0.0), (-W, -H, W, H), hs, ahsap(ton, tohum=4, olcek=1.2), {'aydin': lambda x, y, d: 0.25 * np.exp(-(d / 0.04) ** 2) - 0.7 * np.exp(-((d - ah) / 0.02) ** 2)}, etek=0.08)
    i0 = ah + 0.004; yukselti(lambda x, y: sd_kutu(x, y, W - i0, H - i0, max(r - i0, 0.02)), lambda x, y, d: np.where(d < pr, 0.02 + 0.075 * np.sqrt(np.maximum(1 - (2 * d / pr - 1) ** 2, 0)), 0.02), (-W, -H, W, H), hs, pirinc(), etek=0.03)
    i1 = i0 + pr - 0.004; yukselti(lambda x, y: sd_kutu(x, y, W - i1, H - i1, max(r - i1, 0.02)), lambda x, y, d: 0.028 + 0.012 * ss(0, 0.2, d), (-W, -H, W, H), hs, tas(), {'aydin': lambda x, y, d: -0.4 * np.exp(-(d / 0.05) ** 2)}, etek=0.0)

@parca(384, 192, son=lambda A: orta_duz(A, 95, 95))
def gk_capsule(): cerceve_kapsul(1.985, 0.985, 0.984)

@parca(256, 256)
def gk_disc():
    halka_ahsap(0.985, 0.835, cevre_ahsap('acik', 1.0, 1.3), 0.13); pr = pirinc(); boru(halka_yolu(0.832, 0.05), 0.036, pr, n=160, kapali=True); disk(0.84, lambda x, y, d: 0.03, tas(), ozn={'aydin': lambda x, y, d: -0.4 * np.exp(-(d / 0.06) ** 2)}); disk(0.97, lambda x, y, d: -0.03, ahsap('koyu'), etek=0.02)

@parca(192, 192)
def gk_gem():
    q = math.radians(45); f = lambda s, r: (lambda x, y: sd_kutu(*_dondur(x, y, q), s, s, r))
    yukselti(f(0.735, 0.24), lambda x, y, d: 0.14 * np.minimum(yuv(d, 0.09) / 0.09, 1), (-1, -1, 1, 1), 0.012, ahsap('krem', tohum=6, damar=0.4), {'aydin': lambda x, y, d: 0.30 * np.exp(-(d / 0.05) ** 2) - 0.8 * np.exp(-((d - 0.13) / 0.03) ** 2)}, etek=0.1)
    yukselti(f(0.61, 0.17), lambda x, y, d: 0.10 + 0.20 * yuv(d, 0.24) / 0.24, (-1, -1, 1, 1), 0.012, cam('kirmizi', isik=0.28, duz=True))

# ------------------------------------------------------------------ eylem tuşu tabanı: kütük kesiti

@parca(512, 512)
def act_base():
    n = 420; a = np.linspace(0, 2 * np.pi, n, endpoint=False); dl = 1 + 0.018 * np.sin(3 * a + 0.6) + 0.012 * np.sin(5 * a + 2)
    # kabuk halkası: oluklu, düzensiz
    t = np.linspace(0, 1, 44); T, A = np.meshgrid(t, a, indexing='ij'); ol = np.clip(1 - np.abs(fbm(np.cos(A) * 7.5 + 0.5 * T, np.sin(A) * 7.5, 1.0, 4, 4)) / 0.20, 0, 1); k = np.sqrt(np.maximum(1 - np.abs(2 * T - 1) ** 2.4, 0)); r = (0.755 + 0.205 * T) * dl[None] - 0.028 * ol * ss(0.3, 1, T) + 0.022 * fbm(np.cos(A) * 4, np.sin(A) * 4, 1.0, 12, 3) * T; Z = 0.20 * k * (1 - 0.35 * ol) + 0.02 * fbm(np.cos(A) * 9, np.sin(A) * 9 + T * 6, 1.0, 9, 3)
    izgara(np.stack([r * np.cos(A), r * np.sin(A), Z], -1)[::-1], kabuk(), {'oluk': (np.clip(1 - ol, 0, 1) * 0.8 + 0.2 * k)[::-1]}, True)
    sd = lambda x, y: np.hypot(x, y) / np.interp(np.arctan2(y, x) % (2 * np.pi), np.r_[a, 2 * np.pi], np.r_[dl, dl[0]]) - 0.775
    yukselti(sd, lambda x, y, d: 0.13 + 0.035 * yuv(d, 0.05) / 0.05, (-.82, -.82, .82, .82), 0.0085, kesit(('#9a642f', '#d3a05f', '#ecc98d', '#f9e4b8'), (0.05, 0.03), 10.0, 2.0, koyu=0.55), {'aydin': lambda x, y, d: -0.45 * np.exp(-(d / 0.045) ** 2)}, etek=0.1)
    halat(halka_yolu(0.765, 0.215), 0.043, halat_m(), kapali=True, sar=2.6)
    ym = yaprak_m(); yosun([(-0.62, -0.56, 0.22, 1.25), (-0.74, -0.42, 0.2, 1.0), (-0.48, -0.70, 0.2, 1.1), (-0.80, -0.27, 0.18, .7), (-0.33, -0.80, 0.18, .75)], yosun_m(), 0.105, 7, 110)
    yaprak(0.50, 0.155, ym, (-0.60, -0.58, 0.34), (14, 8, 52), kiv=0.25); yaprak(0.42, 0.135, ym, (-0.58, -0.60, 0.36), (12, -8, 118), kiv=0.25)

# ------------------------------------------------------------------ konuşma kutusu, ad etiketi

def bambu(p, q, r, mat, bogum=()):
    """Bambu/ince dal: p → q, boğumlar t değerlerinde."""
    return boru([p, tuple((np.array(p) + np.array(q)) / 2), q], lambda t: r * (1 + sum(0.20 * math.exp(-((t - b) / 0.010) ** 2) for b in bogum)), mat, n=260, na=24, egri=False)

@parca(512, 256, son=lambda A: orta_duz(A, 65, 65, 65, 65, 14, 40))
def gk_parchment():
    W, H = 1.85, 0.85; kose = lambda x, y: np.minimum(ss(1.52, 1.7, np.abs(x)), ss(0.52, 0.7, np.abs(y))); r = 0.052; ton = ('#7d5a22', '#b98d3e', '#dcb863', '#f3dc98')
    yukselti(lambda x, y: sd_kutu(x, y, W, H, 0.10) + kose(x, y) * 0.02 * fbm(x * 5, y * 5, 1.0, 2, 3), lambda x, y, d: 0.02 * yuv(d, 0.03) / 0.03 + 0.03 * np.exp(-d / 0.05), (-W, -H, W, H), 0.0085, parsomen(lif=0.8), {'yanik': lambda x, y, d: np.clip(0.34 * np.exp(-d / 0.10) + 0.14 * np.exp(-d / 0.28), 0, 1)}, etek=0.05)
    bh, bv = ahsap(ton, 'x', 1.6, damar=0.5, tohum=1, cila=0.3), ahsap(ton, 'y', 1.6, damar=0.5, tohum=2, cila=0.3); ip = halat_m()
    for s in (-1, 1): bambu((-1.96, s * (H - 0.01), 0.10), (1.96, s * (H - 0.01), 0.10), r, bh, (0.045, 0.955)); bambu((s * (W - 0.01), -0.965, 0.15), (s * (W - 0.01), 0.965, 0.15), r, bv, (0.10, 0.90))
    for sx in (-1, 1):
        for sy in (-1, 1):       # köşe bağı: çapraz sarım + küçük düğüm ve sarkan uç
            cx, cy = sx * (W - 0.01), sy * (H - 0.01)
            for a, zf in ((45, 0.0), (-45, 0.03)):
                e = np.array([math.cos(math.radians(a)), math.sin(math.radians(a)), 0]); n = np.array([-e[1], e[0], 0])
                for o in (-0.05, 0.0, 0.05): t = np.linspace(-1, 1, 24); halat(np.array([cx, cy, 0.0]) + e * (t * (0.135 - abs(o) * 0.5))[:, None] + n * o + np.array([0, 0, 1]) * (0.235 + zf * 1.6 - 0.15 * t ** 4)[:, None], 0.030, ip, egri=False)

@parca(320, 96, son=lambda A: orta_duz(A, 49, 49, yumusak=14))
def gk_nameplate():
    W, H = 3.27, 0.94; sd = lambda x, y: sd_kutu(x, y, W, H, 0.42)
    yukselti(sd, lambda x, y, d: 0.24 * yuv(d, 0.16) / 0.16 - 0.07 * np.exp(-((d - 0.215) / 0.035) ** 2) - 0.05 * ss(0.25, 0.34, d), (-W, -H, W, H), 0.02, ahsap('koyu', budak=((-2.75, -0.5, 0.05),), olcek=0.8, kabart=0.4, tohum=8), {'aydin': lambda x, y, d: 0.62 * np.exp(-((d - 0.06) / 0.09) ** 2) - 0.5 * np.exp(-((d - 0.215) / 0.045) ** 2) + 0.06}, etek=0.15)
    pr = pirinc()
    for s in (-1, 1): civi(s * 2.70, 0, 0.2, 0.20, pr)

# ------------------------------------------------------------------ köşe yaprakları

def dilimli(L, W, mat, yer, don, kesik=6, der=0.42, acik=0.22, kiv=0.45, kat=0.16, tip='monstera', nu=230, nv=121):
    """Dilimli yaprak (monstera: derin yarıklar + kalp dip · muz: uzun, ince yırtıklar)."""
    t = np.linspace(0, 1, nu); s = np.linspace(-1, 1, nv); T, S = np.meshgrid(t, s, indexing='ij'); aS = np.abs(S)
    if tip == 'monstera': w = W * np.sin(np.pi * np.clip(T * 0.97 + 0.03, 0, 1) ** 0.62) ** 0.62; geri = -0.20 * L * aS ** 1.5 * (1 - T) ** 1.5
    else: w = W * np.sin(np.pi * np.clip(T, 0, 1) ** 0.72) ** 0.5; geri = 0.05 * L * aS * (1 - T)
    f = (T - aS * (0.26 if tip == 'monstera' else 0.10)) * kesik + np.where(S > 0, 0.0, 0.37); u = np.mod(f, 1); yar = (aS > der + 0.10 * np.sin(np.floor(f) * 2.3)) & (np.abs(u - 0.5) < acik * 0.5 * ss(der - 0.05, 1.0, aS) ** 0.6) & (f > 0.6) & (T < 0.93)
    if tip == 'muz': yar &= (np.sin(np.floor(f) * 5.1 + np.sign(S)) > -0.15)
    dil = (np.abs(u - 0.5) * 2) ** 2; X = S * w; Y = L * (T - 0.10 * kiv * T ** 2) + geri; Z = -kiv * L * T ** 2 * 0.8 + kat * w * aS - 0.05 * L * (1 - dil) * aS ** 1.5 * (0.5 if tip == 'muz' else 1) - 0.12 * w * aS ** 3
    I = np.arange(nu * nv).reshape(nu, nv); ok = ~(yar[:-1, :-1] | yar[1:, :-1] | yar[:-1, 1:] | yar[1:, 1:]); F = np.stack([I[:-1, :-1][ok], I[:-1, 1:][ok], I[1:, 1:][ok], I[1:, :-1][ok]], -1)
    o = ag('dilimli', np.stack([X, Y, Z], -1).reshape(-1, 3), F, mat, {'t': T, 's': S, 'yan': f}); md = o.modifiers.new('k', 'SOLIDIFY'); md.thickness = 0.008 * L; o.location = yer; o.rotation_euler = [math.radians(q) for q in don]; return o

def dilim_m(c, dam='#c9e58a'):
    """Dilimli yaprak malzemesi: orta damar + her dilimin ortasından yan damar."""
    m, g = new_mat('dilim'); t = g.attr('t'); s = g.math('ABSOLUTE', g.attr('s')); u = g.math('ABSOLUTE', g.math('SUBTRACT', g.math('FRACT', g.math('ADD', g.attr('yan'), 0.5)), 0.5)); d = g.math('MAXIMUM', g.rng(s, 0.02, 0.055, 1.0, 0.0), g.math('MULTIPLY', g.rng(u, 0.015, 0.06, 0.55, 0.0), g.rng(s, 0.7, 0.98, 1.0, 0.0)))
    n = g.noise(g.obj(), 3.5, 3); col = g.ramp(g.math('ADD', g.math('MULTIPLY', t, 0.45), g.math('ADD', g.math('MULTIPLY', s, 0.22), g.math('MULTIPLY', n, 0.4))), [(0.15, c[0]), (0.5, c[1]), (0.9, c[2])]); g.out(g.mix(g.math('MULTIPLY', d, 0.7), col, dam), 0.36, g.bump(g.math('SUBTRACT', g.rng(u, 0.0, 0.5), d), 0.25, 0.02)); b = g.b.inputs; b['Coat Weight'].default_value = 0.25; b['Coat Roughness'].default_value = 0.25; b['Subsurface Weight'].default_value = 0.2; b['Subsurface Scale'].default_value = 0.06; return m

def egrelti(kok, uc, mat, en=0.26, n=22, egim=0.2, z=0.2):
    """Eğrelti yaprağı: kavisli sap + karşılıklı yaprakçıklar."""
    a, b = np.array(kok, float), np.array(uc, float); d = b - a; yan = np.array([-d[1], d[0]]); t = np.linspace(0, 1, 60); c = a + d * t[:, None] + yan * (egim * 4 * t * (1 - t))[:, None]; boru(np.c_[c, z + 0.05 * np.sin(t * 3)][::6], lambda q: 0.014 * (1.1 - q), mat, n=50, na=8, ozn=None)
    for i in range(2, n):
        q = i / n; p = np.array([np.interp(q, t, c[:, 0]), np.interp(q, t, c[:, 1])]); e = np.array([np.interp(min(q + .02, 1), t, c[:, 0]), np.interp(min(q + .02, 1), t, c[:, 1])]) - p; ac = math.degrees(math.atan2(-e[0], e[1])); L = en * math.sin(math.pi * min(q * 0.92 + 0.10, 1)) ** 0.8 + 0.03
        for s in (-1, 1): yaprak(L, L * 0.17 + 0.012, mat, (p[0], p[1], z + 0.05 * math.sin(q * 3)), (8, 0, ac + s * 66), kiv=0.25, nu=14, nv=7)

def cicek(x, y, z, r, c, mer='#f7c531', don=(0, 0, 0), n=5):
    """Beş yapraklı tropik çiçek (plumeria/amber çiçeği)."""
    m, g = new_mat('cicek'); g.out(g.ramp(g.attr('t'), [(0.05, mer), (0.32, c[0]), (0.95, c[1])]), 0.5); g.b.inputs['Subsurface Weight'].default_value = 0.35; g.b.inputs['Subsurface Scale'].default_value = 0.06; ob = []
    for i in range(n):
        t = np.linspace(0, 1, 26); s = np.linspace(-1, 1, 15); T, S = np.meshgrid(t, s, indexing='ij'); w = r * 0.46 * np.sin(np.pi * np.clip(T, 0, 1) ** 1.35 * 0.93) ** 0.7; Pp = np.stack([S * w + 0.10 * r * T ** 2, r * T, 0.32 * r * np.sin(T * 2.2) * 0.8 + 0.10 * r * S * T], -1); o = izgara(Pp, m, {'t': T}); o.rotation_euler = (0, 0, 2 * math.pi * i / n); ob.append(o)
    ob.append(kure((0, 0, 0.10 * r), 0.11 * r, duz(mer, 0.5))); return grup(ob, don, (x, y, z))

@parca(512, 512)
def leaf_corner():
    koyu = dilim_m(('#0f4a26', '#1f7a35', '#4caa45')); orta = dilim_m(('#1d6428', '#3f9a37', '#86c94a')); acik = dilim_m(('#3a7f22', '#74b834', '#c0e060'), '#eaf6b0'); eg = yaprak_m(('#1c5a24', '#3f9440', '#93cf5a')); muz = dilim_m(('#2a7a2a', '#5bb03a', '#a8d850'), '#e6f3a8')
    dilimli(1.62, 0.25, muz, (-0.96, -0.86, -0.55), (14, 10, -9), 12, 0.30, 0.13, 0.30, 0.30, 'muz'); dilimli(1.68, 0.25, muz, (-0.88, -0.98, -0.50), (14, -10, -81), 12, 0.30, 0.13, 0.30, 0.30, 'muz')
    dilimli(1.62, 0.25, koyu, (-0.98, -1.0, -0.42), (12, 6, -45), 12, 0.32, 0.12, 0.34, 0.30, 'muz')
    egrelti((-1.02, -0.90), (-0.42, 0.52), eg, 0.27, 24, -0.12, -0.05); egrelti((-0.92, -1.02), (0.62, -0.42), eg, 0.27, 24, 0.12, -0.05)
    dilimli(0.92, 0.42, orta, (-1.0, -0.46, 0.10), (20, 14, -12), 6, 0.40, 0.30, 0.40, 0.14); dilimli(0.92, 0.42, koyu, (-0.40, -1.02, 0.12), (20, -12, -72), 6, 0.40, 0.30, 0.40, 0.14)
    dilimli(0.98, 0.46, acik, (-0.80, -0.82, 0.34), (16, 4, -42), 6, 0.40, 0.30, 0.42, 0.14)
    dilimli(0.62, 0.30, orta, (-1.02, -0.78, 0.55), (18, 16, 8), 5, 0.42, 0.28, 0.4, 0.14); dilimli(0.62, 0.30, acik, (-0.72, -1.06, 0.55), (18, -10, -96), 5, 0.42, 0.28, 0.4, 0.14)
    cicek(-0.66, -0.62, 0.72, 0.185, ('#ff9e8a', '#f4566a'), don=(-14, 12, 10)); cicek(-0.86, -0.42, 0.70, 0.135, ('#fff2cf', '#ffffff'), don=(-10, 16, 40)); cicek(-0.40, -0.84, 0.70, 0.130, ('#fff2cf', '#ffffff'), don=(-16, 8, 0))

if __name__ == '__main__':
    ar = sys.argv[1:]; kur = '--kur' in ar; ad = [a for a in ar if not a.startswith('--')] or list(P)
    for a in ad:
        f, gen, yuk, birim, ek = P[a]; sahne(gen, yuk, birim); f(); A = cek(a, gen, yuk, **ek); kb = yaz(A, os.path.join(CIK, a + '.png'), 250); log('   ', a, gen, 'x', yuk, '%.0f KB' % kb)
        if kur: yaz(A, os.path.join(HEDEF, a + '.png'), 250)
