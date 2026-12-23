# "Okti'nin masası": Görevler, Defter, Ayarlar ve Posta sayfalarının fonu + koleksiyon gözü (hepsi kodla, dış dosya yok).
#   <bpy'li python> art/ui_ada/masa.py [masa|slot|hepsi] [boy=2048] [ornek=48] [ust=2] [--kur] [--olc]
#   masa → Resources/Art/page_desk.jpg (2048 × 1152) · slot → Resources/UI/slot_case.png (512 × 512, saydam)
#   Süre (Apple GPU): masa ~80 sn, slot ~17 sn. Taslak: masa boy=1024 ornek=20 ust=1 (~10 sn).
#   Ara dosyalar UI_TMP'ye; --kur oyuna yazar; --olc yalnız orta alan denetimi (eşya taşıyor mu).
# Masa yüzü z = 0; tuval x ±1,778 · y ±1. Kamera tam tepede ama perspektifli (kenardaki eşya hafif dışa yatar).
# ORTA ALAN (yatay %14–%86 = |x| < 1,28; dikey üst %12'nin altı = y < 0,76) yalnız tahta: eşya yerleştirirken buna uy.
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from takim import *
from PIL import ImageDraw
ARG = [a for a in sys.argv[1:] if a != '--']; AY = dict(a.split('=', 1) for a in ARG if '=' in a)
KUR = '--kur' in ARG; NE = next((a for a in ARG if '=' not in a and not a.startswith('--')), 'hepsi')
BOY = int(AY.get('boy', 2048)); UST = int(AY.get('ust', 2)); ORNEK = int(AY.get('ornek', 48)); CIK = os.path.join(TMP, 'cikti'); os.makedirs(CIK, exist_ok=True)
EN, KAM = 16 / 9, 7.0

def boz(p, s, tohum=0, okt=4):
    """0 merkezli dizi gürültüsü (harita ve leke resimleri için)."""
    R = np.random.default_rng(tohum); H, W = p; o = np.zeros(p, np.float32); a = 1.0
    for k in range(okt):
        n = max(2, int(s * 2 ** k)); m = max(2, int(round(n * W / H))); g = R.normal(0, 1, (n + 1, m + 1)).astype(np.float32); o += a * np.asarray(Image.fromarray(g).resize((W, H), Image.BICUBIC)); a *= .5
    return o / 1.9

def resim(A, ad, veri=False):
    """numpy (H, W, 3) 0..1 → Blender resmi."""
    y = os.path.join(TMP, 'ham', ad + '.png'); os.makedirs(os.path.dirname(y), exist_ok=True); Image.fromarray((np.clip(A, 0, 1) * 255 + .5).astype(np.uint8)).save(y); i = bpy.data.images.load(y)
    if veri: i.colorspace_settings.name = 'Non-Color'
    return i

def doku(g, img, vec):
    t = g.n.new('ShaderNodeTexImage'); t.image = img; t.extension = 'EXTEND'; t.interpolation = 'Cubic'; g.l.new(vec, t.inputs['Vector']); return t.outputs['Color']

def birles(g, *a):
    c = g.n.new('ShaderNodeCombineXYZ'); [g._in(c.inputs[i], q) for i, q in enumerate(a)]; return c.outputs[0]

# ================================================================== tahta

TAHTA = [(-1.20, -.735, .03, .42, .060), (-.735, -.315, -.05, .16, -.105), (-.315, .165, .06, .30, .090), (.165, .565, -.03, .22, -.075), (.565, 1.20, .05, .34, .080)]      # (alt, üst, öz kayması, öz derinliği, eğim)
BUDAK = [(-1.03, -.560, .030), (.86, -.075, .034), (-.55, .845, .032), (.42, -.92, .026)]

def izler():
    """Yıpranma resmi: R = koyu çizik, G = açık çizik, B = leke (mürekkep damlası, bardak halkası)."""
    W, H = 2048, 1152; R = np.random.default_rng(12); L = [Image.new('L', (W, H), 0) for _ in range(3)]; D = [ImageDraw.Draw(q) for q in L]
    for k in range(115):
        x, y = R.uniform(0, W), R.uniform(0, H); a = R.normal(0, .55); l = R.uniform(18, 150) * (1 if R.random() < .85 else 1.9); e = R.uniform(-.25, .25); t = np.linspace(0, 1, 14); p = [(x + l * q * math.cos(a + e * q), y + l * q * math.sin(a + e * q)) for q in t]; D[k % 2].line(p, fill=int(R.uniform(60, 190)), width=1 if R.random() < .8 else 2)
    px = lambda x, y: ((x / EN + 1) / 2 * W, (1 - y) / 2 * H)
    for x, y, r in ((1.36, .115, 6.0), (1.395, .150, 3.0), (1.335, .165, 2.2), (1.375, .062, 1.8), (1.47, .20, 3.6)): X, Y = px(x, y); D[2].ellipse((X - r, Y - r * .92, X + r, Y + r * .92), fill=235)
    B = [np.asarray(q.filter(ImageFilter.GaussianBlur(s)), np.float32) / 255 for q, s in zip(L, (.7, .7, .8))]; return np.stack(B, -1)

def masa_ahsap():
    """Bal–ceviz tahta: kütükten boyuna kesilmiş gibi (öz ekseni tahtaya eğik → kemer kemer yıl çizgisi), budak, gözenek, çizik."""
    m, g = new_mat('masa'); p = g.obj(); x, y, z = g.xyz(p); th = g.attr('tohum'); M_, A_, S_ = (lambda a, b: g.math('MULTIPLY', a, b)), (lambda a, b: g.math('ADD', a, b)), (lambda a, b: g.math('SUBTRACT', a, b))
    xs = A_(x, M_(th, 5.3)); q = birles(g, M_(xs, .55), y, th); n1 = g.noise(q, 2.2, 3, .5); n2 = g.noise(birles(g, xs, M_(th, 3.1), 0.0), .85, 2, .5); n3 = g.noise(birles(g, M_(xs, 1.4), M_(y, 7.0), th), 2.0, 3, .55)
    dv = A_(S_(y, g.attr('oz')), M_(S_(n1, .5), .075)); dw = A_(A_(g.attr('der'), M_(x, g.attr('egim'))), M_(S_(n2, .5), .30)); r = g.math('SQRT', A_(M_(dv, dv), M_(dw, dw))); kd = 0.0
    for bx, by, br in BUDAK:
        dx, dy = M_(S_(x, bx), .50), S_(y, by); dd = g.math('SQRT', A_(M_(dx, dx), M_(dy, dy))); dd = A_(dd, M_(S_(n3, .5), .016)); r = A_(r, M_(g.math('POWER', 2.718, M_(g.math('POWER', g.math('DIVIDE', dd, br * 1.9), 2.0), -1.0)), br * 3.4)); kd = A_(kd, A_(M_(g.rng(dd, br * .22, br * .62, 1.0, 0.0), .75), M_(g.rng(dd, br * .5, br * 1.5, 1.0, 0.0), .32)))
    lif = g.noise(birles(g, M_(xs, 1.6), M_(y, 62.0), th), 1.0, 4, .62); s = g.math('FRACT', A_(M_(r, 40.0), A_(M_(S_(n3, .5), .60), M_(S_(lif, .5), .22)))); hal = M_(g.rng(s, .10, .93), g.rng(s, .93, 1.0, 1.0, 0.0))
    ince = g.noise(birles(g, M_(xs, 5.0), M_(y, 210.0), th), 1.0, 3, .6); goz = g.rng(g.noise(birles(g, M_(xs, 10.0), M_(y, 190.0), th), 1.0, 2, .5), .64, .76); leke = g.noise(birles(g, M_(xs, .7), M_(y, 1.5), th), 1.5, 4, .55)
    iz = g.xyz(doku(g, resim(izler(), 'masa_iz', True), birles(g, g.math('MULTIPLY_ADD', x, 1 / (2 * EN), .5), g.math('MULTIPLY_ADD', y, .5, .5), 0.0)))
    f = A_(A_(A_(.60, g.attr('ton')), A_(M_(S_(lif, .5), .42), M_(S_(ince, .5), .30))), M_(S_(leke, .5), .34)); f = S_(S_(f, M_(hal, .100)), M_(goz, .095)); f = A_(f, M_(g.attr('aydin'), .5)); f = A_(S_(f, M_(iz[0], .30)), M_(iz[1], .20))
    col = g.ramp(f, [(.10, '#402616'), (.34, '#77492a'), (.56, '#a87446'), (.76, '#c69661'), (.98, '#e2bd8c')]); col = g.mix(M_(kd, .80), col, '#3d2010'); col = g.mix(M_(iz[2], .72), col, '#1c2340')
    h = S_(A_(A_(M_(lif, .45), M_(ince, .35)), M_(hal, .30)), A_(M_(iz[0], .8), M_(goz, .30))); g.out(col, g.math('MULTIPLY_ADD', lif, .18, .42), g.bump(h, .26, .012)); b = g.b.inputs; b['Coat Weight'].default_value = .10; b['Coat Roughness'].default_value = .42; b['Specular IOR Level'].default_value = .30; return m

def tahtalar():
    m = masa_ahsap(); xs = np.linspace(-1.95, 1.95, 420)
    for i, (y0, y1, oz, der, egim) in enumerate(TAHTA):
        R = np.random.default_rng(40 + i); ara, pr = .0027, .0115; yc = (y0 + y1) / 2; e0 = y0 + ara + .0022 * fbm(xs * 2.2, xs * 0 + i, 1.0, 3, 1); e1 = y1 - ara + .0022 * fbm(xs * 2.2, xs * 0 + i + 9, 1.0, 3, 2)
        k = np.linspace(0, 1, 7); d = np.r_[pr * (1 - np.cos(k * np.pi / 2)), np.linspace(pr, 1, 14)[1:-1] * 0]; n = 40; t = np.linspace(0, 1, n); D = np.concatenate([pr * (1 - np.cos(k * np.pi / 2)), [pr * 1.8, pr * 3]])
        U = np.concatenate([D[None] + e0[:, None], e0[:, None] + (e1 - e0)[:, None] * np.linspace(.14, .86, 12)[None], e1[:, None] - D[::-1][None]], 1); kd = np.minimum(U - e0[:, None], e1[:, None] - U); q = np.clip(kd / pr, 0, 1); Z = -pr + pr * np.sqrt(1 - (1 - q) ** 2) + R.uniform(-.003, .001); X = np.repeat(xs[:, None], U.shape[1], 1)
        P = np.stack([X, U, Z], -1); P = np.concatenate([P[:, :1] - [0, 0, .05], P, P[:, -1:] - [0, 0, .05]], 1); kd = np.pad(kd, ((0, 0), (1, 1))); yp = .55 + .9 * fbm(P[..., 0] * 3, P[..., 1] * 2 + i * 5, 1.0, 3, 4); ay = .42 * np.clip(yp, 0, 1) * np.exp(-((kd - .013) / .011) ** 2) - .75 * np.exp(-(kd / .0065) ** 2)
        sb = lambda v: np.full(kd.shape, float(v)); o = izgara(P[:, ::-1], m, {'aydin': ay[:, ::-1], 'oz': sb(yc + oz), 'der': sb(der), 'egim': sb(egim), 'tohum': sb(i * 1.37 + .4), 'ton': sb((.02, -.055, .045, -.03, .015)[i])}, ad='tahta')
    kutu(4.2, 2.8, .02, duz('#2a160a', .95), 0, (0, 0, -.055)); dm = metal('#8d7350', .45, '#33261a'); cukur = duz('#25130a', .9)
    for i, (y0, y1, *_) in enumerate(TAHTA):
        for x in (-1.205, 1.205):
            for y in (y0 + .085, y1 - .085):
                if abs(y) < 1.0: R = np.random.default_rng(int((y + 2) * 1000)); c = (x + R.normal(0, .006), y + R.normal(0, .005)); donel([(.0001, .0004), (.0150, .0003)], cukur, 28, 'z').location = (*c, .0); o = donel([(.0001, .0042), (.006, .0040), (.0100, .0026), (.0118, .0002)], dm, 28, 'z'); o.location = (*c, .0)

# ================================================================== yapraklar, çiçekler

def serit_m(c, parlak=.42):
    """Şerit yaprakçık: boyuna ince lif, açık orta damar, uca doğru açılan yeşil."""
    m, g = new_mat('serit'); t, s = g.attr('t'), g.attr('s'); a = g.math('ABSOLUTE', s); li = g.math('MULTIPLY_ADD', g.math('SINE', g.math('MULTIPLY', s, 21.0)), .5, .5); f = g.math('ADD', g.math('MULTIPLY', t, .55), g.math('MULTIPLY', g.noise(g.obj(), 6, 3), .42)); f = g.math('SUBTRACT', f, g.math('MULTIPLY', li, .09)); f = g.math('ADD', f, g.math('MULTIPLY', g.attr('ton'), .30))
    col = g.ramp(f, [(.08, c[0]), (.45, c[1]), (.92, c[2])]); g.out(g.mix(g.rng(a, .05, .17, .55, 0.0), col, c[3]), parlak); b = g.b.inputs; b['Coat Weight'].default_value = .15; b['Coat Roughness'].default_value = .3; b['Subsurface Weight'].default_value = .18; b['Subsurface Scale'].default_value = .04; return m

def dal_ag(kok, aci, L, mat, mr, kiv=.3, n=18, tip='palmiye', z0=.16, z1=.012, kabar=.05, tohum=0, en=1.0):
    """Kökten aci yönüne (derece, 0 = +x) uzayan yaprak: kavisli sap + iki yanda yaprakçıklar, uçları masaya değer. tip: palmiye | egrelti."""
    R = np.random.default_rng(tohum); tt = np.linspace(0, 1, 48); an = math.radians(aci) + kiv * tt ** 1.25; adim = L / 47; px = kok[0] + np.r_[0, np.cumsum(np.cos(an[:-1]) * adim)]; py = kok[1] + np.r_[0, np.cumsum(np.sin(an[:-1]) * adim)]; pz = z1 + z0 * (1 - tt) ** 1.6 + kabar * np.sin(np.pi * np.clip(tt, 0, 1)) ** 1.2
    sr = np.r_[np.arange(0, 46, 3), 47]; boru([(a, b, c) for a, b, c in zip(px[sr], py[sr], pz[sr])], lambda t: (.0135 if tip == 'palmiye' else .008) * L * (1.12 - t) + .0012, mr, n=70, na=14); PP, FF, OT, OS, ON = [], [], [], [], []; n0 = 0; nt, ns = 18, 9; T, S = np.meshgrid(np.linspace(0, 1, nt), np.linspace(-1, 1, ns), indexing='ij'); I = np.arange(nt * ns).reshape(nt, ns); F = np.stack([I[:-1, :-1], I[:-1, 1:], I[1:, 1:], I[1:, :-1]], -1).reshape(-1, 4)
    for i in range(n):
        u = i / (n - 1); t = .10 + .895 * u ** .94
        for yan in (-1, 1):
            if i == n - 1 and yan > 0: continue
            p = [np.interp(t, tt, q) for q in (px, py, pz)]; a0 = np.interp(t, tt, an)
            if tip == 'palmiye': l = L * (.50 * math.sin(math.pi * (.20 + .74 * t)) ** .8 + .03) * R.uniform(.92, 1.06); w = .034 * en * L * (1.08 - .55 * t); ac = math.radians(64 - 44 * t + R.uniform(-4, 4)); W = w * np.clip(T * 6, .25, 1) ** .7 * np.clip(1 - T, 0, 1) ** .62; bk = -.16; sark = .16
            else: l = L * (.33 * (1.02 - t) ** .82 * min(1, .45 + t * 3.2) + .012) * R.uniform(.95, 1.05); w = .155 * l + .0035 * L; ac = math.radians(72 - 20 * t + R.uniform(-3, 3)); W = w * np.clip(T * 7, .4, 1) ** .6 * np.clip(1 - T, 0, 1) ** .60 * (1 + .20 * np.cos(T * 2 * np.pi * 7) * np.abs(S)); bk = -.22; sark = .10
            if i == n - 1: ac = 0.0
            tk = np.linspace(0, 1, nt); b = a0 + yan * (ac + bk * tk * (ac > 0)); cx = p[0] + np.r_[0, np.cumsum(np.cos(b[:-1]))] * l / (nt - 1); cy = p[1] + np.r_[0, np.cumsum(np.sin(b[:-1]))] * l / (nt - 1); cz = p[2] + l * (.10 * tk - (sark + .10) * tk ** 2 + R.uniform(-.03, .03) * tk)
            X = cx[:, None] - np.sin(b)[:, None] * S * W; Y = cy[:, None] + np.cos(b)[:, None] * S * W; Z = np.maximum(cz[:, None] + (.42 if tip == 'palmiye' else .25) * np.abs(S) * W, .004 + .10 * np.abs(S) * W + .0012 * (yan + 1)); PP.append(np.stack([X, Y, Z], -1).reshape(-1, 3)); FF.append(F + n0); n0 += nt * ns; OT.append((.12 + .88 * (.35 * t + .65 * T)).ravel()); OS.append(S.ravel()); ON.append(np.full(nt * ns, R.uniform(-.5, .5)))
    return ag('dal', np.vstack(PP), np.vstack(FF), mat, {'t': np.concatenate(OT), 's': np.concatenate(OS), 'ton': np.concatenate(ON)})

def tac_m(c):
    m, g = new_mat('tac'); t, s = g.attr('t'), g.math('ABSOLUTE', g.attr('s')); dm = g.rng(g.math('FRACT', g.math('MULTIPLY', s, 4.0)), .0, .25, .22, 0.0); col = g.ramp(g.math('ADD', t, g.math('MULTIPLY', g.math('SUBTRACT', g.noise(g.obj(), 14, 3), .5), .12)), [(.02, c[0]), (.26, c[1]), (.68, c[2]), (1.0, c[3])]); g.out(g.mix(dm, col, c[1]), .55); b = g.b.inputs; b['Subsurface Weight'].default_value = .22; b['Subsurface Scale'].default_value = .04; b['Specular IOR Level'].default_value = .25; return m

def ebegumeci(x, y, z, r, c, aci=0, tohum=0):
    """Ada çiçeği: beş dalgalı taç yaprağı, uzun sarı dişicik."""
    m = tac_m(c); R = np.random.default_rng(tohum)
    for i in range(5):
        T, S = np.meshgrid(np.linspace(0, 1, 34), np.linspace(-1, 1, 25), indexing='ij'); w = r * .66 * np.sin(np.pi * np.clip(T, 0, 1) ** .8 * .80 + .10) ** .8; P = np.stack([S * w, r * T * (1 + .035 * np.cos(S * 9)), .24 * r * np.sin(T * 2.4) + .055 * r * np.sin(S * 7 + i) * T - .12 * r * S ** 2 * T + .010 * i * r / .16 * (1 - T * .5)], -1); o = izgara(P, m, {'t': T, 's': S}); o.location = (x, y, z); o.rotation_euler = (0, 0, math.radians(aci + i * 72))
    sari = duz('#f4c23a', .55); boru([(x, y, z + .08 * r), (x + .08 * r, y + .14 * r, z + .40 * r), (x + .22 * r, y + .32 * r, z + .62 * r)], .036 * r, sari, n=24, na=12)
    for k in range(16): t = R.uniform(.45, 1.); kure((x + .22 * r * t + R.normal(0, .034 * r), y + .32 * r * t + R.normal(0, .034 * r), z + .62 * r * t + .03 * r), .036 * r, sari, seg=12)

def plumeria(x, y, z, r, aci=0, c=('#f0a020', '#ffd75a', '#fff6dc', '#fffdf6')):
    """Beş yuvarlak, birbirine binen krem yaprak; sarı göbek."""
    m = tac_m(c)
    for i in range(5):
        T, S = np.meshgrid(np.linspace(0, 1, 30), np.linspace(-1, 1, 21), indexing='ij'); w = r * .43 * np.sin(np.pi * np.clip(T, 0, 1) ** .95 * .88 + .06) ** .62; P = np.stack([S * w + .10 * r * T ** 2, r * T, .10 * r + .16 * r * S * (.4 + T) * .8 + .10 * r * np.sin(T * 2.6)], -1); o = izgara(P, m, {'t': T, 's': S * .2}); o.location = (x, y, z); o.rotation_euler = (0, 0, math.radians(aci + i * 72))

# ================================================================== eşyalar

def harita_resmi():
    """Deniz haritası: sulu boya deniz, derinlik halkaları, adalar, kesik çizgili rota. Yazı, harf, rakam yok."""
    W, H = 1150, 1000; Y, X = np.mgrid[0:H, 0:W].astype(np.float32); x, y = X / 1000 - .575, .5 - Y / 1000; n1, n2, n3 = boz((H, W), 3, 1), boz((H, W), 9, 2), boz((H, W), 60, 3, 3); kag = np.array([1.0, .985, .95]); A = np.ones((H, W, 3), np.float32) * kag
    def kat(k, renk): k = np.clip(k, 0, 1)[..., None]; A[...] = A * (1 - k) + A * np.array(renk) * k
    cev = np.minimum(np.minimum(x + .575, .575 - x), np.minimum(y + .5, .5 - y)); ic = ss(.055, .062, cev); kat(ic * (.70 + .22 * n1 + .05 * n3), (.52, .80, .82)); kat(np.exp(-((cev - .058) / .0035) ** 2) * .75, (.45, .33, .22)); kat(np.exp(-((cev - .043) / .0018) ** 2) * .6, (.45, .33, .22))
    ada = []
    for cx, cy, rx, ry, t in ((.335, .215, .155, .120, 0), (.10, -.12, .12, .10, 5), (.415, -.235, .060, .046, 11), (.20, -.33, .045, .035, 17), (.02, .30, .07, .055, 21)):
        a = np.arctan2((y - cy) / ry, (x - cx) / rx); d = np.hypot((x - cx) / rx, (y - cy) / ry) - 1 - .16 * np.sin(a * 2 + t) - .10 * np.sin(a * 3 + t * 2.1) - .055 * np.sin(a * 7 + t) - .05 * n2; ada.append((d * min(rx, ry), cx, cy, rx, ry, t))
    D = np.min([q[0] for q in ada], 0)
    for k, g_ in ((.018, .45), (.036, .30), (.056, .20)): kat(np.exp(-((D - k) / .0016) ** 2) * g_ * ic, (.30, .50, .56))
    kat(ss(.030, .0, D) * ss(-.002, .002, D) * .30 * ic, (.75, .95, .90)); k = ss(.0015, -.0015, D)[..., None]; A[...] = A * (1 - k) + k * np.array([.97, .87, .64]); kat(ss(-.010, -.022, D + .004 * n2) * (.85 + .15 * n2), (.60, .78, .42)); kat(ss(-.030, -.055, D + .008 * n2) * .6, (.66, .82, .56)); kat(np.exp(-(D / .0022) ** 2) * .9, (.38, .25, .15))
    im = Image.fromarray((np.clip(A, 0, 1) * 255).astype(np.uint8)).resize((W * 2, H * 2), Image.BICUBIC); dr = ImageDraw.Draw(im); px = lambda a, b: ((a + .575) * 2000, (.5 - b) * 2000); kah = (112, 74, 44)
    for cx, cy, s in ((.300, .235, 1.0), (.345, .255, 1.25), (.392, .232, .9), (.09, -.10, .9), (.125, -.085, 1.1)):      # küçük tepeler: iki yamaç, biri gölgeli
        w, h = .021 * s, .034 * s; T_ = [px(cx - w, cy - .010), px(cx, cy - .010 + h), px(cx + w, cy - .010)]; dr.polygon(T_, fill=(232, 214, 172)); dr.polygon([T_[1], T_[2], px(cx + w * .15, cy - .010)], fill=(176, 146, 104)); dr.line(T_, fill=kah, width=5, joint='curve')
    for cx, cy in ((.262, .195), (.275, .180), (.40, .180), (.415, .192), (.33, .160), (.06, -.13), (.14, -.14), (.415, -.232)): a, b = px(cx, cy); dr.ellipse((a - 11, b - 13, a + 11, b + 9), fill=(98, 134, 70), outline=kah, width=3); dr.line((a, b + 9, a, b + 20), fill=kah, width=4)
    yol = catmull([(.16, -.06), (.26, .02), (.40, .04), (.485, -.02), (.50, -.13), (.45, -.19)], 400); L = np.r_[0, np.cumsum(np.hypot(*np.diff(yol, axis=0).T))]
    for s0 in np.arange(0, L[-1] - .012, .030): t = np.linspace(s0, s0 + .017, 6); dr.line([px(np.interp(q, L, yol[:, 0]), np.interp(q, L, yol[:, 1])) for q in t], fill=(186, 62, 40), width=9, joint='curve')
    a, b = px(.16, -.06); dr.ellipse((a - 13, b - 13, a + 13, b + 13), fill=(186, 62, 40)); return np.asarray(im.filter(ImageFilter.GaussianBlur(.8)), np.float32) / 255

def harita(yer, don, W=1.15, H=1.0):
    """Hafif buruşuk deniz haritası, sağ alt köşesi kıvrık."""
    img = resim(harita_resmi(), 'masa_harita'); m, g = new_mat('harita'); p = g.obj(); n2 = g.noise(p, 45, 3, .6); n1 = g.noise(p, 2.4, 4); yn = g.attr('yanik'); f = g.math('ADD', .84, g.math('MULTIPLY', g.math('SUBTRACT', n1, .5), .34)); f = g.math('ADD', g.math('SUBTRACT', f, g.math('MULTIPLY', yn, .62)), g.math('MULTIPLY', g.math('SUBTRACT', n2, .5), .06))
    kag = g.ramp(f, [(.10, '#7d4d20'), (.34, '#bd8a4e'), (.60, '#e6cb95'), (.86, '#f4e4bd'), (1.0, '#fbf1d6')]); r = doku(g, img, birles(g, g.attr('u'), g.attr('v'), 0.0)); arka = g.n.new('ShaderNodeNewGeometry').outputs['Backfacing']; g.out(g.mix(g.math('MULTIPLY', g.math('SUBTRACT', 1.0, arka), .92), kag, r, 'MULTIPLY'), .88, g.bump(g.math('ADD', n2, g.math('MULTIPLY', n1, 1.5)), .16, .012)); g.b.inputs['Specular IOR Level'].default_value = .18
    a, b = np.meshgrid(np.linspace(-1, 1, 260), np.linspace(-1, 1, 230), indexing='ij'); kx, ky = np.abs(a), np.abs(b); X = a * (W / 2 + .010 * fbm(b * 4, b * 0 + 2 + np.sign(a), 1.0, 4, 3)); Y = b * (H / 2 + .010 * fbm(a * 4, a * 0 + 5 + np.sign(b), 1.0, 4, 6)); U, Vv = X / W + .5, Y / H + .5
    Z = .006 + .010 * np.clip(fbm(X * 2.2, Y * 2.2, 1.0, 3, 8) + .35, 0, 1) + .006 * np.exp(-((X - .20) / .012) ** 2) + .004 * np.exp(-((Y - .02) / .012) ** 2); kn = np.minimum(W / 2 - np.abs(X), H / 2 - np.abs(Y)); yan = .75 * np.exp(-np.maximum(kn, 0) / .008) + .32 * np.exp(-np.maximum(kn, 0) / .045)
    Z += .030 * np.clip((X - .40) / .175, 0, 1) ** 2 * (.4 + .6 * np.sin(Y * 5 + .6) ** 2)
    n = np.array([.80, -.60]); s = X * n[0] + Y * n[1] - (W / 2 * n[0] + H / 2 * -n[1] - .185); ro = .052; k = s > 0; q = s / ro; kay = np.where(k, ro * np.sin(q) - s, 0); X, Y, Z = X + n[0] * kay, Y + n[1] * kay, Z + np.where(k, ro * (1 - np.cos(q)), 0)      # köşe rulo olur
    o = izgara(np.stack([X, Y, Z], -1)[:, ::1], m, {'u': U, 'v': Vv, 'yanik': yan}, ad='harita'); o.data.flip_normals(); o.location = yer; o.rotation_euler = (0, 0, math.radians(don))
    if o.data.polygons[0].normal.z < 0: o.data.flip_normals()
    return o

def cam_ince(yans=.10):
    """Pencere camı gibi: neredeyse saydam, hafif gök yansıması."""
    m = bpy.data.materials.new('ince'); m.use_nodes = True; n, l = m.node_tree.nodes, m.node_tree.links; n.clear(); t, y, k, o, w = (n.new('ShaderNode' + q) for q in ('BsdfTransparent', 'BsdfGlossy', 'MixShader', 'OutputMaterial', 'LayerWeight')); y.inputs['Roughness'].default_value = .08; w.inputs['Blend'].default_value = .35; a = n.new('ShaderNodeMath'); a.operation = 'MULTIPLY_ADD'; a.inputs[1].default_value = .55; a.inputs[2].default_value = yans; l.new(w.outputs['Facing'], a.inputs[0]); l.new(a.outputs[0], k.inputs[0]); l.new(t.outputs[0], k.inputs[1]); l.new(y.outputs[0], k.inputs[2]); l.new(k.outputs[0], o.inputs[0]); return m

def pusula(yer, R, don=0, ibre=24):
    """Pirinç cep pusulası: krem kadran, çentikler, sekiz köşeli yıldız (harf yok), kırmızı–lacivert ibre, cam."""
    pr = pirinc(); g_ = [donel(prof_yumusat([(.001, 0), (.96 * R, 0), (1.0 * R, .02 * R), (1.0 * R, .26 * R), (.93 * R, .33 * R), (.86 * R, .31 * R), (.83 * R, .20 * R), (.80 * R, .16 * R)], .03 * R, 5), pr, 96, 'z')]
    for q in range(48): a = q * math.pi / 24; g_.append(kutu(.030 * R, .030 * R, .20 * R, pr, .008 * R, (1.0 * R * math.cos(a), 1.0 * R * math.sin(a), .13 * R), (0, 0, math.degrees(a)), 2))      # tırtıl
    N = 700; yy, xx = np.mgrid[0:N, 0:N].astype(np.float32); x, y = (xx + .5) / N * 2 - 1, 1 - (yy + .5) / N * 2; r = np.hypot(x, y); a = np.arctan2(x, y); A = np.ones((N, N, 3), np.float32) * np.array([.96, .91, .78]) * (1 - .10 * ss(.5, 1.0, r)[..., None] + .03 * boz((N, N), 6, 4)[..., None])
    def kat(k, c): k = np.clip(k, 0, 1)[..., None]; A[...] = A * (1 - k) + np.array(c) * k
    ko = (.36, .24, .15); kat(np.exp(-((r - .90) / .008) ** 2), ko); kat(np.exp(-((r - .66) / .006) ** 2) * .8, ko)
    for n, r0, w in ((72, .84, .006), (24, .78, .010), (8, .70, .016)): f = np.abs(np.mod(a / (2 * np.pi / n) + .5, 1) - .5) * (2 * np.pi / n) * r; kat(ss(w + .004, w - .002, f) * (r > r0) * (r < .90), ko)
    for faz, uz, gen, c1, c2 in ((math.pi / 4, .40, .13, (.78, .60, .34), (.55, .38, .20)), (0, .62, .15, (.24, .40, .52), (.13, .24, .36))):
        for q in range(4): b = a - faz - q * math.pi / 2; u, v = r * np.cos(b), r * np.sin(b); ic_ = np.where(u < gen, np.abs(v) < np.maximum(u, 0), np.abs(v) < gen * (uz - u) / (uz - gen)) & (u > 0) & (u < uz); kat(ic_ * (v > 0), c1); kat(ic_ * (v <= 0), c2)
    m, g = new_mat('kadran'); x_, y_, _ = g.xyz(g.obj()); g.out(doku(g, resim(A, 'masa_kadran'), birles(g, g.math('MULTIPLY_ADD', x_, .5 / (.84 * R), .5), g.math('MULTIPLY_ADD', y_, .5 / (.84 * R), .5), 0.0)), .7); g_.append(donel([(.0005, .165 * R), (.84 * R, .165 * R)], m, 64, 'z'))
    for s, c in ((1, '#c8352a'), (-1, '#24456e')): o = levha([[(-.075 * R, 0), (0, s * .66 * R), (.075 * R, 0)]], .035 * R, duz(c, .4, .3), .010 * R, 3, yer=(0, 0, .235 * R), don=(0, 0, ibre)); g_.append(o)
    c = donel([(.001, .06 * R), (.05 * R, .045 * R), (.075 * R, 0)], pr, 28, 'z'); c.location = (0, 0, .25 * R); g_.append(c); ca = donel([(.0005, .325 * R), (.45 * R, .315 * R), (.86 * R, .275 * R)], cam_ince(.05), 72, 'z'); ca.visible_shadow = False; g_.append(ca)
    g_.append(boru([(0, .98 * R, .15 * R), (0, 1.16 * R, .15 * R)], .085 * R, pr, n=10, egri=False)); g_.append(boru([(.16 * R * math.cos(q), 1.34 * R + .16 * R * math.sin(q), .10 * R) for q in np.linspace(0, 2 * np.pi, 24, endpoint=False)], .036 * R, pr, n=70, na=14, kapali=True)); return grup(g_, (0, 0, don), yer)

def mercek_m():
    """Kırıcı mercek; gölge ışınına saydam (altındaki tahta karanlıkta kalmasın), hafif gök parıltısı."""
    m = bpy.data.materials.new('mercek'); m.use_nodes = True; n, l = m.node_tree.nodes, m.node_tree.links; n.clear(); kr, t, y, e, k1, k2, tp, o, lp, w = (n.new('ShaderNode' + q) for q in ('BsdfRefraction', 'BsdfTransparent', 'BsdfGlossy', 'Emission', 'MixShader', 'MixShader', 'AddShader', 'OutputMaterial', 'LightPath', 'LayerWeight')); kr.inputs['IOR'].default_value = 1.30; kr.inputs['Roughness'].default_value = 0; kr.inputs['Color'].default_value = C('#ffffff'); y.inputs['Roughness'].default_value = .10; e.inputs['Color'].default_value = C('#e2f0e4'); e.inputs['Strength'].default_value = .055; w.inputs['Blend'].default_value = .30; az = n.new('ShaderNodeMath'); az.operation = 'MULTIPLY'; az.inputs[1].default_value = .35
    l.new(w.outputs['Fresnel'], az.inputs[0]); l.new(az.outputs[0], k1.inputs[0]); l.new(kr.outputs[0], k1.inputs[1]); l.new(y.outputs[0], k1.inputs[2]); l.new(k1.outputs[0], tp.inputs[0]); l.new(e.outputs[0], tp.inputs[1]); l.new(lp.outputs['Is Shadow Ray'], k2.inputs[0]); l.new(tp.outputs[0], k2.inputs[1]); l.new(t.outputs[0], k2.inputs[2]); l.new(k2.outputs[0], o.inputs[0]); return m

def buyutec(yer, R, don=0, sap=2.15):
    """Pirinç çerçeveli, ahşap saplı büyüteç; mercek altındaki tahtayı büyütür. Sap −Y yönünde."""
    pr = pirinc(); g_ = [donel(prof_yumusat([(.86 * R, .10 * R), (.90 * R, .01), (1.0 * R, .01), (1.05 * R, .07 * R), (1.05 * R, .19 * R), (.99 * R, .26 * R), (.90 * R, .25 * R), (.86 * R, .18 * R)], .035 * R, 5), pr, 110, 'z')]
    m = mercek_m(); k = kure((0, 0, .15 * R), .88 * R, m, (1, 1, .17), seg=96); g_.append(k)
    g_.append(boru([(0, -1.02 * R, .14 * R), (0, -1.30 * R, .14 * R)], .115 * R, pr, n=14, egri=False)); L = sap * R; g_.append(boru([(0, -1.26 * R, .15 * R), (0, -1.26 * R - .5 * L, .17 * R), (0, -1.26 * R - L, .17 * R)], lambda t: R * (.135 + .070 * math.sin(math.pi * min(t * .92 + .04, 1)) + .015 * math.exp(-((t - .06) / .03) ** 2)), ahsap(('#3a1a0c', '#6b3216', '#96502a', '#bd7743'), 'y', 6.0, tohum=3, cila=.35), n=60, na=36)); g_.append(boru([(0, -1.22 * R - L, .17 * R), (0, -1.34 * R - L, .17 * R)], lambda t: .150 * R * (1 - .25 * t), pr, n=12, egri=False)); return grup(g_, (0, 0, don), yer)

def murekkep(yer, R, don=0):
    """Köşeli cam mürekkep şişesi (kapağı açık), içinde lacivert mürekkep; yanında mantarı."""
    c = ('#0a1c3c', '#17427c', '#3a7fb4', '#a6dcec'); g_ = []; o = donel([(.001, .01 * R), (.98 * R, .01 * R), (1.06 * R, .10 * R), (1.06 * R, .92 * R), (.90 * R, 1.10 * R), (.50 * R, 1.20 * R), (.001, 1.20 * R)], cam(c, .16, 3.0, puruz=.14), 8, 'z'); yumusak_aci(o, 25); md = o.modifiers.new('p', 'BEVEL'); md.width = .05 * R; md.segments = 3; o.rotation_euler = (0, 0, math.radians(22.5)); g_.append(o)
    g_.append(donel(prof_yumusat([(.36 * R, 1.10 * R), (.50 * R, 1.16 * R), (.47 * R, 1.42 * R), (.58 * R, 1.46 * R), (.58 * R, 1.60 * R), (.42 * R, 1.62 * R), (.38 * R, 1.55 * R), (.38 * R, 1.30 * R)], .04 * R, 4), cam(c, .22, 3.0, puruz=.12), 56, 'z')); m, g = new_mat('murekkep'); g.out('#0c1530', .06); g.b.inputs['Coat Weight'].default_value = .6; g_.append(donel([(.0005, 1.47 * R), (.40 * R, 1.475 * R)], m, 40, 'z')); g_.append(boru([(.50 * R * math.cos(q), .50 * R * math.sin(q), 1.30 * R) for q in np.linspace(0, 2 * np.pi, 24, endpoint=False)], .055 * R, pirinc(), n=60, na=14, kapali=True)); return grup(g_, (0, 0, don), yer)

def mantar(yer, r, don=(0, 0, 0)):
    o = donel(prof_yumusat([(.001, -.9 * r), (.78 * r, -.9 * r), (1.0 * r, .9 * r), (.001, .9 * r)], .12 * r, 4), tas(('#8a5c34', '#c39460', '#dcb584', '#efd3a8')), 40, 'y'); o.location = yer; o.rotation_euler = [math.radians(q) for q in don]; return o

def kalem(yer, L, don=0):
    """Tahta divit: konik ahşap gövde, pirinç bilezik, çelik–pirinç uç. Ucu +Y'de; ucunda mürekkep."""
    g_ = [boru([(0, -L / 2, 0), (0, 0, .004), (0, L / 2 - .10, 0)], lambda t: .0085 + .0135 * t ** .7, ahsap(('#5a2412', '#94401f', '#c2653a', '#e09462'), 'y', 7.0, tohum=6, cila=.45), n=60, na=28), boru([(0, L / 2 - .105, 0), (0, L / 2 - .055, 0)], .0238, pirinc(), n=14, na=30, egri=False)]
    for q in (.0, .046): g_.append(boru([(.0245 * math.cos(a), L / 2 - .103 + q, .0245 * math.sin(a)) for a in np.linspace(0, 2 * np.pi, 20, endpoint=False)], .0035, pirinc(), n=50, na=10, kapali=True))
    T, S = np.meshgrid(np.linspace(0, 1, 60), np.linspace(-1, 1, 25), indexing='ij'); w = .0205 * np.where(T < .45, 1 + .12 * np.sin(T / .45 * np.pi), np.clip(1 - (T - .45) / .55, 0, 1) ** 1.15 + .03); m, g = new_mat('uc'); t, s = g.attr('t'), g.math('ABSOLUTE', g.attr('s')); yr = g.math('MULTIPLY', g.rng(s, .02, .07, 1.0, 0.0), g.rng(t, .46, .50)); dl = g.rng(g.math('SQRT', g.math('ADD', g.math('POWER', g.math('MULTIPLY', g.math('SUBTRACT', t, .46), 6.0), 2.0), g.math('MULTIPLY', s, s))), .24, .32, 1.0, 0.0); mu = g.rng(t, .70, .78); k = g.math('MAXIMUM', g.math('MAXIMUM', yr, dl), mu); g.out(g.mix(k, '#d9b25c', '#101a34'), g.math('MULTIPLY_ADD', mu, -.12, .30), None, g.math('MULTIPLY_ADD', k, -.85, .90))
    o = izgara(np.stack([S * w, L / 2 - .062 + T * .125, .012 + .016 * np.sqrt(np.clip(1 - S * S, 0, 1)) * (w / .0205) - .016 * T], -1), m, {'t': T, 's': S}); o.modifiers.new('k', 'SOLIDIFY').thickness = .0015; g_.append(o); return grup(g_, (0, 0, don), yer)

def halat_kangali(yer, r=.036, R0=.085, tur=3.35, don=0, kuyruk=()):
    """Yassı gemici kangalı (sarmal) + kuyruğu; kuyruk noktaları dünya ölçüsünde (yere göre), ucu iple sarılı."""
    t = np.linspace(0, tur * 2 * np.pi, 160); q = R0 + r * 2.03 * t / (2 * np.pi); a = math.radians(180 + don) + tur * 2 * np.pi - t; P = np.stack([q * np.cos(a), q * np.sin(a), np.full(len(t), r) + .003 * np.sin(t * 1.7)], -1); hm = halat_m(('#4f3218', '#94703f', '#c9a56c', '#e9d2a2'))
    P = np.vstack([P[::2], np.array(kuyruk, float).reshape(-1, 3)]) if len(kuyruk) else P; o = halat(P + np.array(yer), r, hm, 2.6, egri=True)
    if len(kuyruk): k = np.array(kuyruk[-2:], float) + np.array(yer); d = (k[1] - k[0]) / np.linalg.norm(k[1] - k[0]); sarim(k[1] - d * .055, k[1] - d * .012, r * 1.06, .0065, 4, halat_m(('#1d3a58', '#2f5d86', '#4f86b0', '#9cc4dc')))
    return o

def tarak(yer, R, don=(0, 0, 0), c=('#fff1e0', '#f7c3a4', '#e98a70', '#c95a4a')):
    """Tarak kabuğu: yelpaze kaburgalar, büyüme halkaları, iki küçük kulak."""
    m, g = new_mat('tarak'); t, s = g.attr('t'), g.attr('s'); hl = g.math('MULTIPLY_ADD', g.math('SINE', g.math('MULTIPLY', g.math('ADD', g.math('POWER', t, 1.5), g.math('MULTIPLY', g.noise(g.obj(), 9, 2), .05)), 34.0)), .5, .5); f = g.math('ADD', g.math('MULTIPLY', t, .70), g.math('MULTIPLY', hl, .16)); f = g.math('SUBTRACT', f, g.math('MULTIPLY', s, .16)); g.out(g.ramp(f, [(.05, c[0]), (.38, c[1]), (.70, c[2]), (.96, c[3])]), .5, g.bump(hl, .18, .006)); g.b.inputs['Coat Weight'].default_value = .2; g.b.inputs['Subsurface Weight'].default_value = .12; g.b.inputs['Subsurface Scale'].default_value = .02
    A, T = np.meshgrid(np.linspace(-1.12, 1.12, 200), np.linspace(0, 1, 60), indexing='ij'); kb = np.cos(A * 11.5 / 1.12 * np.pi / 1.0) * .5 + .5; ds = R * (1.0 - .10 * (A / 1.12) ** 2 + .022 * kb); r = T * ds; Z = R * (.36 * np.sin(np.pi * np.clip(T, 0, 1) ** .72 * .93 + .06) ** .9 * (1 - .30 * (np.abs(A) / 1.12) ** 3) + .050 * (kb - .5) * T ** .8); P = np.stack([r * np.sin(A), r * np.cos(A) - .5 * R, Z], -1); o = izgara(P, m, {'t': T, 's': kb}); o.modifiers.new('k', 'SOLIDIFY').thickness = .02 * R
    if o.data.polygons[3000].normal.z < 0: o.data.flip_normals()
    ku = levha([yumusat([(-.34 * R, -.52 * R), (.34 * R, -.52 * R), (.26 * R, -.26 * R), (-.26 * R, -.26 * R)], .04 * R)], .10 * R, duz(c[1], .5), .035 * R, yer=(0, 0, .07 * R)); return grup([o, ku], don, yer)

def minare(yer, L, don=(0, 0, 0), c=('#6b3a20', '#b3713f', '#e6bd8a', '#fbeed2')):
    """Kule kabuğu: gittikçe küçülen boğum boğum sarmal (ucu +Y)."""
    tur, kk = 8.0, .052; f = np.linspace(0, tur * 2 * np.pi, 620); s = np.linspace(0, 2 * np.pi, 34, endpoint=False); F_, S = np.meshgrid(f, s, indexing='ij'); R = .235 * L; e = np.exp(-kk * F_); a = .46 * R * e; h = L * .92 * (1 - e) / (1 - math.exp(-kk * f[-1])); q = .62 * R * e + a * np.cos(S); P = np.stack([q * np.cos(F_), h + a * 1.18 * np.sin(S) * 1.12, q * np.sin(F_)], -1)
    m, g = new_mat('minare'); x, y, z = g.xyz(g.obj()); u, w = g.attr('u'), g.attr('w'); n = g.noise(birles(g, g.math('MULTIPLY', u, 2.6), g.math('MULTIPLY', w, .5), 0.0), 1.0, 3, .6); sr = g.rng(g.math('ABSOLUTE', g.math('SUBTRACT', w, .30)), .02, .10, .5, 0.0); f_ = g.math('ADD', g.math('SUBTRACT', 1.02, g.math('MULTIPLY', n, .72)), g.math('MULTIPLY', sr, -.55)); cz = g.math('SINE', g.math('MULTIPLY', u, 26.0)); g.out(g.ramp(f_, [(.18, c[0]), (.42, c[1]), (.66, c[2]), (.92, c[3])]), .42, g.bump(cz, .10, .004)); g.b.inputs['Coat Weight'].default_value = .3
    o = izgara(P, m, {'u': F_, 'w': (np.sin(S) + 1) / 2}, True); return grup([o], don, yer)

def porselen(yer, L, don=(0, 0, 0)):
    """Benekli parlak salyangoz kabuğu (cypraea)."""
    m, g = new_mat('porselen'); p = g.obj(); v = g.vor(g.mapping(p, (1, 1, 1)), 7.5 / L * .5); n = g.noise(p, 3.0 / L, 3); f = g.math('ADD', g.rng(v, .20, .34, 1.0, 0.0), 0.0); x, y, z = g.xyz(p); k = g.rng(z, .02 * L, .20 * L); g.out(g.mix(g.math('MULTIPLY', f, g.math('MULTIPLY', k, .85)), g.ramp(g.math('ADD', g.math('MULTIPLY', n, .5), g.math('MULTIPLY', k, .4)), [(.1, '#fff2de'), (.5, '#ecc79a'), (.95, '#c98d58')]), '#6b3719'), .22); g.b.inputs['Coat Weight'].default_value = .6; g.b.inputs['Coat Roughness'].default_value = .08
    o = kure((0, 0, .22 * L), .5 * L, m, (.68, 1.0, .50), seg=64); return grup([o], don, yer)

def deniz_yildizi(yer, R, don=0, c=('#a83a1c', '#df6a35', '#f59a58', '#ffcf9a'), tohum=0):
    """Beş kollu deniz yıldızı: kolları hafif eğri, sırtında sıra sıra pütür."""
    Rg = np.random.default_rng(tohum); eg = Rg.uniform(-.22, .22, 5); uz = Rg.uniform(.92, 1.05, 5); hat = []
    def orta(i, t): a = math.radians(90 + 72 * i) + eg[i] * t; return np.array([R * uz[i] * t * math.cos(a), R * uz[i] * t * math.sin(a)])
    def sd(X, Y):
        d = np.full(X.shape, 9.0)
        for i in range(5):
            for t in np.linspace(.0, .90, 26): p = orta(i, t); d = yum(d, np.hypot(X - p[0], Y - p[1]) - R * (.235 * (1 - t) ** .85 + .055), .030 * R)
        return d
    m, g = new_mat('yildiz'); n = g.noise(g.obj(), 60, 3, .6); f = g.math('ADD', g.math('MULTIPLY', g.attr('y'), .62), g.math('MULTIPLY', n, .42)); g.out(g.ramp(f, [(.12, c[0]), (.45, c[1]), (.80, c[2]), (1.0, c[3])]), .78, g.bump(g.vor(g.obj(), 95), .45, .006)); g.b.inputs['Subsurface Weight'].default_value = .10; g.b.inputs['Subsurface Scale'].default_value = .02
    o = yukselti(sd, lambda X, Y, d: .02 * R + .62 * R * np.sqrt(np.clip(1 - (1 - np.clip(d / (.33 * R), 0, 1)) ** 2, 0, 1)) * .42, (-1.15 * R, -1.15 * R, 1.15 * R, 1.15 * R), R / 62, m, {'y': lambda X, Y, d: np.clip(d / (.24 * R), 0, 1)}, etek=.02 * R); g_ = [o]; ptr = duz(c[3], .7); P = np.array([v.co[:] for v in o.data.vertices])
    def yuz(x, y): return P[np.argmin((P[:, 0] - x) ** 2 + (P[:, 1] - y) ** 2), 2]
    for i in range(5):
        for t in np.linspace(.05, .90, 11):
            p = orta(i, t); a = math.radians(90 + 72 * i) + eg[i] * t; nn = np.array([-math.sin(a), math.cos(a)])
            for yn, k in ((0, 1.0), (1, .62), (-1, .62)):
                q = p + nn * yn * R * (.135 * (1 - t) ** .85 + .030); r = R * .030 * k * (1.25 - .55 * t)
                if yn == 0 or t > .12: g_.append(kure((q[0], q[1], yuz(*q) + r * .25), r, ptr, seg=12))
    return grup(g_, (0, 0, don), yer)

# ================================================================== masa sahnesi

def esyalar():
    """Yalnız kenar kuşağı: sol/sağ %14, üst %12 (o da sakin). Eşyalar tahtadan ayrı kümede (orta alan denetimi)."""
    ym = serit_m(('#1c5a26', '#3f9438', '#8cc452', '#c4e08a')); ym2 = serit_m(('#154a26', '#2f7c36', '#6fae48', '#a8cf78')); em = serit_m(('#24602a', '#4a9a3a', '#93c95a', '#c8e392'), .5); yr = duz('#86a845', .55); yr2 = duz('#6d8a3a', .55)
    # --- sol üst: iki palmiye dalı + ebegümeci
    dal_ag((-2.02, 1.17), -4, .92, ym2, yr2, -.05, 21, z0=.10, kabar=.04, tohum=1); dal_ag((-1.93, 1.20), -88, .72, ym, yr, .30, 20, z0=.12, z1=.045, kabar=.05, tohum=2)
    ebegumeci(-1.478, .700, .155, .136, ('#8a1238', '#d43a62', '#f0788e', '#fbc3c4'), 20, 1)
    # --- sol orta: harita + pusula
    harita((-1.870, .085, 0), 1.5); pusula((-1.545, -.105, .022), .150, 28, 24); log('harita')
    # --- sol alt: eğrelti, yıldız, kabuklar
    dal_ag((-1.90, -1.16), 74, .74, em, yr, .16, 24, 'egrelti', z0=.03, kabar=.02, tohum=3); dal_ag((-1.96, -1.10), 14, .68, em, yr2, -.10, 22, 'egrelti', z0=.05, z1=.02, kabar=.02, tohum=4)
    deniz_yildizi((-1.472, -.555, .012), .145, 12, tohum=2); tarak((-1.680, -.625, .030), .105, (4, 0, 24)); minare((-1.375, -.752, .044), .20, (0, 0, 112)); porselen((-1.640, -.762, .020), .085, (0, 0, -35)); log('sol')
    # --- sağ üst: küçük eğrelti (para sayacı + çarpı gelir: sakin)
    dal_ag((1.95, 1.13), 197, .86, em, yr2, .12, 22, 'egrelti', z0=.08, kabar=.03, tohum=6); dal_ag((1.97, 1.05), 242, .60, em, yr, -.12, 22, 'egrelti', z0=.08, z1=.04, kabar=.03, tohum=7)
    # --- sağ orta: büyüteç, mürekkep, divit
    buyutec((1.530, .455, 0), .165, 40); murekkep((1.605, .000, 0), .092, 8); mantar((1.640, -.205, .036), .036, (0, 0, 62)); kalem((1.436, -.135, .024), .47, 9); log('sağ')
    # --- sağ alt: halat kangalı, yapraklar, plumeria
    dal_ag((2.00, -1.12), 128, .84, ym2, yr2, -.16, 19, z0=.03, kabar=.02, tohum=8); dal_ag((2.02, -1.13), 168, .625, ym, yr, -.05, 18, z0=.05, z1=.02, kabar=.03, tohum=9)
    halat_kangali((1.636, -.715, .024), .033, .072, 3.25, 8, ((-.312, .070, .033), (-.318, .185, .033), (-.262, .300, .034), (-.150, .362, .034), (-.030, .362, .034)))
    plumeria(1.428, -.914, .100, .088, 10); plumeria(1.572, -.962, .100, .074, 48); log('sağ alt')

def golge_dali():
    """Kameraya görünmeyen palmiye dalları: masaya düşen hafif, yumuşak yaprak gölgesi."""
    m = bpy.data.materials.new('golge'); m.use_nodes = True; n, l = m.node_tree.nodes, m.node_tree.links; n.clear(); t, d, k, o = (n.new('ShaderNode' + q) for q in ('BsdfTransparent', 'BsdfDiffuse', 'MixShader', 'OutputMaterial')); k.inputs[0].default_value = .45; l.new(t.outputs[0], k.inputs[1]); l.new(d.outputs[0], k.inputs[2]); l.new(k.outputs[0], o.inputs[0])
    var = set(bpy.context.scene.objects)
    dal_ag((-1.98, 1.22), -27, 1.45, m, m, -.20, 13, z0=.0, z1=.13, kabar=.01, tohum=21, en=1.6); dal_ag((1.70, 1.34), 224, 1.00, m, m, .22, 12, z0=.0, z1=.13, kabar=.01, tohum=22, en=1.6)
    for o in set(bpy.context.scene.objects) - var: o.visible_camera = o.visible_diffuse = o.visible_glossy = o.visible_transmission = False

def masa_sahne(gen, yuk, ust, ornek, tahta=True):
    sc = sahne(gen, yuk, 2.0, ornek, ust, poz=float(AY.get('poz', 0.0))); cam_ = sc.camera; cd = cam_.data; cd.type = 'PERSP'; cd.sensor_width = 36; cd.lens = 36 * KAM / (2 * EN); cam_.location = (0, 0, KAM)
    for o in [q for q in sc.objects if q.type == 'LIGHT']:
        if o.data.energy > 1: o.data.angle = math.radians(6.5); o.data.energy = float(AY.get('ana', 3.1))
    sc.world.node_tree.nodes['Background'].inputs[1].default_value = float(AY.get('ortam', .72))
    if tahta: tahtalar(); golge_dali(); log('tahta')
    return sc

def orta_denetim():
    """Tahtasız çizer: orta alana (yatay %14–86, üst %12'nin altı) giren eşya pikseli var mı."""
    sc = masa_sahne(1024, 576, 1, 6, False); esyalar(); sc.cycles.use_denoising = False; sc.render.filepath = y = os.path.join(TMP, 'ham', 'masa_maske.png'); sc.render.image_settings.color_mode = 'RGBA'; bpy.ops.render.render(write_still=True); a = np.asarray(Image.open(y))[..., 3] > 60; H, W = a.shape; o = a[int(H * .12):, int(W * .14):int(W * .86)]; yy, xx = np.where(o)
    log('orta alana giren piksel', o.sum(), '' if not o.any() else 'x %.1f–%.1f%% y %.1f–%.1f%%' % ((xx.min() / W + .14) * 100, (xx.max() / W + .14) * 100, (yy.min() / H + .12) * 100, (yy.max() / H + .12) * 100))
    for ad, k in (('sol', o[:, :o.shape[1] // 2]), ('sağ', o[:, o.shape[1] // 2:])):
        yy, xx = np.where(k)
        if len(yy): log(ad, 'en çok %.1f%% taşma; satırlar' % ((xx.max() if ad == 'sol' else k.shape[1] - xx.min()) / W * 100), sorted(set((yy / H * 100 + 12).astype(int) // 4 * 4)))

def masa():
    gen, yuk = BOY, BOY * 9 // 16; masa_sahne(gen, yuk, UST, ORNEK); esyalar()
    def son(A):
        H, W = A.shape[:2]; y, x = np.mgrid[0:H, 0:W].astype(np.float32); x, y = x / W * 2 - 1, y / H * 2 - 1; k = 1.035 - .10 * np.clip((x + y) * .5 + .15, 0, 1) - .07 * np.clip(np.hypot(x * .9, y) - .55, 0, 1); A = A.copy(); A[..., :3] = np.clip(A[..., :3] * k[..., None], 0, 1); return A      # ışık sol üstten; kenarlar hafif koyu
    A = cek('masa', gen, yuk, son, kesk=.35)[..., :3]; im = Image.fromarray((A * 255 + .5).astype(np.uint8)); yol = [os.path.join(CIK, 'page_desk.jpg')] + ([os.path.join(RES, 'Art', 'page_desk.jpg')] if KUR and BOY == 2048 else [])
    for y in yol: im.save(y, quality=88, optimize=True, progressive=False, subsampling=0 if BOY < 1000 else 2); log(y, im.size, '%.0f KB' % (os.path.getsize(y) / 1024))
    P = A @ np.array([.299, .587, .114]); H, W = P.shape; o = P[int(H * .12):, int(W * .14):int(W * .86)]; log('parlaklık: bütün %.2f · orta %.2f (%%2–%%98: %.2f–%.2f, sapma %.3f)' % (P.mean(), o.mean(), *np.percentile(o, (2, 98)), o.std()))

# ================================================================== koleksiyon gözü

def keten_m(c=('#c4aa7c', '#e4d3ac', '#f1e5c8', '#faf2de')):
    """Krem keten: düzensiz kalınlıkta çapraz iplikler; yazı ve simge altında sakin kalır."""
    m, g = new_mat('keten'); p = g.obj(); x, y, z = g.xyz(p); a = g.noise(birles(g, g.math('MULTIPLY', x, 5.0), g.math('MULTIPLY', y, 95.0), 1.0), 1.0, 2, .5); b = g.noise(birles(g, g.math('MULTIPLY', x, 95.0), g.math('MULTIPLY', y, 5.0), 4.0), 1.0, 2, .5); n = g.noise(p, 2.2, 3); d = g.math('ADD', g.math('MULTIPLY', a, .5), g.math('MULTIPLY', b, .5))
    f = g.math('ADD', .64, g.math('MULTIPLY', g.math('SUBTRACT', d, .5), .75)); f = g.math('ADD', f, g.math('MULTIPLY', g.math('SUBTRACT', n, .5), .16)); f = g.math('ADD', f, g.math('MULTIPLY', g.attr('aydin'), .5)); g.out(g.ramp(f, [(.12, c[0]), (.45, c[1]), (.70, c[2]), (.95, c[3])]), .9, g.bump(d, .35, .012)); g.b.inputs['Specular IOR Level'].default_value = .15; return m

def slot():
    """Numune kutusu: ince, köşeleri gönye birleşmiş ahşap çerçeve; içi çukur krem keten; köşelerde pirinç çivi."""
    N = 512; sc = sahne(N, N, 2.0, int(AY.get('ornek', 96)), 3)
    for o in [q for q in sc.objects if q.type == 'LIGHT' and q.data.energy < 1]: o.data.color = srgb('#ffdcae')      # serin dolgu dik sağ kenarı grileştiriyordu
    a, r, fw, uy = .952, .085, .150, .008; ic = a - fw; dis = lambda X, Y: sd_kutu(X, Y, a, a, r); ick = lambda X, Y: sd_kutu(X, Y, ic, ic, .030); g_ = []
    def zc(X, Y, d): q, p = np.maximum(-dis(X, Y), 0), np.maximum(ick(X, Y), 0); return .150 * np.minimum(yuv(q, .050) / .050, .25 + .75 * yuv(p, .040) / .040) - .020 * np.exp(-((p - .042) / .009) ** 2)
    def ay(X, Y, d): q, p = np.maximum(-dis(X, Y), 0), np.maximum(ick(X, Y), 0); return .34 * np.exp(-((q - .020) / .016) ** 2) + .20 * np.exp(-((p - .014) / .010) ** 2) - .70 * np.exp(-((p - .042) / .008) ** 2) - .55 * np.exp(-(d / .0045) ** 2)
    for i, (yn, eks) in enumerate(((0, 'x'), (1, 'y'), (2, 'x'), (3, 'y'))):
        def sd(X, Y, i=i): u, v = ((X, Y), (Y, X), (X, -Y), (Y, -X))[i]; return np.maximum(np.maximum(dis(X, Y), -ick(X, Y)), (np.abs(u) - v) * .7071)
        k = ((-1, .5, 1, 1), (.5, -1, 1, 1), (-1, -1, 1, -.5), (-1, -1, -.5, 1))[i]; g_.append(yukselti(sd, zc, k, .0046, ahsap(('#4c2912', '#824e27', '#a9713d', '#cc9a63'), eks, 1.5, tohum=3 + i * 2.3, cila=.04), {'aydin': ay}, etek=.10, ad='cerceve'))
    kt = keten_m(); g_.append(yukselti(lambda X, Y: ick(X, Y) - .03, lambda X, Y, d: -.055 + .030 * np.exp(-np.maximum(d - .03, 0) / .07), (-ic - .03, -ic - .03, ic + .03, ic + .03), .010, kt, {'aydin': lambda X, Y, d: .18 - .30 * np.exp(-np.maximum(d - .03, 0) / .05)}, ad='keten'))
    pr = pirinc(); ck = duz('#3a1e0e', .9)
    for sx in (-1, 1):
        for sy in (-1, 1): c = (sx * (a - .077), sy * (a - .077)); o = donel([(.0001, .152), (.034, .150)], ck, 32, 'z'); o.location = (*c, 0); g_.append(o); g_.append(civi(*c, .150, .028, pr))
    grup(g_, yer=(0, uy, 0))
    def son(A):      # kısa, yumuşak yer gölgesi (sağ alta 3–7 px): kutunun altına
        al = A[..., 3]; P = np.pad(al, 24); g = np.roll(P, (6, 2), (0, 1)); g = bula(g[..., None], 3.6)[..., 0][24:-24, 24:-24] * .46; kn = np.minimum.reduce([np.minimum(np.arange(N), N - 1 - np.arange(N))[None].repeat(N, 0), np.minimum(np.arange(N), N - 1 - np.arange(N))[:, None].repeat(N, 1)]); g = g * np.clip(kn / 5, 0, 1); ya = al + g * (1 - al); R = (A[..., :3] * al[..., None] + np.array(srgb8('#2a1608')) * (g * (1 - al))[..., None]) / np.maximum(ya, 1e-4)[..., None]; return np.dstack([R, ya])
    A = cek('slot_case', N, N, son, kesk=.45); yy, xx = np.where(A[..., 3] > .9); log('kutu', xx.min(), xx.max(), yy.min(), yy.max())
    for y in [os.path.join(CIK, 'slot_case.png')] + ([os.path.join(RES, 'UI', 'slot_case.png')] if KUR else []): log(y, '%.0f KB' % yaz(A, y, 420))

def srgb8(h): return [int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]

if __name__ == '__main__':
    if '--olc' in ARG: orta_denetim()
    else:
        if NE in ('masa', 'hepsi'): masa()
        if NE in ('slot', 'hepsi'): slot()
