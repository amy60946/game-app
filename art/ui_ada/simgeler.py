# Ada Atölyesi — simgeler (Resources/Icons, 256 × 256). Kullanım: <bpy python> art/ui_ada/simgeler.py [ad …] [--kur]
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from takim import *
from parcalar import halka_yolu, halka_ahsap, cevre_ahsap, disk, _dondur, bambu, cicek

CIK = os.path.join(TMP, 'cikti', 'Icons'); HEDEF = os.path.join(RES, 'Icons'); S = {}
def simge(f): S[f.__name__] = f; return f

def bak(x=18, y=-25, z=0, objs=None, yer=(0, 0, 0)):
    """Dörtte üç bakış: önce kendi ekseninde döner (y), sonra öne eğilir (x)."""
    e = grup(objs, (0, 0, 0), yer); e.rotation_mode = 'YXZ'; e.rotation_euler = [math.radians(q) for q in (x, y, z)]; return e

def tas_(ob, dx=0, dy=0, dz=0, z=0, olc=1.0):
    e = grup(ob, (0, 0, z), (dx, dy, dz), olc); return e

def kakma(sd, ton='yesil', pay=0.105, kut=(-1, -1, 1, 1), ahs='bal', isik=0.30, yuk=0.17, hs=0.0115, tohum=1, r=0.22):
    """Takımın ortak dili: oyma ahşap yuva içine kakılmış deniz camı."""
    yukselti(sd, lambda x, y, d: 0.13 * np.minimum(yuv(d, 0.055) / 0.055, yuv(np.maximum(pay + 0.012 - d, 0), 0.03) / 0.03 + 0.15), kut, hs, ahsap(ahs, tohum=tohum, olcek=1.1), {'aydin': lambda x, y, d: 0.28 * np.exp(-(d / 0.04) ** 2) - 0.75 * np.exp(-((d - pay) / 0.022) ** 2)}, etek=0.22)
    yukselti(lambda x, y: sd(x, y) + pay, lambda x, y, d: 0.03 + yuk * yuv(d, r) / r, kut, hs, cam(ton, isik=isik, olcek=1.2, tohum=tohum), {'ic': lambda x, y, d: np.clip(d / 0.3, 0, 1)})

def ok_sd(aci=0.0, dx=0.0, dy=0.0, **k):
    y = ok_yolu(**k); a = math.radians(aci); y = np.stack([y[:, 0] * math.cos(a) - y[:, 1] * math.sin(a) + dx, y[:, 0] * math.sin(a) + y[:, 1] * math.cos(a) + dy], -1); return lambda p, q: sd_cokgen(p, q, y)

def kabarcik(x, y, z, r): return kure((x, y, z), r, cam('deniz', isik=0.45, olcek=0.6, tohum=x * 3))
def damla(x, y, z, r, ton='mavi', don=0):
    o = donel(prof_yumusat([(0.001, 1.75 * r), (0.16 * r, 1.35 * r), (0.62 * r, 0.62 * r), (0.98 * r, 0.0), (0.90 * r, -0.55 * r), (0.45 * r, -0.95 * r), (0.001, -1.05 * r)], r * 0.5, 7), cam(ton, isik=0.35), 48); o.location = (x, y, z); o.rotation_euler = (0, 0, math.radians(don)); return o

# ================================================================== eylem

@simge
def act_jump():
    kakma(ok_sd(0, 0, 0.24, gen=0.66, boy=1.42, bas=0.74, sap=0.28, r=0.09), 'yesil', kut=(-.8, -.6, .8, 1.05)); ym = yaprak_m()
    # dipten iki yana yay gibi açılan yapraklar + kıvrık filizler
    fz = yaprak_m(('#3f8a2c', '#6fb83c', '#a5d44f')); boru([(0, -0.52, -0.06), (0, -0.92, 0.02)], 0.075, fz, n=20)
    for s in (-1, 1):
        yaprak(1.02, 0.27, ym, (0.0, -0.90, 0.02), (18, 0, -s * 60), kiv=0.16, kat=0.25); t = np.linspace(0, 1, 40); a = -1.9 + t * 5.4; q = 0.24 * (1 - 0.78 * t)
        boru([(0, -0.88, -0.05), (s * 0.34, -0.96, -0.05)] + [(s * (0.72 + q[i] * math.cos(a[i])), -0.70 + q[i] * math.sin(a[i]), -0.05) for i in range(0, 40, 3)], lambda u: 0.048 * (1.0 - 0.40 * u), fz, n=90)
    bak(8, -10)

@simge
def act_play():
    y = yumusat([(-0.62, -0.84), (0.88, 0.0), (-0.62, 0.84)], [0.24, 0.26, 0.24], 9); kakma(lambda a, b: sd_cokgen(a, b, y), 'yesil', pay=0.12, r=0.30, yuk=0.24)
    ym = yaprak_m(); dal(-0.52, -0.70, 0.18, 118, ym, 1.05, 2, tohum=3); bak(8, -12)

@simge
def act_enter():
    halka_ahsap(1.0, 0.76, cevre_ahsap('bal', 3.0), 0.30, 0.55); disk(0.88, lambda x, y, d: -0.02, ahsap('koyu'))
    ol = lambda x: np.min(np.abs(x[..., None] - np.array([-0.46, -0.155, 0.155, 0.46])), -1)
    disk(0.775, lambda x, y, d: 0.06 + 0.05 * np.clip(ol(x) / 0.03, 0, 1) ** 0.5, ahsap('kiremit', 'y', 1.2, budak=((0.30, 0.0, 0.05),), tohum=2), 0.010, {'aydin': lambda x, y, d: 0.22 - 0.9 * np.exp(-(ol(x) / 0.018) ** 2) - 0.7 * np.exp(-(d / 0.05) ** 2)})
    mt = metal('#6f6a66', 0.42, '#3a3633'); pr = pirinc()
    for y in (0.36, -0.36): levha(yumusat([(-0.72, y - .055), (-0.02, y - .035), (0.05, y), (-0.02, y + .035), (-0.72, y + .055)], 0.03), 0.07, mt, 0.02, yer=(0, 0, 0.13)); [civi(x, y, 0.165, 0.03, pr) for x in (-0.55, -0.28)]
    donel([(0.001, 0.17), (0.075, 0.15), (0.10, 0.10), (0.075, 0.05), (0.05, 0.03), (0.05, 0), (0.13, 0), (0.13, -0.03)], pr, 40, 'z').location = (0.46, -0.04, 0.12)
    ym = yaprak_m(); A = np.radians(np.linspace(196, 62, 13)); boru([(0.90 * math.cos(a), 0.90 * math.sin(a), 0.30 + 0.04 * math.sin(i * 2)) for i, a in enumerate(A)], 0.022, ahsap('yesil'), n=90)
    for i, a in enumerate(A): s = 1 if i % 2 else -1; yaprak(0.30 - 0.05 * (i % 3), 0.105, ym, (0.90 * math.cos(a), 0.90 * math.sin(a), 0.33), (14, 0, math.degrees(a) - 90 + s * 62), kiv=0.3)
    cicek(0.92 * math.cos(A[3]), 0.92 * math.sin(A[3]), 0.42, 0.13, ('#fff2cf', '#ffffff')); cicek(0.92 * math.cos(A[9]), 0.92 * math.sin(A[9]), 0.42, 0.115, ('#ff9e8a', '#f4566a')); bak(8, -12)

@simge
def act_walk():
    d = deri(('#6b2c12', '#b2582a', '#dd8a48')); y = catmull([(-0.62, -0.42), (-0.64, 0.10), (-0.60, 0.62), (-0.30, 0.68), (0.02, 0.62), (0.03, 0.20), (0.22, 0.02), (0.60, -0.04), (0.86, -0.20), (0.88, -0.42), (0.40, -0.46), (-0.2, -0.46)], 90, True)
    levha(y, 0.42, d, 0.12, vok=0.028, kubbe=0.16, kub_r=0.34, arka=True); taban = catmull([(-0.66, -0.62), (-0.68, -0.44), (0.1, -0.41), (0.90, -0.41), (0.96, -0.54), (0.84, -0.66), (0.10, -0.62), (-0.02, -0.66), (-0.40, -0.68)], 90, True); levha(taban, 0.66, ahsap('acik', olcek=1.3), 0.05)
    k = kumas(('#b98d52', '#ecd5a6', '#fff3d6'), 18); kutu(0.80, 0.24, 0.66, k, 0.11, (-0.29, 0.66, 0), (0, 0, -3)); ip = halat_m(('#8d6a3a', '#e0c48c', '#f7e6bd', '#fff6df'))
    for i in range(3): u = i / 2; x, yy = 0.10 + 0.20 * u, 0.24 - 0.22 * u; boru([(x - 0.20, yy - 0.12, 0.33), (x - 0.02, yy + 0.02, 0.33), (x + 0.05, yy + 0.08, 0.12)], 0.030, ip, n=24)
    yaprak(0.34, 0.12, yaprak_m(), (-0.34, 0.02, 0.40), (10, 0, -38), kiv=0.2); yaprak(0.28, 0.10, yaprak_m(), (-0.34, 0.02, 0.41), (10, 0, 46), kiv=0.2); bak(12, -24, 4)

def dalga(yol, r, ton='deniz', isik=0.35): return boru(yol, r, cam(ton, isik=isik, olcek=0.8), n=140, na=36)

@simge
def act_dive():
    kakma(ok_sd(180, 0.0, -0.16, gen=0.60, boy=1.50, bas=0.70, sap=0.25, r=0.09), 'mavi', tohum=2, isik=0.36)
    kp = duz('#f4fbff', 0.6, sss=0.3); x = np.linspace(-0.98, 0.98, 15)
    dalga([(a, 0.40 + 0.09 * math.sin(a * 7.2), 0.14) for a in x], 0.105); dalga([(a, 0.60 + 0.08 * math.sin(a * 7.2 + 1.4), 0.02) for a in x], 0.085, 'turkuaz')
    for i, (a, b, c, r) in enumerate([(-0.33, 0.62, 0.22, .12), (-0.18, 0.72, 0.22, .10), (0.02, 0.66, 0.26, .13), (0.22, 0.72, 0.22, .11), (0.37, 0.61, 0.20, .10)]): kure((a, b, c), r, kp, girinti=0.05, tohum=i)
    [damla(a, b, 0.1, r, 'deniz', k) for a, b, r, k in ((-0.42, 0.90, .06, 25), (0.40, 0.92, .065, -25), (0.0, 0.98, .05, 0))]
    kabarcik(-0.62, -0.10, 0.1, 0.12); kabarcik(-0.50, -0.48, 0.1, 0.075); kabarcik(0.64, -0.22, 0.1, 0.10); kabarcik(0.54, -0.60, 0.1, 0.065); bak(8, -8)

def yay_ok(cx, cy, R, a0, a1, r, mat, z=0.1, bas=0.30):
    """Yay biçimli ok (derece); ucu a1'de."""
    A = np.radians(np.linspace(a0, a1, 24)); boru([(cx + R * math.cos(a), cy + R * math.sin(a), z) for a in A], r, mat, n=90); a = A[-1]; y = 1 if a1 > a0 else -1; t = np.array([-math.sin(a), math.cos(a)]) * y; p = np.array([cx + R * math.cos(a), cy + R * math.sin(a)]); n = np.array([-t[1], t[0]])
    levha(yumusat([p - n * bas, p + t * bas * 1.35, p + n * bas], 0.05), r * 2.1, mat, r * 0.55, vok=0.022, yer=(0, 0, z))

@simge
def act_swim():
    x = np.linspace(-1.0, 1.0, 17); kp = duz('#f4fbff', 0.6, sss=0.3)
    for j, (y, r, t, f) in enumerate(((-0.72, 0.145, 'mavi', 0.0), (-0.42, 0.135, 'deniz', 1.3), (-0.14, 0.115, 'turkuaz', 2.6))): dalga([(a, y + 0.10 * math.sin(a * 6.6 + f), -0.12 * j) for a in x], r, t)
    # kulaç: kol yayı (yeşil cam ok) ve sudan çıkan köpük
    g = cam('yesil', isik=0.34); yay_ok(-0.05, 0.02, 0.62, 168, 40, 0.115, g, 0.14, 0.33)
    for i, (a, b, r) in enumerate(((-0.72, 0.02, .12), (-0.60, 0.13, .09), (-0.84, 0.12, .08), (0.62, 0.02, .10), (0.74, 0.08, .08))): kure((a, b, 0.10), r, kp, girinti=0.05, tohum=i)
    damla(0.86, 0.36, 0, 0.065, 'deniz', -20); damla(-0.90, 0.42, 0, 0.06, 'deniz', 20); bak(6, -8)

def serit_kumas(c1, c2, n, oz='u', **k): return kumas(c1, desen=lambda g, x, y, col: g.mix(g.math('GREATER_THAN', g.math('SINE', g.math('MULTIPLY', g.attr(oz), n * 2 * math.pi)), 0.0), col, g.mix(0.35, c2, col, 'MULTIPLY')), **k)

@simge
def act_glide():
    # delta kanat: ahşap kirişlere gerilmiş üç renk kumaş, arka kenarı taraklı
    m = kumas(('#b8451a', '#ee7a2c', '#ffae52'), 60, 0.12, lambda g, x, y, col: g.mix(g.rng(g.attr('u'), 0.335, 0.345), g.mix(g.rng(g.attr('u'), 0.045, 0.055), '#fff1cf', col), g.mix(g.rng(g.attr('u'), 0.655, 0.665), '#fff1cf', '#1f9e9a')), puruz=0.7)
    N, K = np.array([0, 0.80]), np.array([0, -0.06]); ah = ahsap('bal', olcek=1.4); U, W = np.linspace(0, 1, 121), np.linspace(0, 1, 50); u, v = np.meshgrid(U, W, indexing='ij'); on = lambda q: 0.13 * np.sin(np.pi * q)
    for s in (-1, 1):
        T_ = np.array([s * 1.02, -0.22]); Lx, Ly = T_[0] * u, N[1] + (T_[1] - N[1]) * u + on(u); Tx, Ty = T_[0] * u, K[1] + (T_[1] - K[1]) * u - 0.10 * np.abs(np.sin(np.pi * 3 * u)) * (1 - 0.4 * u)
        Q = np.stack([Lx + (Tx - Lx) * v, Ly + (Ty - Ly) * v, 0.16 * np.sin(np.pi * v ** 0.8) * np.sin(np.pi * np.clip(u * 0.9 + 0.08, 0, 1)) - 0.18 * u], -1); izgara(Q if s < 0 else Q[::-1], m, {'u': u if s < 0 else u[::-1], 'aydin': (0.15 - 0.30 * v) if s < 0 else (0.15 - 0.30 * v)[::-1]}).modifiers.new('k', 'SOLIDIFY').thickness = 0.02
        q = np.linspace(0, 1, 9); boru([(T_[0] * a, N[1] + (T_[1] - N[1]) * a + on(a), 0.03 - 0.18 * a) for a in q], lambda t: 0.058 * (1.05 - 0.45 * t), ah, n=60)
        boru([(s * 0.02, 0.40, 0.13), (s * 0.34, 0.24, 0.17), (s * 0.68, 0.0, 0.02)], 0.026, ah, n=40)
    boru([(0, 0.88, 0.05), (0, 0.40, 0.10), (0, -0.24, 0.05)], 0.055, ah, n=40); sarim((0, 0.66, 0.06), (0, 0.80, 0.06), 0.085, 0.028, 3, halat_m())
    kp = duz('#eefaff', 0.5, isik=0.15)     # rüzgâr çizgileri
    for x0, y0, L, r in ((-0.86, -0.46, 1.02, 0.13), (-0.42, -0.72, 1.06, 0.15)):
        q = [(x0 + L * t, y0 + 0.03 * math.sin(t * 5), 0) for t in np.linspace(0, 1, 7)]; e = q[-1]; q += [(e[0] + r * math.sin(a), e[1] + r * (1 - math.cos(a)), 0) for a in np.linspace(0.5, 4.4, 9)]; boru(q, lambda t: 0.055 * (0.35 + 0.65 * math.sin(math.pi * min(t * 0.9 + 0.1, 1)) ** 0.5), kp, n=110)
    bak(-6, -10, -9)

@simge
def act_surface():
    kakma(ok_sd(0, 0, 0.26, gen=0.62, boy=1.42, bas=0.72, sap=0.26, r=0.09), 'turkuaz', tohum=3, isik=0.36); kp = duz('#f4fbff', 0.6, sss=0.3)
    def halka(R, r, y, z, ton): return boru([(R * math.cos(a), y + R * 0.34 * math.sin(a), z + R * 0.55 * -math.sin(a)) for a in np.linspace(0, 2 * math.pi, 40, endpoint=False)], r, cam(ton, isik=0.35, olcek=0.8), n=160, kapali=True)
    halka(0.92, 0.085, -0.58, 0.05, 'mavi'); halka(0.58, 0.075, -0.52, 0.05, 'deniz')
    for i, (a, b, r) in enumerate(((-0.34, -0.42, .11), (-0.20, -0.52, .10), (0.0, -0.56, .115), (0.20, -0.52, .10), (0.34, -0.42, .10))): kure((a, b, 0.34), r, kp, girinti=0.05, tohum=i)
    damla(-0.58, 0.06, 0.1, 0.075, 'deniz', 18); damla(0.60, 0.12, 0.1, 0.085, 'deniz', -18); damla(0.76, -0.16, 0.1, 0.055, 'deniz', -28); bak(6, -8)

@simge
def act_bell():      # tapınak çanı: pirinç çan, halat askı, yanında iki ses yayı
    pr = pirinc(); donel([(0.001, 0.80), (0.16, 0.79), (0.33, 0.70), (0.42, 0.48), (0.46, 0.12), (0.55, -0.22), (0.72, -0.44), (0.74, -0.54), (0.62, -0.55), (0.50, -0.30)], pr, 90)
    for y, r in ((-0.30, 0.605), (0.52, 0.415), (0.44, 0.44)): boru([(r * math.cos(a), y, r * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 40, endpoint=False)], 0.026, pr, n=120, kapali=True)
    kure((0.05, -0.60, 0.05), 0.17, ahsap('koyu', olcek=1.4)); boru([(0.15 * math.cos(a), 0.93 + 0.15 * math.sin(a), 0) for a in np.linspace(0, 2 * math.pi, 28, endpoint=False)], 0.050, pr, n=90, kapali=True)
    for s in (-1, 1):
        for i, r in enumerate((0.86, 1.06)): boru([(s * r * math.cos(a), -0.05 + r * math.sin(a), 0.0) for a in np.linspace(-0.42, 0.42, 16)], 0.058 - 0.008 * i, cam('turkuaz', isik=0.42, olcek=0.8, tohum=i + s))
    bak(9, -14)

@simge
def act_talk():
    def sd(x, y): b = sd_kutu(x, y - 0.16, 0.94, 0.62, 0.40); k = sd_cokgen(x, y, [(-0.66, -0.20), (-0.60, -0.92), (0.16, -0.30)]) - 0.03; return yum(b, k, 0.08)
    yukselti(sd, lambda x, y, d: 0.15 * np.minimum(yuv(d, 0.06) / 0.06, yuv(np.maximum(0.125 - d, 0), 0.04) / 0.04 + 0.1), (-1, -1, 1, 1), 0.0115, ahsap('bal', olcek=1.1), {'aydin': lambda x, y, d: 0.28 * np.exp(-(d / 0.04) ** 2) - 0.7 * np.exp(-((d - 0.115) / 0.02) ** 2)}, etek=0.18)
    yukselti(lambda x, y: sd(x, y) + 0.105, lambda x, y, d: 0.05 + 0.05 * yuv(d, 0.1) / 0.1, (-1, -1, 1, 1), 0.0115, parsomen(lif=0.7), {'yanik': lambda x, y, d: 0.35 * np.exp(-d / 0.07)})
    for i in (-1, 0, 1): kure((i * 0.38, 0.16, 0.14), 0.125, ahsap('koyu', olcek=1.5, tohum=i), (1, 1, 0.7))
    ym = yaprak_m(); yaprak(0.56, 0.18, ym, (0.62, 0.66, 0.16), (14, 0, 38), kiv=0.25); yaprak(0.50, 0.165, ym, (0.62, 0.66, 0.18), (14, 0, -58), kiv=0.25); bak(8, -12)

# ================================================================== gösterge / kısayol

@simge
def ui_star():
    y = yildiz_yolu(1.0, 0.56, 0.26); yukselti(lambda a, b: sd_cokgen(a, b, y), lambda x, yy, d: 0.20 * yuv(d, 0.11) / 0.11 + 0.44 * np.clip(d - 0.17, 0, 1) ** 0.9 - 0.05 * np.exp(-((d - 0.15) / 0.024) ** 2), (-1, -1, 1, 1), 0.0115, ahsap('altin', olcek=0.8, tohum=2, damar=0.6, cila=0.35, puruz=0.45), {'aydin': lambda x, yy, d: 0.25 * np.exp(-(d / 0.05) ** 2) - 0.6 * np.exp(-((d - 0.15) / 0.028) ** 2) + 0.38 * np.clip(d - 0.17, 0, 1)}, etek=0.2); bak(6, -8)

@simge
def ui_map():
    W, H = 0.80, 0.66; pm = parsomen(lif=0.6); x = np.linspace(-1, 1, 120); y = np.linspace(-1, 1, 60); a, b = np.meshgrid(x, y, indexing='ij'); zf = lambda u: 0.045 * np.sin(u * 5.2); dk = 0.018 * fbm(a * 5, b * 0 + 3, 1.0, 3, 2)
    izgara(np.stack([W * a, (H + dk) * b, zf(a)], -1), pm, {'yanik': 0.45 * np.exp(-(1 - np.abs(b)) / 0.06) + 0.12 * np.exp(-(1 - np.abs(b)) / 0.3)}).modifiers.new('k', 'SOLIDIFY').thickness = 0.02
    for s in (-1, 1):       # rulo uçlar: sarmal
        t = np.linspace(0, 1, 90); q = t * 4.2 * math.pi; r = 0.150 - 0.075 * t; px = s * (W + 0.02) + s * r * np.sin(q); pz = zf(s) + 0.150 - r * np.cos(q); yy = np.linspace(-1, 1, 24); T, Y = np.meshgrid(t, yy, indexing='ij'); izgara(np.stack([np.repeat(px[:, None], 24, 1), Y * (H + 0.05), np.repeat(pz[:, None], 24, 1)], -1)[::s], pm, {'yanik': (0.45 * np.exp(-(1 - np.abs(Y)) / 0.05) + 0.10)[::s]}).modifiers.new('k', 'SOLIDIFY').thickness = 0.018
    z = 0.07; ada = catmull([(-0.46, -0.10), (-0.36, 0.26), (-0.05, 0.36), (0.16, 0.24), (0.40, 0.28), (0.50, 0.0), (0.34, -0.26), (0.05, -0.24), (-0.16, -0.38), (-0.38, -0.32)], 90, True) * 1.08
    levha(catmull([(-0.62, -0.44), (-0.66, 0.05), (-0.60, 0.46), (-0.1, 0.52), (0.40, 0.46), (0.66, 0.40), (0.63, -0.10), (0.66, -0.46), (0.2, -0.52), (-0.25, -0.47)], 90, True), 0.03, duz('#3fb6c6', 0.5), 0.012, yer=(0, 0, z)); levha(ada, 0.05, duz('#f0d08a', 0.8), 0.015, yer=(0, 0, z + 0.02)); levha(ada * 0.80 + (0.0, 0.015), 0.07, duz('#5fae3e', 0.8), 0.02, yer=(0, 0, z + 0.03))
    for px, py, r in ((-0.18, 0.12, 0.12), (0.0, 0.17, 0.085)): donel([(0.001, r * 1.25), (r * 0.4, r * 0.7), (r, 0.0)], duz('#a08a78', 0.9), 7, 'y').location = (px, py - 0.05, z + 0.10)
    for u in np.linspace(0, 1, 6): kure((-0.32 + 0.50 * u, -0.14 + 0.10 * math.sin(u * 5), z + 0.075), 0.030, duz('#7a4a1e'), (1, 1, 0.5))
    for k in (45, -45): kutu(0.30, 0.085, 0.04, duz('#d8342e', 0.5), 0.02, (0.32, 0.05, z + 0.09), (0, 0, k))
    bak(16, -16, 5)

@simge
def ui_album():
    d = deri(('#4d2411', '#93502a', '#c17c42')); W, H, D = 0.72, 0.92, 0.30; sf = duz('#f7ecd2', 0.9)
    for s in (-1, 1): levha(yumusat([(-W, -H), (W, -H), (W, H), (-W, H)], 0.09), 0.075, d, 0.03, yer=(0, 0, s * D / 2))
    for i in range(7): kutu(1.34, 1.72, 0.030, sf if i % 2 else duz('#e3d0a4', 0.9), 0.006, (0.03, 0, -0.105 + i * 0.035))
    n = 40; a = np.linspace(math.pi / 2, 3 * math.pi / 2, n); y = np.linspace(-H, H, 30); A, Y = np.meshgrid(a, y, indexing='ij'); izgara(np.stack([-W + 0.02 + 0.17 * np.cos(A), Y, (D / 2 + 0.035) * np.sin(A)], -1), d, {'aydin': 0.15 * np.cos(A * 0)})
    pr = pirinc(); z = D / 2 + 0.05
    for yy in (0.62, -0.62): boru([(-W + 0.02 + 0.185 * math.cos(q), yy, (D / 2 + 0.05) * math.sin(q)) for q in np.linspace(math.pi / 2, 3 * math.pi / 2, 14)], 0.035, d, n=40)
    for sy in (-1, 1): levha(yumusat([(W + .01, sy * (H + .01)), (W + .01, sy * (H - .30)), (W - .30, sy * (H + .01))][::sy], 0.04), 0.05, pr, 0.015, yer=(0, 0, z))
    levha(yumusat([(-0.40, -0.52), (0.52, -0.52), (0.52, 0.52), (-0.40, 0.52)], 0.10), 0.03, ahsap('acik', tohum=3, olcek=1.2), 0.012, yer=(0, 0, z)); ym = yaprak_m()
    levha(yildiz_yolu(0.40, 0.21, 0.09), 0.10, ahsap('altin', olcek=1.2, cila=0.3), 0.03, yer=(0.06, 0.0, z + 0.05)); yaprak(0.34, 0.12, ym, (-0.30, -0.44, z + 0.05), (8, 0, -40), kiv=0.15); yaprak(0.26, 0.095, ym, (-0.30, -0.44, z + 0.06), (8, 0, 18), kiv=0.15)
    boru([(0.60, 0.86, 0.02), (0.64, -0.86, 0.02), (0.60, -1.02, 0.05), (0.66, -1.12, 0.06)], 0.028, duz('#d9443a', 0.6), n=60); bak(16, 26, -7)

@simge
def ui_settings():
    N = 8; p = []
    for i in range(N):
        for f, r in ((-0.30, 0.74), (-0.19, 0.99), (0.19, 0.99), (0.30, 0.74)): a = 2 * math.pi * (i + f) / N + math.pi / N; p.append((r * math.sin(a), r * math.cos(a)))
    y = yumusat(p, [0.05, 0.08, 0.08, 0.05] * N, 5); R = lambda a, b: np.hypot(a, b)
    yukselti(lambda a, b: sd_cokgen(a, b, y), lambda a, b, d: 0.24 * yuv(d, 0.07) / 0.07 - 0.05 * np.exp(-((R(a, b) - 0.62) / 0.022) ** 2) - 0.09 * ss(0.37, 0.33, R(a, b)), (-1, -1, 1, 1), 0.0115, ahsap('bal', budak=((-0.42, 0.36, 0.06),), olcek=0.9, tohum=6), {'aydin': lambda a, b, d: 0.36 * np.exp(-(d / 0.05) ** 2) - 0.6 * np.exp(-((R(a, b) - 0.62) / 0.026) ** 2) - 0.4 * np.exp(-((R(a, b) - 0.35) / 0.03) ** 2)}, etek=0.28)
    pr = pirinc(); boru(halka_yolu(0.33, 0.20), 0.055, pr, n=120, kapali=True); o = kure((0, 0, 0.16), 0.30, cam('turkuaz', isik=0.36), (1, 1, 0.55))
    for i in range(4): a = math.pi / 4 + i * math.pi / 2; civi(0.50 * math.cos(a), 0.50 * math.sin(a), 0.23, 0.055, pr)
    bak(8, -12)

@simge
def ui_heart():
    y = kalp_yolu(1.0, 160); yukselti(lambda a, b: sd_cokgen(a, b, y), lambda a, b, d: 0.50 * bula((yuv(d, 0.62) / 0.62)[..., None], 7)[..., 0] * ss(0, 0.05, d) ** 0.5, (-1, -1.1, 1, 1), 0.012, cam(('#8a0a1a', '#cf1c30', '#ee3a44', '#ff6660'), isik=0.30, olcek=0.5, dalga=0.04), {'ic': lambda a, b, d: np.clip(d / 0.4, 0, 1)}, etek=0.03); bak(4, -8)

def kiremitli(w_z, egim_boy, aci, x0, y0, s, sira=5, dizi=5, c=('#a83a22', '#c9502f', '#e06a3f')):
    """Ev çatısının bir yüzü: sıra sıra tahta/kiremit pullar."""
    R = np.random.default_rng(int(3 + s)); ms = [duz(h, 0.7, kab=0.1) for h in c]; a = math.radians(aci)
    for i in range(sira):
        for j in range(dizi):
            u = (i + 0.5) / sira * egim_boy; z = (j + 0.5 - dizi / 2) * w_z / dizi + (0.03 if i % 2 else -0.03); kutu(egim_boy / sira * 1.42, 0.075, w_z / dizi * 0.95, ms[R.integers(3)], 0.03, (x0 + s * (u * math.cos(a)), y0 - u * math.sin(a) + 0.045, z), (0, 0, -s * (aci - 6)))

@simge
def ui_home():
    D = 1.02; ah = ahsap('acik', olcek=1.3, tohum=2); kir = ahsap('koyu', 'y', olcek=1.4); g = levha([(-0.66, -0.70), (0.66, -0.70), (0.66, 0.16), (0.0, 0.78), (-0.66, 0.16)], D, ah, 0.02)
    for i in range(6): kutu(1.36, 0.022, D + 0.03, ahsap('koyu'), 0.005, (0, -0.52 + i * 0.145, 0)) if i < 5 else None
    for x in (-0.66, 0.66): [kutu(0.11, 0.90, 0.11, kir, 0.03, (x, -0.26, z)) for z in (D / 2, -D / 2)]
    for s in (-1, 1): kiremitli(1.36, 1.16, 43, s * -0.02, 0.92, s)
    kutu(0.15, 0.15, 1.40, ahsap('kiremit', 'z'), 0.05, (0, 0.95, 0)); z = D / 2 + 0.01
    kutu(0.46, 0.76, 0.06, ahsap('koyu', 'y'), 0.03, (-0.16, -0.34, z)); kutu(0.36, 0.66, 0.08, ahsap('turkuaz', 'y', 1.4), 0.03, (-0.16, -0.36, z + 0.02)); kure((-0.04, -0.36, z + 0.09), 0.035, pirinc())
    kutu(0.30, 0.32, 0.06, ahsap('koyu'), 0.03, (0.38, -0.16, z)); kutu(0.20, 0.22, 0.05, duz('#ffd873', 0.4, isik=0.6), 0.02, (0.38, -0.16, z + 0.02)); kutu(0.035, 0.24, 0.05, ahsap('koyu'), 0.01, (0.38, -0.16, z + 0.035)); kutu(0.22, 0.035, 0.05, ahsap('koyu'), 0.01, (0.38, -0.16, z + 0.035))
    disk(0.13, lambda x, y, d: 0.06 * yuv(d, 0.05) / 0.05, ahsap('koyu')).location = (0, 0.38, z - 0.02); disk(0.085, lambda x, y, d: 0.07, duz('#ffd873', 0.4, isik=0.6)).location = (0, 0.38, z)
    kutu(0.22, 0.52, 0.22, duz('#b9a694', 0.9, kab=0.3), 0.04, (0.36, 0.82, -0.20)); kutu(0.28, 0.09, 0.28, duz('#96836f', 0.9, kab=0.3), 0.03, (0.36, 1.08, -0.20))
    kutu(1.56, 0.12, D + 0.30, duz('#b5a48e', 0.9, kab=0.4), 0.05, (0, -0.76, 0.02)); ym = yosun_m(('#2c5f1c', '#5b9a2c', '#a5d04a')); yosun([(0.62, -0.62, z + 0.05, 1.2), (0.80, -0.60, z - 0.15, 1.0), (0.40, -0.65, z + 0.08, .8), (-0.62, -0.64, z + 0.05, 1.0)], ym, 0.15, 3)
    cicek(0.60, -0.52, z + 0.17, 0.07, ('#ff9e8a', '#f4566a')); cicek(0.46, -0.60, z + 0.17, 0.06, ('#fff2cf', '#ffffff')); bak(22, -32)

@simge
def ui_board():
    ah = ahsap('bal', budak=((-0.55, 0.30, 0.06), (0.6, -0.34, 0.05)), olcek=0.9, tohum=3)
    for i in range(3): kutu(1.78 - 0.04 * (i % 2), 0.46, 0.12, ahsap('bal', budak=((-0.6 + i * 0.5, 0.08, 0.05),), olcek=1.0, tohum=i + 2), 0.045, (0.01 * i, 0.30 - i * 0.475, 0), oyn=0.012, tohum=i)
    for x in (-0.86, 0.86): kutu(0.20, 1.72, 0.20, ahsap('koyu', 'y', olcek=1.0, tohum=x), 0.06, (x, -0.18, 0.02), oyn=0.012)
    ip = halat_m(); halat([(-0.86, 0.60, 0.10), (-0.46, 0.86, 0.06), (0, 0.98, 0.05), (0.46, 0.86, 0.06), (0.86, 0.60, 0.10)], 0.042, ip); pr = pirinc()
    for x in (-0.86, 0.86): sarim((x, 0.50, 0.02), (x, 0.66, 0.02), 0.145, 0.036, 3, ip)
    pm = parsomen(lif=0.8); kr = duz('#6b3f1c', 0.8); ye = cam('yesil', isik=0.3)
    def kagit(cx, cy, w, h, a, z=0.09): e = [yukselti(lambda x, y: sd_kutu(x, y, w, h, 0.03), lambda x, y, d: 0.03 + 0.05 * (np.abs(y) / h) ** 2, (-w, -h, w, h), 0.02, pm, {'yanik': lambda x, y, d: 0.4 * np.exp(-d / 0.03)}, etek=0.02), civi(0, h - 0.07, 0.07, 0.055, duz('#d8342e', 0.3, cila=0.5))]; return e
    k = kagit(0, 0, 0.38, 0.52, 0)
    for i in range(3): y = 0.20 - i * 0.24; k.append(kutu(0.36, 0.05, 0.02, kr, 0.01, (0.11, y, 0.055))); k.append(levha([(-0.27, y + .01), (-0.22, y - .05), (-0.12, y + .08), (-0.15, y + .10), (-0.22, y + .01), (-0.25, y + .035)], 0.05, ye, 0.008, yer=(0, 0, 0.07)))
    tas_(k, -0.30, -0.18, 0.12, 4); k2 = kagit(0, 0, 0.28, 0.34, 0); k2.append(levha(yildiz_yolu(0.17, 0.09, 0.04), 0.05, ahsap('altin', olcek=1.4), 0.015, yer=(0, -0.05, 0.08))); tas_(k2, 0.42, -0.06, 0.13, -6)
    yaprak(0.36, 0.12, yaprak_m(), (0.72, -0.88, 0.18), (12, 0, 52), kiv=0.2); yaprak(0.30, 0.105, yaprak_m(), (0.72, -0.88, 0.19), (12, 0, -20), kiv=0.2); bak(8, -14)

@simge
def ui_shop():
    ah = ahsap('bal', olcek=1.1, tohum=2); ko = ahsap('koyu', 'y', olcek=1.2)
    for i in range(3): kutu(1.62, 0.20, 0.62, ahsap('bal', olcek=1.1, tohum=i + 3), 0.035, (0, -0.86 + i * 0.205, 0))
    kutu(1.84, 0.10, 0.80, ahsap('acik', olcek=1.0), 0.04, (0, -0.27, 0))
    for x in (-0.80, 0.80): [kutu(0.11, 1.06, 0.11, ko, 0.03, (x, 0.22, z)) for z in (0.28, -0.28)]
    # tente: şeritli kumaş, taraklı etek
    n = 7; mk = [kumas(('#a8261f', '#e2483a', '#ff7d66'), 70, 0.10), kumas(('#d9c293', '#fbeecb', '#ffffff'), 70, 0.10)]
    for i in range(n):
        x0, x1 = -1 + 2 * i / n, -1 + 2 * (i + 1) / n; u, v = np.meshgrid(np.linspace(0, 1, 14), np.linspace(0, 1, 40), indexing='ij'); X = x0 + (x1 - x0) * u; e = np.clip((v - 0.72) / 0.28, 0, 1); q = np.clip(v / 0.72, 0, 1); Y = 1.0 - 0.42 * q ** 1.25 - 0.26 * e * (0.45 + 0.55 * np.sqrt(np.maximum(1 - (2 * u - 1) ** 2, 0))); Z = -0.30 + 0.86 * q + 0.03 * e + 0.035 * np.sin(u * math.pi)
        izgara(np.stack([X, Y, Z], -1)[::-1], mk[i % 2], {'aydin': (0.15 - 0.35 * e)[::-1]}).modifiers.new('k', 'SOLIDIFY').thickness = 0.03
    boru([(-1.0, 1.0, -0.28), (1.0, 1.0, -0.28)], 0.05, ah, egri=False, n=20); z = 0.16      # tezgâhtakiler
    kure((-0.52, -0.06, z), 0.155, duz('#f08a24', 0.5, 0.2, 0.2, kab=0.1)); kure((-0.24, -0.08, z + .08), 0.14, duz('#e2402f', 0.35, 0.4, 0.2)); kure((-0.38, 0.12, z - .02), 0.14, duz('#f2b632', 0.5, 0.2, 0.2, kab=0.1)); donel(prof_yumusat([(0.001, 0.26), (0.07, 0.26), (0.07, 0.17), (0.15, 0.08), (0.15, -0.16), (0.001, -0.17)], 0.04), cam('turkuaz', isik=0.4), 40).location = (0.16, -0.05, z); kutu(0.36, 0.26, 0.28, kumas(('#7f5a2a', '#c99a55', '#ecc987'), 14, 0.7), 0.06, (0.52, -0.09, z)); kure((0.45, 0.07, z), 0.09, duz('#8a5a34', 0.8, kab=0.3)); kure((0.61, 0.06, z), 0.08, duz('#7a4e2c', 0.8, kab=0.3)); yaprak(0.2, 0.08, yaprak_m(), (-0.22, 0.05, z + .1), (0, 0, -40)); bak(14, -20)

def tisort(w=0.62, h=0.72, kol=0.40): return yumusat([(-w, -h), (w, -h), (w * 0.97, h * 0.28), (w + kol * 0.55, h * 0.02), (w + kol, h * 0.52), (w * 0.72, h * 0.98), (0.26, h), (0.17, h * 0.84), (0, h * 0.79), (-0.17, h * 0.84), (-0.26, h), (-w * 0.72, h * 0.98), (-w - kol, h * 0.52), (-w - kol * 0.55, h * 0.02), (-w * 0.97, h * 0.28)], [.09, .09, .10, .08, .08, .16, .03, .05, .05, .05, .03, .16, .08, .08, .10], 6)

@simge
def ui_wardrobe():
    ah = ahsap('bal', olcek=1.1, tohum=2); boru([(-0.86, 0.12, 0), (-0.46, 0.36, 0.02), (0, 0.52, 0.03), (0.46, 0.36, 0.02), (0.86, 0.12, 0)], 0.085, ah, n=80, ez=0.8); pr = pirinc()
    boru([(0, 0.50, 0.02), (0.0, 0.66, 0.02), (0.13, 0.76, 0.02), (0.13, 0.92, 0.02), (-0.02, 0.99, 0.02), (-0.15, 0.90, 0.02)], 0.036, pr, n=70)
    y = tisort(0.58, 0.66, 0.34); y[:, 1] -= 0.36; levha(y, 0.16, kumas(('#0f4f86', '#2387c9', '#62bdea'), 72, 0.12), 0.06, vok=0.024, kubbe=0.10, kub_r=0.25, yer=(0, 0, 0.06))
    boru([(-0.25, 0.30, 0.17), (-0.15, 0.20, 0.20), (0, 0.165, 0.21), (0.15, 0.20, 0.20), (0.25, 0.30, 0.17)], 0.035, duz('#fff3d6', 0.8), n=40); levha(yildiz_yolu(0.24, 0.125, 0.05), 0.06, duz('#ffcf45', 0.6), 0.02, yer=(0, -0.26, 0.24)); bak(6, -14)

def fiyonk(mat, r=0.34, z=0.0, kal=0.10):
    """Fiyonk: iki ilmek + iki uç + düğüm (XY düzleminde, merkez 0)."""
    o = []
    for s in (-1, 1):
        t = np.linspace(0, 1, 60); a = t * 2 * math.pi; cx = s * r * (0.95 - 0.95 * np.cos(a)) * 0.62; cy = r * 0.52 * np.sin(a) * (0.35 + 0.65 * (1 - np.cos(a)) / 2) + 0.18 * r * (1 - np.cos(a)) / 2; v = np.linspace(-1, 1, 12); T, V_ = np.meshgrid(t, v, indexing='ij'); g = kal * (0.45 + 0.55 * np.sin(np.pi * t) ** 0.7); o.append(izgara(np.stack([np.repeat(cx[:, None], 12, 1), np.repeat(cy[:, None], 12, 1), z + V_ * g[:, None] * 1.5], -1), mat, {'aydin': 0.15 * np.sin(a)[:, None] * np.ones((1, 12))})); o[-1].modifiers.new('k', 'SOLIDIFY').thickness = 0.035
        t = np.linspace(0, 1, 30); T, V_ = np.meshgrid(t, v, indexing='ij'); o.append(izgara(np.stack([s * r * (0.15 + 0.95 * T) + V_ * kal * 0.7, -r * 0.85 * T + s * V_ * kal * 0.6 * 1 + 0.05 * r * np.sin(T * 5), z + kal * 0.6 + 0.05 * np.sin(T * 4)], -1), mat, {'aydin': -0.1 * T})); o[-1].modifiers.new('k', 'SOLIDIFY').thickness = 0.03
    o.append(kure((0, 0.03, z + kal * 0.9), r * 0.24, mat, (1, 0.95, 0.8))); return o

@simge
def ui_gift():
    km = kumas(('#0d6a70', '#1f9e9a', '#5fd0c0'), 64, 0.12); kutu(1.30, 0.92, 1.30, km, 0.06, (0, -0.42, 0)); kutu(1.44, 0.28, 1.44, km, 0.07, (0, 0.10, 0)); sr = kumas(('#a8261f', '#e2483a', '#ff8a70'), 72, 0.12)
    for w, h, y in ((1.32, 0.94, -0.42), (1.46, 0.30, 0.10)): kutu(0.24, h, w + 0.02, sr, 0.05, (0, y, 0)); kutu(w + 0.02, h, 0.24, sr, 0.05, (0, y, 0))
    o = fiyonk(sr, 0.58, 0.0, 0.17); tas_(o, 0, 0.44, 0.05, 0).rotation_euler = (math.radians(42), 0, 0); ym = yaprak_m(); yaprak(0.42, 0.15, ym, (0.10, 0.30, 0.30), (40, 0, -70), kiv=0.2); yaprak(0.38, 0.13, ym, (-0.10, 0.30, 0.32), (40, 0, 80), kiv=0.2); bak(24, -30)

@simge
def ui_trophy():
    al = ahsap('altin', 'y', olcek=0.8, damar=0.5, cila=0.5, puruz=0.35, tohum=2); pr = pirinc()
    donel(prof_yumusat([(0.001, 0.62), (0.52, 0.62), (0.56, 0.90), (0.62, 0.92), (0.64, 0.82), (0.60, 0.40), (0.46, 0.04), (0.20, -0.20), (0.11, -0.34), (0.11, -0.50), (0.24, -0.58), (0.30, -0.66), (0.001, -0.66)], 0.05), al, 80)
    for y, r in ((0.88, 0.635), (0.30, 0.575)): o = boru([(r * math.cos(a), y, r * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 48, endpoint=False)], 0.040, pr, n=120, kapali=True)
    for s in (-1, 1): boru([(s * 0.58, 0.72, 0), (s * 0.84, 0.78, 0), (s * 0.98, 0.56, 0), (s * 0.86, 0.26, 0), (s * 0.48, 0.06, 0)], lambda t: 0.070 - 0.02 * t, al, n=70)
    donel(prof_yumusat([(0.001, -0.64), (0.40, -0.64), (0.42, -0.76), (0.56, -0.78), (0.58, -0.98), (0.001, -0.98)], 0.04), ahsap('koyu', olcek=1.0), 64); levha(yildiz_yolu(0.30, 0.155, 0.07), 0.10, cam('kirmizi', isik=0.4), 0.035, yer=(0, 0.42, 0.62)); ym = yaprak_m()
    for s in (-1, 1):
        for i in range(3): a = 200 + i * 28; yaprak(0.30, 0.095, ym, (s * -0.56 * math.cos(math.radians(a)) * 1.0, -0.52 - 0.62 * math.sin(math.radians(a)) * 0.35 - 0.32 + 0.10 * i, 0.46), (10, 0, s * (-70 + i * 26)), kiv=0.2)
    bak(12, -8)

@simge
def ui_lock():
    pr = pirinc(); boru([(-0.40, 0.0, 0), (-0.40, 0.42, 0), (-0.33, 0.70, 0), (0, 0.88, 0), (0.33, 0.70, 0), (0.40, 0.42, 0), (0.40, 0.0, 0)], 0.105, metal('#d9dfe2', 0.32, '#7f8b92'), n=100); y = yumusat([(-0.72, -0.92), (0.72, -0.92), (0.72, 0.18), (-0.72, 0.18)], 0.22, 8)
    levha(y, 0.46, ahsap('bal', budak=((-0.42, -0.62, 0.07),), olcek=0.8, tohum=4), 0.10); boru(np.c_[y, np.full(len(y), 0.215)][::2] * (0.90, 0.88, 1) + (0, -0.043, 0), 0.034, pr, n=160, kapali=True, egri=True)
    levha(catmull([(0.18 * math.cos(a), -0.26 + 0.18 * math.sin(a)) for a in np.linspace(-0.9, math.pi + 0.9, 14)] + [(-0.10, -0.46), (-0.14, -0.66), (0.14, -0.66), (0.10, -0.46)], 80, True), 0.06, duz('#2a160b', 0.9), 0.015, yer=(0, 0, 0.225)); boru(halka_yolu(0.27, 0.225) + (0, -0.36, 0), 0.030, pr, n=90, kapali=True).scale = (1, 1, 1)
    for x, yy in ((-0.55, 0.03), (0.55, 0.03), (-0.55, -0.76), (0.55, -0.76)): civi(x, yy, 0.23, 0.05, pr)
    bak(12, -20)

@simge
def ui_music():
    for x, y in ((-0.60, -0.66), (0.50, -0.50)): kure((x, y, 0), 0.32, ahsap('acik', olcek=0.8, tohum=x), (1.12, 0.82, 0.72), (0, 0, 22)); kutu(0.17, 1.36, 0.19, ahsap('acik', 'y', tohum=x), 0.05, (x + 0.27, y + 0.68, 0))
    kiris = yumusat([(-0.41, 0.52), (0.85, 0.70), (0.85, 1.02), (-0.41, 0.84)], 0.05); levha(kiris, 0.24, ahsap('acik', tohum=3), 0.045); levha((kiris - (0.22, 0.77)) * (0.86, 0.42) + (0.22, 0.77), 0.26, cam('turkuaz', isik=0.36), 0.03)
    ym = yaprak_m(); yaprak(0.40, 0.135, ym, (0.80, 0.80, 0.14), (12, 0, -52), kiv=0.2); yaprak(0.34, 0.115, ym, (0.80, 0.80, 0.15), (12, 0, 16), kiv=0.2); bak(10, -18)

@simge
def ui_voice():
    # tarak kabuğu: menteşe solda, yelpaze sağa açılır (hoparlör gibi okunur)
    n, m = 90, 181; t = np.linspace(0, 1, n); a = np.radians(np.linspace(-62, 62, m)); T, A = np.meshgrid(t, a, indexing='ij'); k = 9; kab = np.abs(np.cos(A * k * math.pi / 2.17)); uc = 1 + 0.045 * kab; r = 1.06 * T * uc * (1 - 0.10 * (A / 1.08) ** 4); Z = 0.42 * np.sin(np.pi * np.clip(T * 0.86, 0, 1)) ** 0.7 * (1 - 0.55 * (A / 1.08) ** 2) + 0.065 * T * kab
    m_, g = new_mat('kabuk'); f = g.math('ADD', g.math('MULTIPLY', g.attr('t'), 0.72), g.math('MULTIPLY', g.attr('kab'), 0.26)); hl = g.math('MULTIPLY_ADD', g.math('SINE', g.math('MULTIPLY', g.attr('t'), 30.0)), 0.05, 0.0); g.out(g.ramp(g.math('ADD', f, hl), [(0.08, '#c8502f'), (0.40, '#f08a62'), (0.72, '#fcc7a0'), (0.98, '#fff3df')]), 0.38); g.b.inputs['Coat Weight'].default_value = 0.35; g.b.inputs['Subsurface Weight'].default_value = 0.25; g.b.inputs['Subsurface Scale'].default_value = 0.1
    izgara(np.stack([-0.92 + r * np.cos(A), r * np.sin(A), Z], -1), m_, {'t': T, 'kab': kab}).modifiers.new('k', 'SOLIDIFY').thickness = 0.05; kutu(0.26, 0.46, 0.20, duz('#e58a63', 0.4, 0.3), 0.08, (-0.88, 0, 0.06))
    for R, r_, ton in ((0.50, 0.075, 'turkuaz'), (0.80, 0.085, 'deniz')): boru([(-0.10 + R * math.cos(q) * 1.1, R * 1.02 * math.sin(q), 0.16) for q in np.linspace(-0.78, 0.78, 13)], lambda u, r_=r_: r_ * (0.72 + 0.28 * math.sin(math.pi * u)), cam(ton, isik=0.38, olcek=0.8), n=70)
    bak(6, -8)

@simge
def ui_search():
    halka = halka_ahsap(0.66, 0.46, cevre_ahsap('bal', 4.0, 1.2), 0.16); h2 = halka_ahsap(0.66, 0.46, cevre_ahsap('koyu', 4.0), 0.12); h2.scale = (1, 1, -1); pr = pirinc(); boru(halka_yolu(0.47, 0.06), 0.032, pr, n=120, kapali=True)
    disk(0.47, lambda x, y, d: 0.02 + 0.10 * np.sqrt(np.clip(d / 0.47, 0, 1)), cam(('#5fa9c4', '#9fd6e4', '#cdeef2', '#f6ffff'), isik=0.35, olcek=0.8, dalga=0.03)); boru([(0.31 * math.cos(q), 0.31 * math.sin(q), 0.115) for q in np.radians(np.linspace(112, 168, 9))], 0.032, duz('#ffffff', 0.3, isik=0.5), n=30)
    boru([(0.0, -0.62, 0), (0, -0.76, 0)], 0.10, pr, egri=False, n=12); boru([(0, -0.76, 0), (0, -1.10, 0), (0, -1.46, 0)], lambda t: 0.115 + 0.045 * math.sin(math.pi * min(t * 1.05, 1)), ahsap('kiremit', 'y', olcek=0.9), n=50); sarim((0, -0.84, 0), (0, -0.98, 0), 0.15, 0.030, 3, halat_m()); bak(6, -10, 42)

@simge
def ui_check():
    y = yumusat([(-0.98, -0.02), (-0.66, 0.30), (-0.28, -0.10), (0.62, 0.86), (0.98, 0.54), (-0.26, -0.80)], [.12, .12, .06, .12, .12, .16], 7); kakma(lambda a, b: sd_cokgen(a, b, y), 'yesil', pay=0.10, r=0.16); bak(8, -10)

@simge
def ui_plus():
    kakma(lambda x, y: yum(sd_kutu(x, y, 0.95, 0.34, 0.14), sd_kutu(x, y, 0.34, 0.95, 0.14), 0.07), 'yesil', pay=0.115, r=0.18); bak(8, -12)

@simge
def ui_next():
    y = yumusat([(-0.46, 0.92), (-0.10, 0.92), (0.74, 0.0), (-0.10, -0.92), (-0.46, -0.92), (-0.62, -0.62), (-0.06, 0.0), (-0.62, 0.62)], [.12, .16, .16, .16, .12, .12, .10, .12], 7); kakma(lambda a, b: sd_cokgen(a, b, y), 'yesil', pay=0.10, r=0.16); bak(8, -10)

@simge
def ui_drop():
    damla(0, -0.12, 0, 0.62, 'mavi'); damla(0.60, 0.52, 0.10, 0.20, 'turkuaz', -10); damla(-0.62, 0.34, 0.05, 0.15, 'turkuaz', 10); bak(6, -10)

@simge
def ui_clock():      # kum saati: ahşap tablalar, cam karın, içinde akan altın kum
    for y in (-0.92, 0.92): donel([(0.001, y - 0.09), (0.60, y - 0.09), (0.66, y), (0.60, y + 0.09), (0.001, y + 0.09)], ahsap('bal', olcek=1.2), 48)
    for i in range(3): a = i * 2.094 + 0.5; boru([(0.54 * math.cos(a), -0.86, 0.54 * math.sin(a)), (0.54 * math.cos(a), 0.86, 0.54 * math.sin(a))], 0.055, ahsap('koyu', olcek=1.4, tohum=i), n=20)
    donel(prof_yumusat([(0.001, -0.80), (0.42, -0.78), (0.47, -0.50), (0.26, -0.14), (0.07, 0.0), (0.26, 0.14), (0.47, 0.50), (0.42, 0.78), (0.001, 0.80)], 0.10, 6), cam('turkuaz', isik=0.45, olcek=0.7), 48)
    donel([(0.001, -0.77), (0.43, -0.76), (0.485, -0.52), (0.36, -0.34), (0.001, -0.20)], cam('bal', isik=0.55, olcek=0.8), 40); donel([(0.001, 0.02), (0.20, 0.16), (0.40, 0.34), (0.001, 0.36)], cam('bal', isik=0.55, olcek=0.8), 40); bak(9, -14)

@simge
def ui_garden():
    m = duz('#1fa596', 0.35, 0.5); pr = pirinc(); donel(prof_yumusat([(0.001, 0.34), (0.44, 0.34), (0.47, 0.38), (0.50, 0.34), (0.56, -0.62), (0.58, -0.70), (0.001, -0.70)], 0.04), m, 80)
    for y, r in ((0.35, 0.48), (-0.62, 0.575), (-0.14, 0.53)): boru([(r * math.cos(a), y, r * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 40, endpoint=False)], 0.032, pr, n=110, kapali=True)
    boru([(-0.44, -0.42, 0), (-0.72, -0.22, 0), (-0.88, 0.24, 0), (-0.96, 0.46, 0)], lambda t: 0.135 - 0.055 * t, m, n=60); o = donel(prof_yumusat([(0.001, 0.13), (0.23, 0.11), (0.25, 0.07), (0.10, -0.12), (0.08, -0.16)], 0.03), pr, 48); o.location = (-1.00, 0.56, 0); o.rotation_euler = (0, 0, math.radians(26))
    boru([(-0.30, 0.34, 0), (-0.26, 0.76, 0), (0.02, 0.92, 0), (0.32, 0.72, 0), (0.44, 0.34, 0)], 0.062, ahsap('bal', olcek=1.2), n=70); boru([(0.46, 0.22, 0), (0.86, 0.22, 0), (0.98, -0.10, 0), (0.80, -0.42, 0), (0.54, -0.50, 0)], 0.058, ahsap('bal', 'y', olcek=1.2), n=70)
    for i, (x, y, r) in enumerate(((-1.17, 0.32, .075), (-1.02, 0.14, .08), (-1.20, 0.02, .07))): damla(x, y, 0.05, r, 'deniz', -14)
    ym = yaprak_m(); yaprak(0.44, 0.15, ym, (0.02, -0.36, 0.56), (10, 0, 34), kiv=0.15); yaprak(0.40, 0.14, ym, (0.02, -0.36, 0.57), (10, 0, -38), kiv=0.15); bak(14, -14)

@simge
def ui_litter():
    m = cam(('#0c6a66', '#2aa79a', '#6fd6c2', '#c9fbe8'), isik=0.34, olcek=0.8); o = [donel(prof_yumusat([(0.001, -0.98), (0.33, -0.98), (0.38, -0.90), (0.38, 0.12), (0.30, 0.36), (0.14, 0.54), (0.125, 0.80), (0.165, 0.82), (0.165, 0.92), (0.10, 0.93)], 0.07), m, 80), donel(prof_yumusat([(0.13, 0.86), (0.13, 0.98), (0.155, 1.14), (0.13, 1.18), (0.001, 1.18)], 0.03), duz('#c99a62', 0.9, kab=0.5, olcek=16), 40), donel([(0.384, -0.62), (0.392, -0.60), (0.392, -0.06), (0.384, -0.04)], parsomen(lif=0.8), 80, ozn={'yanik': np.repeat([0.5, 0.05, 0.05, 0.5], 80)})]
    o.append(levha(yildiz_yolu(0.17, 0.09, 0.04), 0.03, duz('#e2603c', 0.7), 0.01, yer=(0, -0.33, 0.395))); tas_(o, 0, 0, 0, -52); kum = duz('#e9cf94', 0.95, kab=0.3, olcek=30); kure((0.0, -0.86, -0.1), 0.70, kum, (1.25, 0.20, 0.7), girinti=0.12)
    kure((0.62, -0.78, 0.42), 0.12, duz('#f2a48c', 0.5), (1, 0.7, 0.6)); yaprak(0.5, 0.05, yaprak_m(('#1d5a3c', '#2f8a55', '#6fbf6a')), (-0.68, -0.80, 0.35), (0, 0, 24), kiv=0.1); yaprak(0.42, 0.045, yaprak_m(('#1d5a3c', '#2f8a55', '#6fbf6a')), (-0.62, -0.80, 0.36), (0, 0, -14), kiv=0.1); bak(10, -10)

@simge
def ui_mail():
    ah = ahsap('bal', 'z', olcek=1.0, tohum=2); D = 1.0; a = np.linspace(0, math.pi, 24); y = np.vstack([[(-0.56, -0.40), (0.56, -0.40)], np.c_[0.56 * np.cos(a), 0.18 + 0.50 * np.sin(a)]]); levha(y, D, ah, 0.03)
    for z in (0.52, -0.48): boru(np.c_[y[1:], np.full(len(y) - 1, z)].tolist(), 0.055, ahsap('koyu', olcek=1.2), n=100, egri=False)
    kutu(1.30, 0.12, D + 0.14, ahsap('koyu', olcek=1.0), 0.04, (0, -0.44, 0)); kutu(0.24, 0.62, 0.24, ahsap('koyu', 'y', olcek=1.0), 0.05, (0, -0.76, 0)); kutu(0.88, 0.13, 0.06, duz('#1c0d05', 0.9), 0.03, (0, 0.24, 0.49)); kutu(0.98, 0.07, 0.12, ahsap('koyu'), 0.03, (0, 0.34, 0.52))
    # mektup: ağızdan dışarı eğik çıkar
    pm = duz('#fff6df', 0.85); o = [levha(yumusat([(-0.40, -0.27), (0.40, -0.27), (0.40, 0.27), (-0.40, 0.27)], 0.03), 0.05, pm, 0.012)]; kr = duz('#d8b98a', 0.9); o += [boru([(-0.38, 0.25, 0.03), (0, -0.05, 0.035), (0.38, 0.25, 0.03)], 0.014, kr, n=20, egri=False), kure((0, -0.04, 0.03), 0.085, duz('#d8342e', 0.35, 0.4), (1, 1, 0.45)), levha(kalp_yolu(0.045), 0.03, duz('#ff9a86', 0.5), 0.008, yer=(0, -0.04, 0.075))]; e = tas_(o, 0.0, 0.06, 0.66, 0); e.rotation_euler = (math.radians(-38), 0, math.radians(-3))
    kutu(0.06, 0.98, 0.08, pirinc(), 0.02, (0.64, 0.44, 0.02)); kutu(0.06, 0.32, 0.46, duz('#e2402f', 0.45, 0.3), 0.03, (0.65, 0.80, -0.20)); ym = yaprak_m(); yosun([(-0.32, -0.96, 0.10, 1.2), (0.30, -0.98, 0.12, 1.3), (0.02, -1.0, 0.24, 1.2)], yosun_m(('#2c5f1c', '#5b9a2c', '#a5d04a')), 0.16, 4); yaprak(0.40, 0.13, ym, (0.24, -0.92, 0.25), (6, 0, -46), kiv=0.2); yaprak(0.36, 0.12, ym, (-0.24, -0.92, 0.25), (6, 0, 48), kiv=0.2); bak(16, -28)

@simge
def ui_bag():
    hs = kumas(('#8d6330', '#d0a05a', '#f2d497'), 9, 0.9); d = deri(('#5a2a12', '#9c5528', '#cc8646')); ip = halat_m(); pr = pirinc()
    halat([(-0.26, 0.66, -0.12), (-0.22, 0.94, -0.12), (0, 1.02, -0.12), (0.22, 0.94, -0.12), (0.26, 0.66, -0.12)], 0.055, ip); kutu(1.34, 1.44, 0.80, hs, 0.34, (0, -0.20, 0), seg=10)
    kapak = catmull([(-0.72, 0.56), (-0.66, 0.70), (0, 0.76), (0.66, 0.70), (0.72, 0.56), (0.70, 0.12), (0.46, -0.10), (0, -0.18), (-0.46, -0.10), (-0.70, 0.12)], 90, True); u = levha(kapak, 0.14, d, 0.05, vok=0.030, yer=(0, 0, 0.40))
    boru(np.c_[kapak * (0.90, 0.88) + (0, 0.03), np.full(90, 0.475)][::3], 0.018, duz('#f0d29a', 0.8), n=130, kapali=True); kutu(1.36, 0.22, 0.86, d, 0.10, (0, 0.62, 0.02), seg=6)
    kutu(0.18, 0.56, 0.06, d, 0.025, (0, -0.16, 0.50)); boru([(-0.13, -0.24, 0.54), (0.13, -0.24, 0.54), (0.13, -0.44, 0.54), (-0.13, -0.44, 0.54)], 0.030, pr, n=60, kapali=True, egri=True); civi(0, -0.02, 0.53, 0.045, pr)
    kutu(0.78, 0.46, 0.20, hs, 0.10, (0, -0.60, 0.40), seg=6); kutu(0.82, 0.13, 0.24, d, 0.05, (0, -0.40, 0.40))
    for s in (-1, 1): halat([(s * 0.64, 0.50, -0.10), (s * 0.90, 0.16, 0.0), (s * 0.92, -0.32, 0.0), (s * 0.66, -0.76, -0.04)], 0.065, ip)
    ym = yaprak_m(); yaprak(0.36, 0.125, ym, (0.40, 0.42, 0.52), (10, 0, 28), kiv=0.15); yaprak(0.32, 0.11, ym, (0.40, 0.42, 0.53), (10, 0, -42), kiv=0.15); bak(12, -20)

# ================================================================== gardırop: "Dışarıda ne var?" (23 Aralık 2026)

@simge
def oc_sun():
    kure((0, 0, 0), 0.56, cam('bal', isik=0.55, olcek=0.9), (1, 1, 0.55)); al = ahsap('altin', olcek=1.2)
    for i in range(12): t = i * math.pi / 6; b = 0.36 if i % 2 else 0.24; levha(yumusat([(-0.085, 0.0), (0.085, 0.0), (0.0, b)], [0.03, 0.03, 0.05], 6), 0.16, al, 0.03, yer=(0.70 * math.sin(t), 0.70 * math.cos(t), -0.04), don=(0, 0, -math.degrees(t)))
    bak(8, -14)

@simge
def oc_rain():
    m = duz('#eef4f8', 0.55, 0.3, 0.3); g = duz('#c9d9e4', 0.55, 0.3, 0.3)
    for x, y, z, r, q in ((-0.52, 0.30, 0, .36, g), (0.50, 0.28, 0, .38, g), (-0.18, 0.52, 0, .46, m), (0.26, 0.48, 0.08, .40, m), (0.0, 0.24, 0.16, .40, m), (-0.36, 0.20, 0.16, .30, m), (0.42, 0.18, 0.16, .28, m)): kure((x, y, z), r, q)
    for x, y, r in ((-0.52, -0.42, .15), (-0.10, -0.62, .18), (0.34, -0.40, .15), (0.62, -0.74, .12), (-0.36, -0.90, .11)): damla(x, y, 0.1, r, 'mavi', -8)
    bak(6, -10)

@simge
def oc_snow():
    m = cam('deniz', isik=0.55, olcek=0.8); b = duz('#f4fbff', 0.35, 0.5, 0.3)
    for i in range(6):
        t = math.radians(60 * i + 90); d = lambda r, k=0.0: (r * math.cos(t) - k * math.sin(t), r * math.sin(t) + k * math.cos(t), 0.0)
        boru([d(0.10), d(0.50), d(0.94)], lambda u: 0.095 - 0.025 * u, m, egri=False, n=24); kure(d(0.96), 0.115, b)
        for q, l in ((0.46, 0.26), (0.70, 0.18)):
            for s in (-1, 1): boru([d(q), d(q + l * 0.62, s * l * 0.78)], lambda u: 0.062 - 0.018 * u, m, egri=False, n=12); kure(d(q + l * 0.62, s * l * 0.78), 0.062, b)
    kure((0, 0, 0.03), 0.20, b, (1, 1, 0.7)); bak(8, -16)

@simge
def oc_sea():
    m = cam('mavi', isik=0.42, olcek=1.0); k = duz('#f4fbff', 0.5, 0.3, 0.3)
    y = catmull([(-1.0, -0.62), (-0.98, -0.20), (-0.70, 0.30), (-0.22, 0.62), (0.26, 0.60), (0.58, 0.32), (0.62, 0.02), (0.44, -0.12), (0.30, 0.06), (0.14, 0.10), (0.02, -0.08), (0.14, -0.34), (0.52, -0.46), (1.0, -0.40), (1.02, -0.62), (0.0, -0.70)], 120, True); levha(y, 0.46, m, 0.09, vok=0.028, kubbe=0.10, kub_r=0.28)
    for x, q, r in ((-0.72, 0.30, .12), (-0.46, 0.52, .15), (-0.14, 0.66, .16), (0.18, 0.66, .15), (0.46, 0.50, .15), (0.62, 0.24, .13), (0.60, 0.0, .11)): kure((x, q, 0.12), r, k)
    kure((0.60, -0.30, 0.30), 0.13, duz('#ff8a5c', 0.4, 0.4), (1.5, 0.95, 0.6)); levha(yumusat([(0, 0), (0.16, 0.12), (0.16, -0.12)], 0.03), 0.06, duz('#ff9e6e', 0.5), 0.015, yer=(0.78, -0.30, 0.30)); kure((0.50, -0.27, 0.385), 0.024, duz('#1c1c22', 0.2)); bak(8, -14)

@simge
def oc_trip():
    ah = ahsap('koyu', 'y', olcek=1.1, tohum=4); boru([(0.02, -0.98, 0), (-0.02, 0.0, 0), (0.0, 0.98, 0)], lambda u: 0.115 - 0.02 * u, ah, n=40)
    for y, s, r, t in ((0.50, 1, 'bal', 1), (-0.02, -1, 'turkuaz', 2)):
        q = yumusat([(-0.62 * s, 0.19), (0.52 * s, 0.19), (0.88 * s, 0.0), (0.52 * s, -0.19), (-0.62 * s, -0.19)][::s], 0.04); levha(q, 0.11, ahsap(r, olcek=1.1, tohum=t), 0.03, yer=(0.02, y, 0.15), don=(0, 0, 4 * s)); civi(0.0, y, 0.225, 0.04, pirinc())
    ym = yaprak_m(); yosun([(-0.20, -0.96, 0.06, 1.2), (0.20, -0.98, 0.10, 1.3), (0.02, -1.0, 0.22, 1.1)], yosun_m(('#2c5f1c', '#5b9a2c', '#a5d04a')), 0.16, 4); yaprak(0.42, 0.13, ym, (0.14, -0.90, 0.2), (6, 0, -50), kiv=0.2); yaprak(0.38, 0.12, ym, (-0.14, -0.90, 0.2), (6, 0, 50), kiv=0.2); cicek(-0.34, -0.66, 0.24, 0.13, ('#ffd9e4', '#ff8fae')); bak(12, -16)

@simge
def oc_party():
    ip = duz('#b98d52', 0.9)
    for x, y, z, r, h in ((-0.46, 0.34, 0.0, .40, '#ec4a3a'), (0.46, 0.30, -0.02, .40, '#2f9fdc'), (0.0, 0.56, 0.16, .44, '#ffc62e')):
        kure((x, y, z), r, duz(h, 0.22, 0.6, 0.3), (0.92, 1.08, 0.92)); donel([(0.001, 0.06), (0.055, -0.03), (0.075, -0.05), (0.001, -0.05)], duz(h, 0.4), 24).location = (x, y - 1.08 * r - 0.01, z); boru([(x, y - 1.08 * r - 0.04, z), (x * 0.62, -0.42, z + 0.05), (0.0, -0.80, 0.1), (0.05 * (1 if x >= 0 else -1), -1.0, 0.1)], 0.017, ip, n=40)
    levha(yildiz_yolu(0.15, 0.08, 0.03), 0.05, duz('#fff6e0', 0.6), 0.015, yer=(0.0, 0.58, 0.545)); k = duz('#e2408a', 0.5, 0.3)
    for s in (-1, 1): kure((s * 0.14, -0.76, 0.16), 0.13, k, (1.15, 0.72, 0.6))
    kure((0, -0.76, 0.20), 0.075, k); bak(6, -12)

# ================================================================== bakım

@simge
def care_feed():
    ah = ahsap('bal', olcek=0.9, budak=((0.3, -0.5, 0.06),), tohum=5); donel(prof_yumusat([(0.001, -0.30), (0.70, -0.06), (0.88, 0.02), (0.96, 0.02), (0.97, -0.05), (0.86, -0.44), (0.52, -0.78), (0.34, -0.84), (0.34, -0.92), (0.001, -0.92)], 0.05), ah, 96); boru([(0.90 * math.cos(a), -0.12, 0.90 * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 48, endpoint=False)], 0.035, ahsap('koyu'), n=120, kapali=True)
    kure((-0.44, 0.18, 0.16), 0.34, duz('#e23a2c', 0.30, 0.5, 0.2)); boru([(-0.44, 0.46, 0.16), (-0.42, 0.62, 0.16)], 0.026, ahsap('koyu'), n=10); kure((0.18, 0.12, 0.34), 0.31, duz('#f58c1e', 0.45, 0.3, 0.2, kab=0.12, olcek=40)); yaprak(0.40, 0.15, yaprak_m(), (-0.42, 0.52, 0.18), (10, 0, -48), kiv=0.2)
    mz = duz('#ffd23c', 0.45, 0.2, 0.2)
    for i, a in enumerate((0, 0.13)): boru([(0.10 + a, 0.72 + a * .6, -0.12 - i * 0.05), (0.42 + a, 0.60 + a * .4, -0.02), (0.68 + a * .7, 0.34, 0.02), (0.76 + a * .7, 0.02, 0.04)], lambda t: 0.135 * (0.25 + 0.75 * math.sin(math.pi * (0.12 + 0.80 * t)) ** 0.6), mz, n=60)
    boru([(0.12, 0.74, -0.14), (0.04, 0.82, -0.14)], 0.05, ahsap('koyu'), n=10); uz = duz('#6a3fb0', 0.35, 0.4, 0.2)
    for x, y, z in ((0.58, 0.06, 0.50), (0.74, 0.12, 0.36), (0.60, 0.22, 0.42), (0.46, 0.0, 0.62), (0.70, -0.02, 0.52)): kure((x, y, z), 0.115, uz)
    bak(20, -8)

@simge
def care_wash():
    m, g = new_mat('sunger'); p = g.obj(); v = g.vor(p, 7.5); v2 = g.vor(p, 15); k = g.math('MAXIMUM', g.rng(v, 0.22, 0.34, 1.0, 0.0), g.math('MULTIPLY', g.rng(v2, 0.20, 0.30, 1.0, 0.0), 0.8)); g.out(g.mix(k, g.ramp(g.noise(p, 3), [(0.3, '#f5b72a'), (0.7, '#ffd95a')]), '#c07a10'), 0.95, g.bump(k, -0.9, 0.06))
    kutu(1.50, 0.62, 0.90, m, 0.17, (0.0, -0.52, 0), (0, 0, 0), seg=8); kutu(1.52, 0.20, 0.92, duz('#3fb8b0', 0.9, kab=0.4, olcek=26), 0.09, (0, -0.80, 0), seg=5); kp = duz('#ffffff', 0.45, 0.3, 0.4, isik=0.10); R = np.random.default_rng(3)
    for x, y, z, r in ((-0.52, -0.16, 0.30, .24), (-0.20, -0.08, 0.36, .28), (0.14, -0.14, 0.40, .23), (-0.62, -0.32, 0.48, .16), (-0.36, 0.10, 0.10, .22), (0.02, 0.12, 0.10, .20), (0.36, -0.22, 0.36, .17), (-0.40, -0.40, 0.54, .13), (0.30, 0.0, 0.05, .16)): kure((x, y, z), r, kp)
    damla(0.60, 0.42, 0.25, 0.29, 'mavi', 0); kabarcik(-0.60, 0.58, 0.1, 0.19); kabarcik(-0.22, 0.82, 0.1, 0.12); kabarcik(-0.86, 0.26, 0.1, 0.095); bak(16, -20)

@simge
def care_play():
    m, g = new_mat('top'); a = g.attr('aci6'); r = g.n.new('ShaderNodeValToRGB'); r.color_ramp.interpolation = 'CONSTANT'; g.l.new(g.math('FRACT', a), r.inputs[0]); e = r.color_ramp.elements; e[0].position = 0; e[0].color = C('#ec4a3a'); e[1].position = 1 / 6; e[1].color = C('#fff6e4')
    for i, h in ((2, '#ffc62e'), (3, '#fff6e4'), (4, '#2f9fdc'), (5, '#fff6e4')): x = e.new(i / 6); x.color = C(h)
    sm = g.math('ABSOLUTE', g.math('SUBTRACT', g.math('FRACT', g.math('MULTIPLY', a, 6.0)), 0.5)); g.out(g.mix(g.rng(sm, 0.46, 0.49), r.outputs[0], '#b99a78'), 0.36, g.bump(g.rng(sm, 0.44, 0.5, 1.0, 0.0), 0.4, 0.03)); g.b.inputs['Coat Weight'].default_value = 0.4; g.b.inputs['Coat Roughness'].default_value = 0.15; g.b.inputs['Subsurface Weight'].default_value = 0.15; g.b.inputs['Subsurface Scale'].default_value = 0.1
    na, nf = 288, 90; A, F = np.meshgrid(np.linspace(0, 2 * np.pi, na + 1), np.linspace(0.02, np.pi - 0.02, nf), indexing='xy'); P = 0.78 * np.stack([np.sin(F) * np.cos(A), np.sin(F) * np.sin(A), np.cos(F)], -1); o = izgara(P[:, ::-1], m, {'aci6': (A / (2 * np.pi))[:, ::-1] * 0.99999}); o.rotation_euler = (math.radians(-38), math.radians(28), math.radians(20)); q = V((0, 0, 1)); q.rotate(o.rotation_euler); k = kure(q * 0.775, 0.13, duz('#ffffff', 0.4, 0.4), (1, 1, 0.25)); k.rotation_euler = o.rotation_euler
    al = cam('bal', isik=0.4)
    for s in (0, 180):
        for R, w, r_ in ((0.94, 26, 0.050), (1.10, 17, 0.045)): boru([(R * math.cos(math.radians(t + s + 38)), R * math.sin(math.radians(t + s + 38)), 0) for t in np.linspace(-w, w, 9)], lambda u, r_=r_: r_ * (0.55 + 0.45 * math.sin(math.pi * u)), al, n=40)

@simge
def care_dress():
    y = tisort(0.60, 0.66, 0.36); y[:, 1] -= 0.36; m = kumas(('#c47c08', '#f6b51e', '#ffdc62'), 72, 0.12); levha(y, 0.18, m, 0.07, vok=0.025, kubbe=0.14, kub_r=0.30); sr = duz('#2f9fa8', 0.8)
    boru([(-0.25, 0.30, 0.13), (-0.15, 0.20, 0.17), (0, 0.165, 0.18), (0.15, 0.20, 0.17), (0.25, 0.30, 0.13)], 0.040, sr, n=40); levha(yildiz_yolu(0.22, 0.12, 0.05), 0.06, duz('#fff6e0', 0.7), 0.02, yer=(0, -0.34, 0.24))
    hs = kumas(('#a3753a', '#e0b86e', '#f9e2a8'), 12, 0.8); h = donel(prof_yumusat([(0.001, 0.42), (0.26, 0.40), (0.35, 0.28), (0.38, 0.04), (0.66, -0.04), (0.74, -0.03), (0.74, -0.07), (0.36, -0.02), (0.30, -0.02)], 0.06), hs, 90); b = donel(prof_yumusat([(0.372, 0.18), (0.392, 0.16), (0.402, 0.03), (0.39, 0.01)], 0.01), duz('#d9443a', 0.7), 80); c = yaprak(0.26, 0.09, yaprak_m(), (0.30, 0.10, 0.30), (0, 40, -40)); e = tas_([h, b, c], 0.0, 0.50, 0.20, 0); e.rotation_euler = (math.radians(24), 0, math.radians(8)); bak(4, -10)

@simge
def care_tidy():
    # süpürge (arkada, çapraz) + oyuncak dolu hasır sepet
    s = [boru([(0, -0.2, 0), (0, 1.30, 0)], 0.062, ahsap('bal', 'y', olcek=1.2), egri=False, n=30)]; hs = kumas(('#8d6330', '#d9ac62', '#f6dca2'), 9, 0.9); R = np.random.default_rng(4); km = [duz(h, 0.85) for h in ('#d9a84e', '#eec46c', '#c08a34')]
    for i in range(70): a = R.uniform(-1, 1); z = R.uniform(-0.14, 0.14); s.append(boru([(a * 0.10, 1.26, z * 0.6), (a * 0.24, 1.50, z), (a * 0.36 + R.normal(0, .02), 1.92 + R.uniform(-.06, .06) - 0.08 * a * a, z)], 0.030, km[i % 3], n=10, na=8))
    ip = duz('#d9443a', 0.7); s += [boru([(-0.12, 1.32, 0.10), (0, 1.32, 0.17), (0.12, 1.32, 0.10)], 0.035, ip, n=20), boru([(-0.20, 1.46, 0.10), (0, 1.46, 0.20), (0.20, 1.46, 0.10)], 0.030, ip, n=20)]; tas_(s, 0.02, -0.62, -0.42, -27)
    donel(prof_yumusat([(0.001, -0.35), (0.58, -0.30), (0.62, 0.0), (0.68, 0.02), (0.68, -0.06), (0.54, -0.86), (0.48, -0.92), (0.001, -0.92)], 0.04), hs, 90); ip2 = halat_m(); halat([(0.665 * math.cos(a), 0.0, 0.665 * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 60, endpoint=False)], 0.062, ip2, kapali=True); halat([(0.55 * math.cos(a), -0.80, 0.55 * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 60, endpoint=False)], 0.05, ip2, kapali=True)
    kure((-0.26, 0.12, 0.16), 0.27, duz('#e2483a', 0.4, 0.4)); boru([(-0.26 + 0.272 * math.cos(a) * 0.95, 0.12 + 0.272 * math.sin(a), 0.16 + 0.272 * math.cos(a) * 0.32) for a in np.linspace(0, 2 * math.pi, 30, endpoint=False)], 0.022, duz('#fff3d6'), n=60, kapali=True)
    kutu(0.34, 0.34, 0.34, ahsap('turkuaz', olcek=1.2), 0.05, (0.20, 0.14, 0.24), (12, 30, 14)); levha(yildiz_yolu(0.24, 0.125, 0.05), 0.12, ahsap('altin', olcek=1.3), 0.035, yer=(0.46, 0.18, 0.02), don=(0, 0, -14)); bak(18, -10)

# ================================================================== yerler (kutlamada açılan yer; 23 Aralık 2026)

@simge
def yer_magara():
    # taş kemer, içinde ışıyan kristaller
    r = np.random.RandomState(4); tm = tas(('#4c5560', '#7d8893', '#a9b3ba', '#d3d9dc'))
    for i in range(9): a = math.radians(-8 + i * 24.5); b = r.uniform(0.24, 0.30); kure((0.80 * math.cos(a), -0.30 + 0.92 * math.sin(a), r.uniform(-.05, .05)), b, tm, (1, 1.1, 0.9), (0, 0, i * 31), girinti=0.12, tohum=i)
    yukselti(lambda x, y: np.maximum(np.hypot(x, np.maximum(y + 0.30, 0)) - 0.72, -y - 0.72), lambda x, y, d: 0 * x - 0.10, (-0.8, -0.8, 0.8, 0.6), 0.03, duz('#16263f', 0.9))
    for x, h, w, a, t in ((-0.30, 0.72, 0.13, 10, 'mor'), (0.02, 1.02, 0.16, -3, 'mavi'), (0.33, 0.66, 0.12, -16, 'yesil')): o = donel([(0.001, h), (w, h * 0.66), (w * 0.86, 0.0), (0.001, -0.04)], cam(t, isik=0.75, duz=True), 6); o.location = (x, -0.72, 0.16); o.rotation_euler = (0, 0, math.radians(a))
    for i in range(5): kure((-0.62 + i * 0.31, -0.78, 0.22), r.uniform(0.13, 0.18), tm, (1.2, 0.8, 1), girinti=0.12, tohum=20 + i)

@simge
def yer_dag():
    # karlı tepe, zirvede bayrak
    tm = tas(('#5b5148', '#8c7f70', '#b5a896', '#ddd3c2')); kr = duz('#f4faff', 0.6, 0.1, 0.4)
    for x, y, w, h, z in ((-0.46, -0.8, 0.62, 1.05, -0.2), (0.52, -0.8, 0.55, 0.85, -0.15), (0.04, -0.8, 0.82, 1.62, 0.0)):
        for m, a, b, k in ((tm, 0.0, 1.0, 1.0), (kr, 0.60, 1.03, 1.10)): o = donel([(0.001, h * b)] + [(w * (1 - t) * k * (1 + 0.07 * math.sin(t * 17 + x * 9)), h * t) for t in np.linspace(b - 0.06, a, 12)] + [(0.001, h * a)], m, 9); o.location = (x, y, z); yumusak_aci(o, 50)
    boru([(0.04, 0.78, 0.05), (0.04, 1.42, 0.05)], 0.030, ahsap('koyu', 'y'), n=12); levha([(0, 0), (0.50, 0.15), (0, 0.32)], 0.04, kumas(('#a8261f', '#e2483a', '#ff8a70')), 0.012, yer=(0.06, 1.08, 0.05)); ym = yosun_m()
    for x in (-0.78, -0.3, 0.3, 0.78): kure((x, -0.80, 0.42), 0.20, ym, (1.3, 0.7, 1), girinti=0.2, tohum=x)
    bak(6, 0)

@simge
def yer_kapi():
    # taş halka kapı, içinde yıldızlı gök ve halkalı gezegen
    n = 11; tm = tas(('#6b5f7d', '#978bab', '#beb3cc', '#e6def0'))
    for i in range(n): a = math.radians(i * 360 / n + 8); kutu(0.42, 0.27, 0.34, tm, 0.06, (0.80 * math.cos(a), 0.80 * math.sin(a), 0), (0, 0, math.degrees(a) + 90), bol=5, oyn=0.03, tohum=i)
    yukselti(lambda x, y: sd_cember(x, y, 0.70), lambda x, y, d: 0 * x - 0.08, (-0.72, -0.72, 0.72, 0.72), 0.02, duz('#1c1f56', 0.7, 0, 0, 0.35)); r = np.random.RandomState(3)
    for i in range(16): a, q = r.uniform(0, 6.28), 0.62 * math.sqrt(r.uniform(0, 1)); kure((q * math.cos(a), q * math.sin(a), -0.05), r.uniform(0.012, 0.028), duz('#fff6c8', 0.5, 0, 0, 1.2), seg=10)
    kure((0.02, 0.0, 0.50), 0.32, cam('turuncu', isik=0.5)); o = boru([(0.52 * math.cos(a), 0.52 * math.sin(a), 0) for a in np.linspace(0, 2 * math.pi, 40, endpoint=False)], 0.045, duz('#ffe0a0', 0.5, 0.2, 0, 0.3), n=90, kapali=True); o.location = (0.02, 0, 0.50); o.rotation_euler = (math.radians(-68), math.radians(16), 0)

@simge
def yer_davul():
    # ada davulu: ahşap gövde, deri yüz, halat gergi
    donel(prof_yumusat([(0.001, 0.52), (0.72, 0.52), (0.78, 0.44), (0.70, 0.0), (0.56, -0.56), (0.60, -0.70), (0.001, -0.70)], 0.05), ahsap('kiremit', 'y', olcek=0.9), 90); donel(prof_yumusat([(0.001, 0.60), (0.66, 0.60), (0.74, 0.55), (0.76, 0.44)], 0.03), deri(('#b98a56', '#e3c08c', '#f8e3bd')), 90); hm = halat_m()
    halat([(0.785 * math.cos(a), 0.43, 0.785 * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 60, endpoint=False)], 0.050, hm, kapali=True); halat([(0.605 * math.cos(a), -0.58, 0.605 * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 60, endpoint=False)], 0.045, hm, kapali=True)
    for i in range(14): a, b = 2 * math.pi * i / 14, 2 * math.pi * (i + 0.5) / 14; halat([(0.78 * math.cos(a), 0.42, 0.78 * math.sin(a)), (0.61 * math.cos(b), -0.56, 0.61 * math.sin(b))], 0.022, hm, egri=False); halat([(0.61 * math.cos(b), -0.56, 0.61 * math.sin(b)), (0.78 * math.cos(2 * b - a), 0.42, 0.78 * math.sin(2 * b - a))], 0.022, hm, egri=False)
    for s in (-1, 1): boru([(s * 0.92, 1.20, 0.2), (s * 0.18, 0.70, 0.25)], 0.055, ahsap('acik', olcek=1.2), n=20); kure((s * 0.18, 0.70, 0.25), 0.13, kumas(('#a8261f', '#e2483a', '#ff8a70')))
    bak(28, 0)

@simge
def yer_fener():
    # deniz feneri: kırmızı beyaz kuşaklar, cam lamba, kaya dip
    for i in range(5): y0, y1 = -0.75 + i * 0.30, -0.45 + i * 0.30; r0, r1 = 0.40 - i * 0.034, 0.40 - (i + 1) * 0.034; donel([(0.001, y0), (r0, y0), (r1, y1), (0.001, y1)], duz('#d9463a' if i % 2 == 0 else '#fdf3e2', 0.6, 0.15), 60)
    donel(prof_yumusat([(0.001, 0.76), (0.34, 0.76), (0.36, 0.84), (0.001, 0.86)], 0.02), ahsap('koyu'), 60); donel([(0.001, 0.86), (0.17, 0.86), (0.17, 1.14), (0.001, 1.14)], cam('turuncu', isik=1.1), 40); donel(prof_yumusat([(0.001, 1.46), (0.05, 1.36), (0.28, 1.16), (0.27, 1.12), (0.001, 1.12)], 0.02), duz('#b8322a', 0.5, 0.2), 60); kure((0, 1.48, 0), 0.055, pirinc())
    for i in range(12): a = 2 * math.pi * i / 12; boru([(0.33 * math.cos(a), 0.84, 0.33 * math.sin(a)), (0.33 * math.cos(a), 1.00, 0.33 * math.sin(a))], 0.012, pirinc(), n=6, na=8)
    boru([(0.33 * math.cos(a), 1.00, 0.33 * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 40, endpoint=False)], 0.016, pirinc(), n=80, kapali=True); kutu(0.18, 0.30, 0.05, ahsap('koyu', 'y'), 0.04, (0, -0.60, 0.385)); tm = tas(('#4c5560', '#7d8893', '#a9b3ba', '#d3d9dc'))
    for i in range(8): a = i * 0.8; kure((0.52 * math.cos(a), -0.80, 0.40 * math.sin(a)), 0.24, tm, (1.1, 0.75, 1), (0, i * 40, 0), girinti=0.14, tohum=i)
    bak(10, 0)

if __name__ == '__main__':
    ar = sys.argv[1:]; kur = '--kur' in ar; ad = [a for a in ar if not a.startswith('--')] or list(S)
    for a in ad:
        try:
            sahne(256, 256, ust=3, ornek=48); S[a](); otur(0.955); A = cek(a, 256, 256, kesk=0.7, doygun=1.06); kb = yaz(A, os.path.join(CIK, a + '.png'), 90); log('   ', a, '%.0f KB' % kb)
            if kur: yaz(A, os.path.join(HEDEF, a + '.png'), 90)
        except Exception as e:
            import traceback; log('HATA', a, repr(e)[:160], traceback.format_exc().strip().splitlines()[-3:][0][:160])
