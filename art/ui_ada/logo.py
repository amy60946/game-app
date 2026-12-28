# "leikki Oyun" yazı logosu (1400 × 620, saydam): oyma ahşap çerçeve içinde deniz camı harfler, yanında Seki, altta dalga + kum,
# palmiye yaprağı, çiçek ve "Pofi Adası" levhası. Yazı tipi oyunun Baloo 2 ExtraBold'u (Resources/Fonts), harfler ondan 3B çıkar.
# "leikki" markanın kendi harfleri (art/icons/leikki/leikki-yazi.svg; Oguz, 28 Aralık 2026): biçimi bozulmaz, yalnız araları açılır.
#   <bpy'li python> -I art/ui_ada/logo.py [çıktı.png] [ornek=96] [ust=2]      (24 Aralık 2026: ilk arkadaş Seki; kim=pet_13_yavru → Okti)
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
ARG = [a for a in sys.argv[1:] if a != '--']; AY = dict(a.split('=', 1) for a in ARG if '=' in a); CIKTI = next((a for a in ARG if '=' not in a), None)
from takim import *
FONT = os.path.join(RES, 'Fonts', 'Baloo2-ExtraBold.ttf'); OUT = CIKTI or os.path.join(RES, 'Art', 'logo.png')

# ------------------------------------------------------------------ harf hatları
_yazi = {}
def harf(c, n=10):
    """Harfin dış hatları (birim: büyük harf boyu, taban çizgisi y = 0) + ilerleme payı."""
    if c in _yazi: return _yazi[c]
    f = bpy.data.fonts.get('Baloo') or bpy.data.fonts.load(FONT); f.name = 'Baloo'
    def egri(t):
        cu = bpy.data.curves.new('h', 'FONT'); cu.body = t; cu.font = f; cu.size = 1.0; o = bul(bpy.data.objects.new('h', cu)); bpy.context.view_layer.update(); k = o.to_curve(bpy.context.evaluated_depsgraph_get()); L = []
        for s in k.splines:
            P = [(np.array(q.handle_left[:2]), np.array(q.co[:2]), np.array(q.handle_right[:2])) for q in s.bezier_points]; H = []
            for i in range(len(P)):
                a, b, c_, d = P[i][1], P[i][2], P[(i + 1) % len(P)][0], P[(i + 1) % len(P)][1]; duz_ = np.linalg.norm((b - a) - (d - a) / 3) < 1e-3 and np.linalg.norm((c_ - a) - (d - a) * 2 / 3) < 1e-3
                for t in np.linspace(0, 1, 2 if duz_ else n)[:-1]: H.append((1 - t) ** 3 * a + 3 * (1 - t) ** 2 * t * b + 3 * (1 - t) * t * t * c_ + t ** 3 * d)
            L.append(np.array(H))
        o.to_curve_clear(); bpy.data.objects.remove(o); return L
    if 'olcu' not in _yazi: _yazi['olcu'] = 1.; q = np.vstack(egri('M')); _yazi['olcu'] = q[:, 1].max() - q[:, 1].min()
    k_ = _yazi['olcu']; L = [p / k_ for p in egri(c)]; xm = lambda Q: max(p[:, 0].max() for p in Q); tek = egri('I'); gen = (xm(egri(c + 'I')) - xm(tek)) / k_ if L else .36
    _yazi[c] = (L, gen); return _yazi[c]

def marka(yol, n=10):
    """Marka yazısının harfleri (svg: M, L, C, A, Z): soldan sağa [(hatlar, sol, sağ)], birim = "l" boyu, taban çizgisi y = 0, y yukarı."""
    import re
    d = re.search(r' d="([^"]+)"', open(yol, encoding='utf-8').read()).group(1); K = re.findall(r'[MLCAZ]|-?\d*\.?\d+(?:e-?\d+)?', d); H = []; i = 0; k = ''; p = []
    def al(m): nonlocal i; v = [float(x) for x in K[i:i + m]]; i += m; return v
    while i < len(K):
        if K[i].isalpha(): k = K[i]; i += 1
        if k == 'Z': H.append(np.array(p)); p = []; continue
        if k == 'M': p = [np.array(al(2))]; k = 'L'; continue
        a = p[-1]
        if k == 'L': p.append(np.array(al(2)))
        elif k == 'C': v = np.array(al(6)).reshape(3, 2); p += [(1 - t) ** 3 * a + 3 * (1 - t) ** 2 * t * v[0] + 3 * (1 - t) * t * t * v[1] + t ** 3 * v[2] for t in np.linspace(0, 1, n)[1:]]
        elif k == 'A':                                          # daire yayı (rx = ry): i noktası
            r, _, _, buyuk, yon, x, y = al(7); b = np.array([x, y]); o = (a + b) / 2; u = b - a; c = np.linalg.norm(u); r = max(r, c / 2); h = math.sqrt(max(r * r - c * c / 4, 0)) * (1 if buyuk != yon else -1); m = o + h * np.array([-u[1], u[0]]) / c
            q, s = (math.atan2(*(z - m)[::-1]) for z in (a, b)); s += 2 * math.pi * ((1 if yon else 0) - (0 if yon else 1)) if (s <= q) == bool(yon) else 0; p += [m + r * np.array([math.cos(w), math.sin(w)]) for w in np.linspace(q, s, 4 * n)[1:]]
    H = [q[np.r_[True, np.linalg.norm(np.diff(q, axis=0), axis=1) > 1e-6]] for q in H]; H = [q[:-1] if np.linalg.norm(q[0] - q[-1]) < 1e-6 else q for q in H]; G_ = []
    for q in sorted(H, key=lambda q: q[:, 0].min()):            # yatayda çakışan hatlar aynı harf: gövde + nokta, dış + iç
        if G_ and q[:, 0].min() < G_[-1][2] - 1: G_[-1][0].append(q); G_[-1][2] = max(G_[-1][2], q[:, 0].max())
        else: G_.append([[q], q[:, 0].min(), q[:, 0].max()])
    b = -min(q[:, 1].min() for q in G_[0][0]); return [([q * (1, -1) / b for q in L], x0 / b, x1 / b) for L, x0, x1 in G_]

def dizi_marka(yol, em, cx, taban, yay=0., ara=0.0):
    """Marka harflerini kendi aralıkları + ara ile yaya dizer; dizi() ile aynı çıktı."""
    G_ = marka(yol); W = (G_[-1][2] - G_[0][1]) * em + ara * (len(G_) - 1); O = []
    for i, (L, x0, x1) in enumerate(G_):
        orta = (x0 + x1) / 2; xm = cx - W / 2 + (orta - G_[0][1]) * em + ara * i; u = (xm - cx) / (W / 2); a = math.atan(-2 * yay * u / (W / 2)) * .85; r = np.array([[math.cos(a), -math.sin(a)], [math.sin(a), math.cos(a)]])
        O.append(('leikki'[i], [((q - (orta, 0)) * em) @ r.T + (xm, taban + yay * (1 - u * u)) for q in L]))
    return O, W

def alan(p): return .5 * np.sum(p[:, 0] * np.roll(p[:, 1], -1) - np.roll(p[:, 0], -1) * p[:, 1])

def icinde(p, X, Y):
    ic = np.zeros(np.shape(X), bool)
    for (ax, ay), (bx, by) in zip(p, np.roll(p, -1, 0)): e = by - ay; ic ^= ((ay > Y) != (by > Y)) & (X < (bx - ax) * (Y - ay) / (e if abs(e) > 1e-12 else 1e-12) + ax)
    return ic

def sd_harf(L, X, Y, dolu=False):
    """Harf için işaretli uzaklık: üst üste binen hatların GERÇEK birleşimi (içte kalan kenarlar atılır), ters yönlü hatlar delik (dolu: delik yok sayılır)."""
    yon = np.sign(alan(max(L, key=lambda p: abs(alan(p))))); dis = [p for p in L if np.sign(alan(p)) == yon]; de = [] if dolu else [p for p in L if np.sign(alan(p)) != yon]; K_ = []
    for i, p in enumerate(dis + de):
        a, b = p, np.roll(p, -1, 0); n = np.maximum(1, np.ceil(np.linalg.norm(b - a, axis=1) / .012).astype(int)); q = np.concatenate([a[k] + (b[k] - a[k]) * (np.arange(m) / m)[:, None] for k, m in enumerate(n)]); r = np.roll(q, -1, 0); o = (q + r) / 2; at = np.zeros(len(q), bool)
        for k, z in enumerate(dis):
            if k != i and i < len(dis): at |= icinde(z, o[:, 0], o[:, 1])
        K_.append(np.hstack([q, r])[~at])
    ic = np.any([icinde(p, X, Y) for p in dis], 0)
    for p in de: ic &= ~icinde(p, X, Y)
    d2 = np.full(X.shape, 1e9)
    for ax, ay, bx, by in np.vstack(K_): ex, ey = bx - ax, by - ay; wx, wy = X - ax, Y - ay; t = np.clip((wx * ex + wy * ey) / max(ex * ex + ey * ey, 1e-12), 0, 1); d2 = np.minimum(d2, (wx - ex * t) ** 2 + (wy - ey * t) ** 2)
    d = np.sqrt(d2); return np.where(ic, -d, d)

def dizi(metin, em, cx, taban, yay=0., sx=1.0, ara=0.0, zip_=()):
    """Harfleri yaya dizer: [(harf hatları, dönüşüm (x, y, açı))]. yay: ortanın yükselmesi."""
    G_ = [harf(c)[1] * em * sx + ara for c in metin]; W = sum(G_) - ara; x = cx - W / 2; O = []
    for i, (c, g) in enumerate(zip(metin, G_)):
        xm = x + (g - ara) / 2; u = (xm - cx) / (W / 2); y = taban + yay * (1 - u * u) + (zip_[i] if i < len(zip_) else 0); a = math.atan(-2 * yay * u / (W / 2)) * .85
        Q = []
        for p in harf(c)[0]:
            q = p * em * np.array([sx, 1.]) - np.array([(g - ara) / 2, 0]); r = np.array([[math.cos(a), -math.sin(a)], [math.sin(a), math.cos(a)]]); Q.append(q @ r.T + (xm, y))
        O.append((c, Q)); x += g
    return O, W

# ------------------------------------------------------------------ parçalar
def palmiye_dali(kok, aci, L, mat, mr, z=0., kiv=.5, n=15, tohum=0):
    """Palmiye yaprağı: kavisli damar + iki yanda sarkan şerit yaprakçıklar."""
    R = np.random.default_rng(tohum); a = math.radians(aci); d = np.array([math.cos(a), math.sin(a)]); s_ = -1 if d[0] > 0 else 1; pts = []
    for t in np.linspace(0, 1, 24): b = a + s_ * kiv * t * t * 1.1; pts.append(np.array([kok[0], kok[1], z]) + np.array([d[0], d[1], 0]) * L * t + np.array([0, -kiv * L * .55 * t * t, .10 * math.sin(math.pi * t)]))
    P = np.array(pts); boru([tuple(p) for p in P], lambda t: .022 * L * (1.15 - t), mr, n=60)
    for i in range(n):
        t = .14 + .86 * i / (n - 1); p = np.array([np.interp(t, np.linspace(0, 1, 24), P[:, k]) for k in range(3)]); q = np.array([np.interp(min(1, t + .03), np.linspace(0, 1, 24), P[:, k]) for k in range(3)]) - np.array([np.interp(max(0, t - .03), np.linspace(0, 1, 24), P[:, k]) for k in range(3)]); yon = math.degrees(math.atan2(q[1], q[0])); l = L * (.46 * math.sin(math.pi * min(1, .20 + t * .72)) ** .8 + .05)
        for y in (-1, 1):
            if i == n - 1 and y > 0: continue
            yaprak(l, l * .15, mat, tuple(p + (0, 0, .012 * y)), (R.uniform(-4, 6), R.uniform(-10, 10), yon - 90 + y * (58 - 34 * t) + R.uniform(-4, 4)), kiv=.32, kat=.35, nu=30, nv=11)

def cicek(x, y, z, r, renk, aci=0, tohum=0):
    """Beş taç yapraklı ada çiçeği (ebegümeci): dalgalı kenar, koyu boğaz, sarı uzun dişicik."""
    m, g = new_mat('tac'); t = g.attr('t'); s = g.math('ABSOLUTE', g.attr('s')); d = g.rng(g.math('FRACT', g.math('MULTIPLY', s, 4.)), .0, .25, .35, 0.); c = g.ramp(t, [(0., renk[0]), (.32, renk[1]), (.75, renk[2]), (1., renk[3])]); g.out(g.mix(d, c, renk[1]), .5); g.b.inputs['Subsurface Weight'].default_value = .2; g.b.inputs['Subsurface Scale'].default_value = .05
    for i in range(5):
        T, S_ = np.meshgrid(np.linspace(0, 1, 30), np.linspace(-1, 1, 21), indexing='ij'); w = r * .62 * np.sin(np.pi * np.clip(T, 0, 1) ** .8 * .80 + .10) ** .8; P = np.stack([S_ * w, r * T * (1 + .03 * np.cos(S_ * 9)), .22 * r * T ** 1.5 + .06 * r * np.sin(S_ * 7 + i) * T - .10 * r * S_ ** 2 * T + .012 * i], -1); o = izgara(P, m, {'t': T, 's': S_}); o.location = (x, y, z); o.rotation_euler = (0, 0, math.radians(aci + i * 72))
    sari = duz('#ffd23c', .5); boru([(x, y, z + .04 * r), (x + .10 * r, y + .16 * r, z + .40 * r), (x + .24 * r, y + .34 * r, z + .66 * r)], .045 * r, sari)
    R = np.random.default_rng(tohum)
    for k in range(14): t = R.uniform(.45, 1.); kure((x + .24 * r * t + R.normal(0, .035 * r), y + .34 * r * t + R.normal(0, .035 * r), z + .66 * r * t + .03 * r), .045 * r, sari, seg=12)

def main():
    B = 2.07; sc = sahne(1400, 620, B, ornek=int(AY.get('ornek', 96)), ust=int(AY.get('ust', 2))); isl = sc.collection
    # --------------------------------------------- harfler
    em, sx = .570, 1.13; ust_, W1 = dizi_marka(os.path.join(HERE, '..', 'icons', 'leikki', 'leikki-yazi.svg'), float(AY.get('lh', .545)), float(AY.get('lx', -.175)), float(AY.get('ly', .225)), .045, float(AY.get('la', .088))); alt_, W2 = dizi('Oyun', em, -.10, -.395, .040, sx, .030); H = ust_ + alt_; log('satır genişlikleri', round(W1, 2), round(W2, 2))
    kut = (-2.05, -.95, 1.75, 1.0)
    h = .0056; onb = {}
    def SD(X, Y, dolu=False):
        k = (X.shape, float(X.flat[0]), float(Y.flat[0]), float(X.flat[-1]), dolu)
        if k not in onb:
            q = np.full(X.shape, 1e9)
            for c, L in H: q = np.minimum(q, sd_harf(L, X, Y, dolu))
            onb[k] = q
        return onb[k]
    pay = .074
    def cev(X, Y): return SD(X, Y) - pay
    koyu = ahsap('koyu', 'x', 1.6, tohum=2, cila=.15); bal = ahsap('bal', 'x', 1.5, tohum=5, cila=.22)
    yukselti(lambda X, Y: SD(X, Y, True) - (pay + .046), lambda X, Y, d: -.05 + yuv(d, .05), (kut[0] - .05, kut[1] - .05, kut[2] + .05, kut[3] + .02), h, koyu, etek=.16, ad='taban')
    def zc(X, Y, d): e = np.clip(np.minimum(d, np.maximum(SD(X, Y) + .004, 0)) / .036, 0, 1); return .045 + .095 * np.sqrt(np.clip(1 - (1 - e) ** 2, 0, 1)) - .10 * (SD(X, Y) < -.004)
    yukselti(cev, zc, kut, h, bal, {'aydin': lambda X, Y, d: np.clip(.75 - np.minimum(d, np.maximum(SD(X, Y), 0)) / .02, -1, .75) * .35 - .9 * ss(.012, .0, SD(X, Y))}, etek=.12, ad='cerceve')
    renk = dict(zip(range(len(H)), ['deniz'] * len(ust_) + ['bal'] * len(alt_))); TON = {'deniz': ('#056a98', '#12a6d6', '#4fd4ee', '#d2fbff'), 'bal': ('#d06a04', '#f79a10', '#ffc62e', '#fff0a0')}
    for i, (c, L) in enumerate(H):
        P = np.vstack(L); b = (P[:, 0].min() - .02, P[:, 1].min() - .02, P[:, 0].max() + .02, P[:, 1].max() + .02); m = cam(TON[renk[i]], .34, 1.4, puruz=.20, tohum=i * 1.7)
        yukselti(lambda X, Y, L=L: sd_harf(L, X, Y) + .004, lambda X, Y, d: .050 + 1.45 * yuv(d, .062), b, .0048, m, {'ic': lambda X, Y, d: np.clip(d / .10, 0, 1), 'aydin': lambda X, Y, d: .10 * ss(.02, .09, d)}, etek=.05, ad='harf'); md = bpy.context.scene.objects[-1].modifiers.new('s', 'SMOOTH'); md.factor = .5; md.iterations = 34
    log('harfler')
    # --------------------------------------------- Okti: sağda, kumda; bir eli harfte
    kok = OR.okti('idle', 1, float(AY.get('oh', 1.27)), (0, 0, 0), yaw=float(AY.get('oyaw', -10)), kim=AY.get('kim', 'pet_15'), pose=dict(RightArm=(0, float(AY.get('sag', 96)), 0), LeftArm=(0, float(AY.get('sol', -20)), 0), Head=(-2, 0, 6))); kok = kok[0] if isinstance(kok, tuple) else kok; e = bul(bpy.data.objects.new('oktiy', None)); kok.parent = e; e.rotation_euler = (math.radians(-90 + 6), 0, math.radians(-4)); e.location = (float(AY.get('ox', 1.58)), float(AY.get('oy', -.850)), float(AY.get('oz', .10))); bpy.context.view_layer.update()
    for o in bpy.data.objects:                               # yeni Okti (24 Aralık): gülen ağız yüz biçiminden
        if o.type == 'MESH' and o.data.shape_keys and 'awG' in o.data.shape_keys.key_blocks: o.data.shape_keys.key_blocks['awG'].value = float(AY.get('gul', .35))
    log('Okti')
    # --------------------------------------------- dalga ve kum
    def bant(f, y0, x0, x1):
        def sd(X, Y): alt_y = y0 + .07 * np.clip(np.abs(X) / 2.2, 0, 1) ** 3; return np.maximum(np.maximum(Y - f(X), alt_y - Y), np.maximum(x0 - X, X - x1))      # alt kenar uçlara doğru hafif kalkar
        return sd
    uc = lambda X, a, b: np.clip(np.minimum((X - a), (b - X)) / .55, 0, 1) ** .55
    f1 = lambda X: -1.02 + uc(X, -2.20, 2.20) * (.56 + .085 * np.abs(np.sin(X * 3.3 + .5)) ** .8 * 1.2); f2 = lambda X: -1.02 + uc(X, -2.16, 2.16) * (.38 + .10 * np.abs(np.sin(X * 2.7 + 1.9)) ** .8); f3 = lambda X: -1.0 + uc(X, -2.1, 2.1) * (.19 + .04 * np.sin(X * 2.1 + .6) + .025 * np.sin(X * 5.3) + .10 * np.exp(-((X - 1.60) / .34) ** 2))
    for f, z, r, ton in ((f1, -.42, .07, 'deniz'), (f2, -.26, .07, 'turkuaz')):
        yukselti(bant(f, -.965, -2.20, 2.20), lambda X, Y, d, z=z, r=r: z + yuv(d, r) + .02 * np.sin(X * 9 + Y * 14), (-2.24, -.99, 2.24, -.2), .009, cam({'deniz': ('#0a5f94', '#1d90c8', '#57c4e6', '#c8f6fb'), 'turkuaz': ('#078088', '#1fb4b0', '#6fdcd0', '#dcfff2')}[ton], .30, 1.2), etek=.1, ad='dalga')
        kp = duz('#fbfeff', .6, .1, .2, .42); xs_ = np.linspace(-2.10, 2.10, 900); R = np.random.default_rng(int(-z * 100)); PP = []
        for x in xs_:
            if abs(x) > 2.03: continue
            y = float(f(np.array(x))) - .006; q = .006 + .013 * R.random() ** 2; kure((x, y - abs(R.normal(0, .010)), z + r * .92), q, kp, (1.5, .9, .6), seg=10)
    kum = tas(('#c08a48', '#e6bc7c', '#f6dba4', '#fff0ca')); yukselti(bant(f3, -.975, -2.1, 2.1), lambda X, Y, d: -.08 + .8 * yuv(d, .10) + .012 * np.sin(Y * 60 + 3 * np.sin(X * 3)), (-2.14, -.99, 2.14, -.5), .008, kum, etek=.2, ad='kum')
    f4 = lambda X: -1.0 + .148 * np.clip(np.sin(np.pi * np.clip((X - 1.02) / 1.08, 0, 1)), 0, 1) ** .42 + .007 * np.sin(X * 11); yukselti(lambda X, Y: np.maximum(np.maximum(Y - f4(X), -.975 + .07 * np.clip(np.abs(X) / 2.2, 0, 1) ** 3 - Y), np.maximum(1.02 - X, X - 2.10)), lambda X, Y, d: .32 + .7 * yuv(d, .06) + .012 * np.sin(Y * 60 + 3 * np.sin(X * 3)), (1.0, -.99, 2.12, -.82), .006, kum, etek=.4, ad='kum_on')      # ayakları hafifçe gömen ön kum
    dy = levha([yumusat(yildiz_yolu(.092, .045), .016)], .05, duz('#ff7a52', .6, .1, .1, .5, 40.), .018, kubbe=.03, kub_r=.05, vok=.004, yer=(-1.02, -.885, .10), don=(0, 0, 14)); [kure((x, y, .02), r, tas(c), (1.2, .85, .8), girinti=.1, tohum=i) for i, (x, y, r, c) in enumerate(((-.80, -.915, .030, ('#7c8790', '#aab4ba', '#cfd8dc', '#eef3f4')), (-1.24, -.905, .022, ('#b9866a', '#e0b79c', '#f2d6c2', '#fff0e4')), (1.98, -.905, .026, ('#7c8790', '#aab4ba', '#cfd8dc', '#eef3f4'))))]; log('deniz')
    # --------------------------------------------- palmiye dalları + çiçek + yıldız + kabuk
    ym = yaprak_m(('#1f7a2c', '#4fb53a', '#b6e65a')); ym2 = yaprak_m(('#176033', '#3a9a3c', '#8fd050')); yr = duz('#8fbf48', .5, .1)
    for (kx, ky), a, L_, z, k, m in (((-1.40, .30), 126, .64, -.34, .35, ym2), ((-1.37, .26), 164, .70, -.28, .45, ym), ((-1.35, .20), 200, .64, -.36, .35, ym2)): palmiye_dali((kx, ky), a, L_, m, yr, z, k, tohum=int(a))
    cicek(-1.56, -.36, .22, .25, ('#8a0f3c', '#e8356c', '#ff7d9c', '#ffd0d4'), 14, 1); cicek(-1.82, -.62, .10, .16, ('#b85a00', '#ff9a2a', '#ffd06a', '#fff3c8'), 40, 2)
    for x, y, a, l in ((-1.76, -.30, 62, .28), (-1.36, -.58, 215, .26), (-1.70, -.64, 160, .24)): yaprak(l, l * .30, ym, (x, y, .06), (12, 0, a), kiv=.3)
    # --------------------------------------------- "Pofi Adası" levhası
    px, py = float(AY.get('px', .46)), -.800; pw, ph = .735, .140; ton = ahsap('acik', 'x', 2.0, budak=((-.50, .03, .03),), tohum=9, cila=.2)
    R = np.random.default_rng(5); t = np.linspace(-1, 1, 26); ky = [(pw * s, ph + .010 * math.sin(s * 9)) for s in t] + [(-pw * s, -ph + .010 * math.sin(s * 7 + 1)) for s in t]; ky[25] = (pw * .985, ph * .8); ky[0] = (-pw * .985, ph * .8); lev = levha([yumusat(ky, .05)], .10, ton, .025); g_ = [lev]
    LT, WT = dizi('Pofi Adası', .158, 0, -.078, 0, 1.04, .006); km = ahsap('koyu', 'x', 3.0, tohum=4, cila=.1)
    for c, L in LT:
        if L: P = np.vstack(L); g_.append(yukselti(lambda X, Y, L=L: sd_harf(L, X, Y), lambda X, Y, d: .048 + yuv(d, .014), (P[:, 0].min() - .01, P[:, 1].min() - .01, P[:, 0].max() + .01, P[:, 1].max() + .01), .0026, km, etek=.012, ad='lh'))
    pr = pirinc(); g_ += [civi(-pw + .042, .0, .05, .019, pr), civi(pw - .042, 0, .05, .019, pr)]; e = grup(g_, (0, 0, -2.5), (px, py, .30)); log('levha', round(WT, 2))
    hm = halat_m()
    for s in (-1, 1): x = px + s * (pw - .16); boru_y = py + ph - .02 - s * .02; halat([(x, boru_y, .36), (x + .01 * s, boru_y + .06, .33), (x, boru_y + .20, .10)], .017, hm)
    A = cek('logo', 1400, 620, kesk=.5, doygun=1.04); al = A[..., 3]; yy, xx = np.where(al > .02); log('kutu', xx.min(), xx.max(), yy.min(), yy.max()); log('%.0f KB' % yaz(A, OUT, 700), OUT)
main()
