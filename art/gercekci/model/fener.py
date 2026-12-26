"""Fener Nöbeti'nin takımı (26 Aralık 2026) → Resources/Env/fn_*: üç balıkçı teknesi, liman ağzı, fenerin balkonu, iki deniz kayası.
bl.sh fener.py <çıktı> gor|oyun [ad…]. Yön ve ölçü eski dosyalarla aynı (+Y ileri, orijin su çizgisinde). Doku düzeni magara.py ile aynı: uv2.x = tür (0 pişmiş, 3 kendi ışıyan cam), uv2.y = metal payı (Pofi/Crystal)."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import magara; from magara import *
from builtins import round
R = np.random.default_rng(23)

def tek(i, s=0): i = np.asarray(i).astype(np.int64).ravel(); return h1(np.stack([i, i * 0 + 7, i * 0 + 3], -1), s)
def kutug(b, h, r=.012):
    """yuvarlak kenarlı kutu, h aralıklı ızgara"""
    b = np.asarray(b, float) / 2; V, F, n0 = [], [], 0
    for e in range(3):
        i, j = [(1, 2), (2, 0), (0, 1)][e]; ni, nj = max(int(2 * b[i] / h), 2), max(int(2 * b[j] / h), 2); a, c = np.meshgrid(np.linspace(-b[i], b[i], ni + 1), np.linspace(-b[j], b[j], nj + 1), indexing='ij')
        for s in (-1, 1):
            p = np.zeros((a.size, 3)); p[:, i] = a.ravel(); p[:, j] = c.ravel(); p[:, e] = s * b[e]; g = np.arange(a.size).reshape(a.shape) + n0; q = np.stack([g[:-1, :-1], g[1:, :-1], g[1:, 1:], g[:-1, 1:]], -1).reshape(-1, 4); V.append(p); F.append(q if s > 0 else q[:, ::-1]); n0 += a.size
    p = np.vstack(V); r = min(r, b.min() * .98); q = np.clip(p, -(b - r), b - r); d = p - q; l = nz(d, axis=1, keepdims=True); p = q + np.where(l > 1e-9, d / np.maximum(l, 1e-9) * r, 0); o = nesne('kutu', p, np.vstack(F)); duzenle(o, 'WELD', merge_threshold=h * .12); return o
def ahsap_(o, eks, acik='8d7a62', koyu='54422f', gri=.5, toh=0., h=.0035, islak=None):
    """yıpranmış ahşap: damar, çatlak, güneşte grileşmiş yüz; islak: bu yüksekliğin altı koyu ve yosunlu (dünya z)"""
    v = kose(o); t = int(toh * 7) % 97; k = np.array([26., 26., 26.]); k[eks] = 1.7; q = v * k + toh * 3.7; dam = fbm(q, 5, t); ince = fbm(q * 2.3, 4, t + 5); cat = ss(.62, .80, sirt(q * .55 + 9, 4, t + 9)) * ss(-.1, .3, fbm(v * 3 + toh, 3, t + 2))
    n = dik(o); yaz_kose(o, v + n * (h * (dam * .9 + ince * .4) - h * 3.2 * cat)[:, None]); c = mix(hx(koyu), hx(acik), ss(-.45, .45, dam + .5 * ince)[:, None]); c = mix(c, hx('9b978d') * (.75 + .5 * ss(-.5, .5, ince))[:, None], (gri * ss(-.2, .5, fbm(v * 2.1 + toh, 4, t + 3) + n[:, 2] * .35))[:, None]); c = c * (1 - .72 * cat)[:, None] * R.uniform(.84, 1.12)
    if islak is not None: w = ss(islak + .12, islak - .10, v[:, 2] + .05 * fbm(v * 6, 3, 4)); c = mix(c, c * hx('6d7a5a') * 1.1 + hx('1c2415') * .25, w[:, None]); mid = np.exp(-((v[:, 2] - islak) / .07) ** 2) * ss(.1, .45, fbm(v * 26, 3, 12)); c = mix(c, hx('b9b6a8'), (mid * .8)[:, None])
    boya(o, c.clip(0, 1)); o['metal'] = 0.; return o
def boyali(o, renk, eks=1, yip=.5, toh=0., m=0.):
    """boyalı ahşap / demir: güneşte solmuş, kenarda dökülmüş boya, akan kir"""
    v = kose(o); t = int(toh * 5) % 89; k = np.array([22., 22., 22.]); k[eks] = 2.0; g = fbm(v * k + toh, 4, t); ge = fbm(v * 3.1 + toh, 5, t + 1); alt = (hx('5a4632') if m == 0 else hx('5a2f1a')); c = hx(renk) * (1 + .16 * g + .14 * ge)[:, None]; c = mix(c, hx('d9d4c8') * nz(hx(renk)) / 1.2, (.10 * ss(0, .5, ge))[:, None])
    dok = ss(.40, .52, fbm(v * 9 + toh, 5, t + 7) * .75 + g * .35 + .30 * yip); n = dik(o); yaz_kose(o, v - n * (dok * .0022 - .0012 * g)[:, None]); c = mix(c, alt * (1 + .5 * g)[:, None], dok[:, None]); akan = v * [14, 14, 1.2]; c = c * (1 - .28 * ss(.1, .6, fbm(akan + 3, 4, t + 11)))[:, None]; boya(o, c.clip(0, 1)); o['metal'] = m; return o
def halat_(P, r, n=None, renk='b7a27a', kes=14):
    P = np.asarray(P, float); n = n or max(int(nz(np.diff(P, axis=0), axis=1).sum() / (r * .45)), 12); o = boru(P, r, kes=kes, n=n); v = kose(o); i = np.arange(len(v)); s = (i // kes) * .55 + (i % kes) / kes * 2 * np.pi; w = np.abs(np.sin(s * 1.5)); d = dik(o); yaz_kose(o, v + d * (r * .22 * (w - .6))[:, None]); boya(o, hx(renk) * (.45 + .65 * w)[:, None] * (1 + .25 * fbm(v * 30, 3, 5))[:, None]); o['metal'] = 0.; return o
def cam(yer, r, renk, h=1.25):
    """ışıyan fener camı: tür 3 (sade ağ, pişmez)"""
    n = 16; pr = [(.45, -1.), (.86, -.62), (1., 0.), (.86, .62), (.45, 1.)]; a = np.arange(n) / n * 2 * np.pi; V = [(yer[0] + r * p * math.cos(q), yer[1] + r * p * math.sin(q), yer[2] + r * h * z) for p, z in pr for q in a]; V += [(yer[0], yer[1], yer[2] + r * h), (yer[0], yer[1], yer[2] - r * h)]
    F = [(j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i) for j in range(4) for i in range(n)] + [(4 * n + i, 4 * n + (i + 1) % n, 5 * n) for i in range(n)] + [((i + 1) % n, i, 5 * n + 1) for i in range(n)]; m = bpy.data.meshes.new('cam'); m.from_pydata(V, [], F); m.update(); o = bpy.data.objects.new('cam', m); bpy.context.scene.collection.objects.link(o); o.data.shade_smooth(); bos_uv(o); return ek_koy(o, 3, .85, hx(renk))
def fenercik(yer, r, renk, govde='3a3f3d'):
    """küçük gemi feneri: taban, dört tel, kapak, halka; ortada ışıyan cam"""
    x, y, z = yer; T = [torna([(0, 0), (r * 1.10, 0), (r * 1.10, r * .22), (r * .80, r * .42), (0, r * .42)], 40, 60), torna([(0, r * 2.75), (r * 1.12, r * 2.75), (r * 1.12, r * 2.92), (r * .55, r * 3.45), (r * .22, r * 3.55), (r * .22, r * 3.80), (0, r * 3.85)], 40, 70)]
    [boyali(o, govde, 2, .55, 3 + k, .55) for k, o in enumerate(T)]; T += [pirinc(boru([(math.cos(a) * r * .98, math.sin(a) * r * .98, r * .3), (math.cos(a) * r * 1.16, math.sin(a) * r * 1.16, r * 1.6), (math.cos(a) * r * .98, math.sin(a) * r * .98, r * 2.8)], r * .075, kes=8, n=14)) for a in np.arange(4) * np.pi / 2 + .6]; T += [pirinc(boru([(math.cos(a) * r * 1.10, math.sin(a) * r * 1.10, r * 1.6) for a in np.linspace(0, 2 * np.pi, 33)], r * .06, kes=8))]
    for o in T: v = kose(o); yaz_kose(o, v + [x, y, z])
    return T, [50, 60] + [14] * 4 + [48], cam((x, y, z + r * 1.6), r * .80, renk)
def tasi(o, yer, don=0.): v = kose(o); a = math.radians(don); c, s = math.cos(a), math.sin(a); yaz_kose(o, np.stack([v[:, 0] * c - v[:, 1] * s, v[:, 0] * s + v[:, 1] * c, v[:, 2]], 1) + np.asarray(yer, float)); return o

# ---------------------------------------------------------------- balıkçı teknesi
L0, L1 = -1.10, 1.06
def govde_(u, v, ic=0.):
    """teknenin yüzeyi: u kıçtan başa 0..1, v omurgadan küpeşteye 0..1; ic: içeri pay"""
    B = np.where(u > .42, .585 * (1 - np.clip((u - .42) / .58, 0, 1) ** 2.3), .585 - .20 * ((.42 - u) / .42) ** 2); B = np.maximum(B - ic, .0); us = .50 + 1.15 * np.clip(u, 0, 1) ** 4; x = B * np.clip(v, 0, 1) ** us; x = x * (1 - .25 * (1 - ss(0, .22, v)))
    kup = .640 + .075 * (1 - 2 * u) ** 2 + .15 * u ** 3; z0 = -.02 + .10 * ss(.80, 1., u) + ic; z = z0 + (kup - z0) * v; y = L0 + (L1 - L0) * u + .17 * v * ss(.55, 1., u) - .05 * v * (1 - ss(0, .2, u)); return x, y, z
def tekne(boya_, serit, yelken, flama):
    hi, uc = [], []; nu, nv = 420, 210; u, v = np.meshgrid(np.linspace(0, 1, nu), np.linspace(0, 1, nv), indexing='ij')
    for s in (-1, 1):      # bindirme kaplama: yedi sıra tahta, alt kenarı öndekine oturur
        x, y, z = govde_(u, v); sira = v * 7; f = sira - np.floor(sira); ka = .015 * (1 - f) * ss(.02, .10, 1 - f + .05); x = x + ka * ss(0, .06, v); P = np.stack([s * x, y, z], -1).reshape(-1, 3); g = np.arange(nu * nv).reshape(nu, nv); F = np.stack([g[:-1, :-1], g[1:, :-1], g[1:, 1:], g[:-1, 1:]], -1).reshape(-1, 4); o = nesne('govde', P, F if s > 0 else F[:, ::-1])
        q = kose(o); uu, vv = u.ravel(), v.ravel(); no = np.floor(vv * 7); dam = fbm(q * [30, 1.8, 30] + no[:, None] * 5, 4, 3); ge = fbm(q * 3.4, 5, 8); n = dik(o); yaz_kose(o, q + n * (.0016 * dam)[:, None])
        c = np.broadcast_to(hx(boya_), q.shape) * (1 + .13 * dam + .16 * ge + .10 * (tek(no + 3, 4) - .5))[:, None]; c = mix(c, hx(serit) * (1 + .1 * dam)[:, None], (no == 6)[:, None] * 1.); su = ss(.265, .245, q[:, 2] + .008 * ge); c = mix(c, hx('5b2a22') * (1 + .2 * ge)[:, None], su[:, None]); yos = np.exp(-((q[:, 2] - .255) / .035) ** 2) * ss(-.1, .4, fbm(q * 16, 4, 15)); c = mix(c, hx('3b4a2a'), (yos * .75)[:, None])
        kn = ss(.10, 0., (vv * 7) % 1.); dok = ss(.42, .55, fbm(q * 10, 5, 21) * .8 + dam * .3 + .20 * kn); c = mix(c, hx('8a7258') * (1 + .5 * dam)[:, None], (dok * (1 - su))[:, None]); c = c * (1 - .55 * ss(.985, 1., 1 - np.minimum(((vv * 7) % 1.), 1.) + .0))[:, None]; c = c * (1 - .25 * ss(.1, .6, fbm(q * [12, 12, 1.4], 4, 31)))[:, None]; boya(o, c.clip(0, 1)); o['metal'] = 0.; hi.append(o); uc.append(210)
        x, y, z = govde_(u, v, .035); P = np.stack([s * x, y, z], -1).reshape(-1, 3); o = nesne('ic', P, F[:, ::-1] if s > 0 else F); hi.append(ahsap_(o, 1, 'a98d68', '5f4a34', .25, 4 + s, .002)); uc.append(90)
        k = np.linspace(0, 1, 60); x, y, z = govde_(k, k * 0 + 1.); hi.append(ahsap_(boru(np.stack([s * (x + .004), y, z + .012], 1), .030, kes=16), 1, 'a9804f', '5c3c20', .15, 7 + s, .001)); uc.append(70)
    # kıç aynası, baş bodoslama, omurga
    w = np.linspace(-1, 1, 90); h = np.linspace(0, 1, 90); W, H = np.meshgrid(w, h, indexing='ij'); x, y, z = govde_(np.zeros(1), H.ravel()); P = np.stack([W.ravel() * x, y - .004, z], 1); g = np.arange(8100).reshape(90, 90); F = np.stack([g[:-1, :-1], g[1:, :-1], g[1:, 1:], g[:-1, 1:]], -1).reshape(-1, 4); hi.append(boyali(nesne('ayna', P, F), serit, 0, .35, 2)); uc.append(30)
    k = np.linspace(0, 1, 24); x, y, z = govde_(k * 0 + 1., k); hi.append(ahsap_(boru(np.stack([x * 0, y + .012, z], 1).tolist() + [[0, y[-1] + .03, z[-1] + .10]], .030, kes=14, n=60), 2, 'a9804f', '5c3c20', .1, 5)); uc.append(40); hi.append(ahsap_(tasi(kutug((.05, 1.95, .09), .012), (0, -.08, -.01)), 1, '6d5238', '35261a', .1, 6)); uc.append(12)
    for y_, z_, en in ((-.62, .47, .84), (.02, .47, 1.06), (.60, .52, .76)): hi.append(ahsap_(tasi(kutug((en, .17, .028), .010), (0, y_, z_)), 0, 'b08e62', '65492c', .35, 8 + y_)); uc.append(12)
    for i in range(6): hi.append(ahsap_(tasi(kutug((.085, 1.30, .02), .011), (-.25 + i * .10, -.10, .16)), 1, '9c8260', '54402b', .4, 20 + i)); uc.append(12)
    # direk, bumba, yelkenler (rüzgârla dolu; dikiş izleri, renkli bant)
    hi.append(ahsap_(boru([(0, .24, .12), (0, .22, 1.5), (0, .17, 2.98)], [.034, .031, .018], kes=20, n=170), 2, 'b98d5a', '6f4a28', .12, 31)); uc.append(48); hi.append(ahsap_(boru([(0, .20, .80), (.10, -.45, .82), (.16, -1.02, .84)], [.021, .021, .016], kes=14, n=90), 1, 'b98d5a', '6f4a28', .12, 33)); uc.append(24)
    def bez(A, B, C, dol, bant, kat=6):
        n = 150; a, b = np.meshgrid(np.linspace(0, 1, n), np.linspace(0, 1, n), indexing='ij'); A, B, C = [np.asarray(q, float) for q in (A, B, C)]; T = (1 - b)[..., None] * ((1 - a)[..., None] * A + a[..., None] * B) + b[..., None] * C; no = bir(np.cross(B - A, C - A)); sis = np.sin(np.pi * np.clip(a, 0, 1) ** .8) * np.sin(np.pi * np.clip(b * .92 + .06, 0, 1)) * dol; kir = .006 * fbm(np.stack([a * 9, b * 3, a * 0], -1).reshape(-1, 3), 4, 9).reshape(n, n); P = (T + no * (sis + kir * np.minimum(1, 6 * np.minimum(a, 1 - a)))[..., None]); L = []
        for yn in (1, -1):
            g = np.arange(n * n).reshape(n, n); F = np.stack([g[:-1, :-1], g[1:, :-1], g[1:, 1:], g[:-1, 1:]], -1).reshape(-1, 4); o = nesne('bez', (P + no * .004 * yn).reshape(-1, 3), F if yn > 0 else F[:, ::-1]); q = kose(o); h = q[:, 2]; ge = fbm(q * 3, 5, 13); dk = np.abs(((h * kat) % 1.) - .5) * 2; ip = .5 + .5 * np.sin(q[:, 1] * 900) * np.sin(h * 900); c = hx('e3d9c0') * (.92 + .10 * ge + .05 * ip)[:, None]; bt = np.zeros(len(h))
            for z0, z1 in bant: bt = np.maximum(bt, ss(z0 - .004, z0 + .004, h) * ss(z1 + .004, z1 - .004, h))
            c = mix(c, hx(yelken) * (.92 + .16 * ge)[:, None], (bt * .92)[:, None]); c = c * (1 - .22 * ss(.955, .985, dk))[:, None] * (1 - .20 * ss(.05, .5, fbm(q * [4, 4, 1.2], 4, 17)))[:, None]; boya(o, c.clip(0, 1)); o['metal'] = 0.; L.append(o)
        return L
    hi += bez((.012, .175, .90), (.16, -1.00, .90), (.012, .14, 2.86), .17, [(1.45, 1.72)]) + bez((.0, 1.12, .92), (.10, .33, .90), (.0, .23, 2.52), .11, []); uc += [90, 90, 60, 60]
    hi += [halat_([(0, .17, 2.93), (0, .70, 1.85), (0, 1.16, .90)], .0065, 120, kes=8), halat_([(0, .17, 2.90), (-.30, .10, 1.8), (-.575, .02, .72)], .0055, 100, kes=8), halat_([(0, .17, 2.90), (.30, .10, 1.8), (.575, .02, .72)], .0055, 100, kes=8)]; uc += [10, 10, 10]
    # flama, baş feneri, can simidi, halat kangalı, ağ, kürek
    n = 60; a, b = np.meshgrid(np.linspace(0, 1, n), np.linspace(-1, 1, 24), indexing='ij'); P = np.stack([.035 * np.sin(a * 7) * a, .17 - a * .30, 2.94 + b * .055 * (1 - a) - .03 * a], -1).reshape(-1, 3); g = np.arange(n * 24).reshape(n, 24); F = np.stack([g[:-1, :-1], g[1:, :-1], g[1:, 1:], g[:-1, 1:]], -1).reshape(-1, 4)
    for yn in (1, -1): o = nesne('fl', P + [.002 * yn, 0, 0], F if yn < 0 else F[:, ::-1]); boya(o, np.broadcast_to(hx(flama), P.shape) * (1 + .15 * fbm(P * 30, 3, 3))[:, None]); o['metal'] = 0.; hi.append(o); uc.append(14)
    hi.append(ahsap_(boru([(0, .97, .55), (0, .97, .80)], .018, kes=12, n=30), 2, 'a9804f', '5c3c20', .1, 40)); uc.append(16); T, t, c1 = fenercik((0, .97, .79), .058, 'ffb35a'); hi += T; uc += t
    si = boru([(0, math.cos(q) * .115, math.sin(q) * .115) for q in np.linspace(0, 2 * np.pi, 97)], .034, kes=20); v_ = kose(si); q = np.arctan2(v_[:, 2], v_[:, 1]); boya(si, mix(hx('e4ddcd'), hx('c8502c'), ss(.05, .15, np.sin(q * 4))[:, None]) * (1 + .1 * fbm(v_ * 20, 4, 3))[:, None]); si['metal'] = 0.; hi.append(tasi(si, (.605, -.22, .50))); uc.append(110)
    hi.append(halat_([(math.cos(q) * (.13 - .003 * q), -.88 + math.sin(q) * (.13 - .003 * q), .56 + .006 * q) for q in np.linspace(0, 6 * 2 * np.pi, 220)], .014, 460, kes=10)); uc.append(110)
    ag = kure(6); v_ = kose(ag); g = fbm(v_ * 2.4, 4, 5); v_ = v_ * [.25, .20, .13] * (1 + .35 * g)[:, None]; f = np.abs(np.sin(v_[:, 0] * 95 + 4 * g)) * np.abs(np.sin(v_[:, 1] * 95 + 3 * g)); v_[:, 2] = np.maximum(v_[:, 2], -.05); yaz_kose(ag, v_ + [-.10, -.34, .24]); boya(ag, mix(hx('1f3b3a'), hx('4f7a70'), f[:, None] ** .5)); ag['metal'] = 0.; hi.append(ag); uc.append(70)
    for s in (-1, 1): hi.append(ahsap_(boru([(s * .30, -.95, .535), (s * .34, .20, .53), (s * .33, .62, .56)], .015, kes=10, n=80), 1, 'b99767', '6f5030', .1, 50 + s)); uc.append(16); hi.append(ahsap_(tasi(kutug((.085, .36, .014), .008), (s * .33, .76, .565)), 1, 'b99767', '6f5030', .1, 52 + s)); uc.append(12)
    return hi, uc, [c1]
def fn_boat_a(): return tekne('b8402c', 'e9e2d0', 'b8402c', '2f9aa6')
def fn_boat_b(): return tekne('2c6c93', 'e9e2d0', 'd9a02e', 'c8502c')
def fn_boat_c(): return tekne('2f7c55', 'e2c46a', '6a5a96', 'd9a02e')

# ---------------------------------------------------------------- kaya, liman, balkon
BAZALT = ('3b3b3a', '77736b', 'a8a296')
def sukaya(r, toh, yer=(0, 0, 0), su=.24, alt=-.35):
    """deniz kayası: düzlemlerle yontulmuş köşeli gövde, çatlak ve tabaka; su çizgisinde koyu ıslak kuşak, yosun, seyrek midye"""
    G = np.random.default_rng(1000 + toh); o = kure(7); v = kose(o); d = v / nz(v, axis=1, keepdims=True); N = G.normal(size=(17, 3)); N[:, 2] = np.abs(N[:, 2]) * .8 - .15; N /= nz(N, axis=1, keepdims=True); h = G.uniform(.62, .98, 17)
    k = np.maximum(d @ N.T, 1e-3); R_ = h[None] / k; R_ = np.where(d @ N.T > .05, R_, 9.); m = R_.min(1); m = np.minimum(m, 1.12); ik = np.partition(R_, 1, axis=1)[:, 1]; kenar = ss(.10, .0, np.minimum(ik, 1.12) - m); q = d * m[:, None]; m = m * (1 - .035 * kenar); v = d * m[:, None] * np.asarray(r)
    olc = float(np.mean(r)); yaz_kose(o, v); n = dik(o); q = v / olc; s1 = sirt(q * 2.2 + toh, 5, toh); ince = fbm(q * 9 + toh, 5, toh + 3); cat = ss(.68, .84, sirt(q * 1.5 + 3 * toh, 4, toh + 21)); tab = fbm(np.stack([q[:, 0] * .7, q[:, 1] * .7, q[:, 2] * 7 + .8 * q[:, 0]], 1), 4, toh + 5)
    v = v + n * (olc * (.050 * (s1 - .6) + .016 * ince + .020 * tab - .055 * cat))[:, None]; v = v + np.asarray(yer, float); v[:, 2] = np.maximum(v[:, 2], alt); yaz_kose(o, v); n = dik(o); ge = fbm(v * 1.4 + toh, 5, toh + 7)
    c = mix(hx(BAZALT[0]), hx(BAZALT[1]), ss(-.45, .45, ge + .5 * tab + .35 * ince)[:, None]); c = mix(c, hx(BAZALT[2]), (kenar * .30 + .35 * ss(.15, .5, fbm(v * 5, 4, toh + 9)))[:, None].clip(0, 1)); c = mix(c, hx('8a6a45'), (.35 * ss(.15, .5, fbm(v * 2.6, 4, toh + 11)))[:, None]); c = c * (1 - .75 * cat)[:, None]
    z = v[:, 2] + .10 * fbm(v * 2.2, 4, 4); w = ss(su + .34, su + .04, z); c = mix(c, c * [.36, .35, .32], w[:, None]); yo = ss(su + .22, su - .02, z) * ss(-.10, .25, fbm(v * 6, 4, 9)); c = mix(c, hx('343f1c') * (1 + fbm(v * 28, 3, 2))[:, None], (yo * .85)[:, None]); mid = np.exp(-((z - su - .20) / .07) ** 2) * ss(.22, .38, fbm(v * 26, 3, 6)); c = mix(c, hx('b5b0a0'), (mid * .75)[:, None])
    ku = ss(.55, .9, n[:, 2]) * ss(.22, .5, fbm(v * 4, 4, 14)) * ss(.75, 1.2, z); c = mix(c, hx('d3cfc3'), (ku * .45)[:, None]); boya(o, c.clip(0, 1)); o['metal'] = 0.; return o
def fn_rock_a(): L = [sukaya((.95, .86, 1.72), 4), sukaya((.52, .56, .84), 9, (.72, -.33, 0)), sukaya((.40, .36, .52), 12, (-.68, -.42, 0))]; return L, [420, 170, 110], []
def fn_rock_b(): L = [sukaya((1.10, .76, 1.05), 21), sukaya((.58, .52, 1.36), 27, (-.62, .18, 0)), sukaya((.34, .38, .42), 33, (.78, -.38, 0))]; return L, [420, 200, 100], []
def fn_harbor():
    hi, uc, cam_ = [], [], []
    for i in range(17): hi.append(ahsap_(tasi(kutug((.415, 2.5 + R.uniform(-.08, .08), .085), .022), (-3.6 + i * .45, -2.1 + R.uniform(-.05, .05), .62 + R.uniform(-.008, .008)), R.uniform(-.9, .9)), 1, '93826c', '54473a', .75, 60 + i, .004)); uc.append(16)
    for x in (-3.5, -1.2, 1.2, 3.5):
        for y in (-3.1, -1.1): hi.append(ahsap_(boru([(x, y, -.8), (x, y, .3), (x + .03, y, 1.05)], [.155, .150, .135], kes=36, n=110), 2, '8a7a66', '43382c', .55, x + y, .006, .16)); uc.append(56); hi.append(halat_([(x + .02 + math.cos(q) * .158, y + math.sin(q) * .158, .80 + q * .0065) for q in np.linspace(0, 8 * np.pi, 160)], .020, 300, kes=10)); uc.append(70)
    for y in (-3.0, -1.2): hi.append(ahsap_(tasi(kutug((7.6, .16, .18), .03), (0, y, .47)), 0, '8a7a66', '4a3d30', .5, 90 + y, .004)); uc.append(12)
    for s in (-1, 1):
        for k in range(8): a = k / 7; hi.append(sukaya((R.uniform(.62, .80), R.uniform(.55, .72), R.uniform(.72, .96)), 40 + k + (s > 0) * 20, (s * (4.4 - 1.3 * a * a), -2.6 + 4.6 * a, -.25), .06)); uc.append(150)
        for x, y, z0, z1, r, f, renk in ((3.1, 2.0, .2, 2.0, .085, .15, 'ff5a3c' if s < 0 else '4fd08a'), (3.5, -1.1, .9, 1.9, .06, .11, 'ffb35a')):
            hi.append(ahsap_(boru([(s * x, y, z0), (s * x, y, z1)], [r, r * .85], kes=20, n=80), 2, '8a7a66', '43382c', .4, x + s, .003)); uc.append(36); T, t, c = fenercik((s * x, y, z1), f, renk); hi += T; uc += t; cam_.append(c)
    for a, b in ((-3.5, -1.2), (-1.2, 1.2), (1.2, 3.5)): hi.append(halat_([(a + (b - a) * t, -1.1, .98 - .28 * math.sin(math.pi * t)) for t in np.linspace(0, 1, 9)], .030, 260, kes=12)); uc.append(54)
    for x, c in ((-2.4, 'c8502c'), (2.3, 'd9a02e')): o = kure(6); v = kose(o) * [.17, .12, .25]; yaz_kose(o, v); boyali(o, c, 2, .25, x); hi.append(tasi(o, (x, -.93, .36))); uc.append(90); hi.append(halat_([(x, -.95, .60), (x, -1.0, .72), (x, -1.12, .70)], .012, 40, kes=8)); uc.append(16)
    for x in (-2.35, 0., 2.35): hi.append(boyali(tasi(torna([(0, 0), (.13, 0), (.13, .03), (.075, .06), (.065, .18), (.12, .24), (.12, .28), (0, .30)], 48, 80), (x, -2.95, .66)), '2f3534', 2, .5, x, .6)); uc.append(80)
    return hi, uc, cam_
def fn_gallery():
    hi, uc = [], []; an = np.radians(np.linspace(-74, 74, 260)); yay_ = lambda r, z: np.stack([np.sin(an) * r, np.cos(an) * r, an * 0 + z], 1)
    # döşeme: taş levhalar, derzleri yosunlu; dışa taşan silme
    nr, na = 170, 900; r, a = np.meshgrid(np.linspace(1.2, 3.16, nr), np.radians(np.linspace(-76, 76, na)), indexing='ij'); P = np.stack([np.sin(a) * r, np.cos(a) * r, a * 0], -1).reshape(-1, 3); sr = (r - 1.2) / .49; k = np.floor(sr); de = np.degrees(a) + 76 + k * 7; g1 = np.minimum(np.abs((sr % 1.) - .5), 1) * 2; g2 = np.abs((de / 15.2) % 1. - .5) * 2; derz = np.maximum(ss(.955, .985, g1), ss(.972, .990, g2)).ravel(); ta = tek(k * 31 + np.floor(de / 15.2), 3)
    q = P; ge = fbm(q * 3.4, 5, 3); inc = fbm(q * 17, 4, 5); P = P + np.stack([ge * 0, ge * 0, .004 * ge + .0022 * inc - .012 * derz + .004 * (ta - .5)], 1); i = np.arange(nr * na).reshape(nr, na); F = np.stack([i[:-1, :-1], i[:-1, 1:], i[1:, 1:], i[1:, :-1]], -1).reshape(-1, 4); o = nesne('d', P, F[:, ::-1]); (dik(o)[:, 2].mean() < 0) and o.data.flip_normals(); c = mix(hx('8f8778'), hx('c4bba8'), ss(-.4, .4, ge + .4 * inc)[:, None]) * (.86 + .26 * ta)[:, None]; c = mix(c, hx('4a4a34'), (derz * .8)[:, None]); c = mix(c, c * hx('b0a184') * 1.3, (.6 * ss(.1, .5, fbm(q * 1.6, 4, 9)))[:, None]); boya(o, c.clip(0, 1)); o['metal'] = 0.; hi.append(o); uc.append(150)
    s = boru(yay_(3.15, -.07), .085, kes=22); v = kose(s); boya(s, mix(hx('7d7566'), hx('bdb39f'), ss(-.4, .4, fbm(v * 5, 5, 2))[:, None])); s['metal'] = 0.; hi.append(s); uc.append(150)
    o = boru(yay_(3.12, -.24), .075, kes=16); hi.append(boyali(o, '26302f', 0, .3, 4, .5)); uc.append(110)
    hi.append(pirinc(boru(yay_(3.0, 1.02), .046, kes=26), 'c29644')); uc.append(200)
    for z, rr in ((.16, .026), (.84, .022)): hi.append(boyali(boru(yay_(3.0, z), rr, kes=14), '26302f', 0, .3, z * 9, .5)); uc.append(110)
    for k in range(25):
        a = math.radians(-72 + 6 * k); x, y = math.sin(a) * 3., math.cos(a) * 3.
        if k % 6 == 0:
            hi.append(boyali(tasi(torna([(0, 0), (.085, 0), (.085, .03), (.052, .055), (.040, .12), (.040, .44), (.056, .47), (.056, .51), (.040, .54), (.040, .90), (.058, .94), (.050, .985), (0, .985)], 28, 170), (x, y, 0)), '26302f', 2, .3, k, .5)); uc.append(120); hi.append(pirinc(tasi(torna([(0, 1.03), (.030, 1.04), (.030, 1.07), (.070, 1.11), (.078, 1.15), (.062, 1.20), (.020, 1.225), (0, 1.226)], 32, 70), (x, y, 0)), 'c29644')); uc.append(70)
        else:
            hi.append(boyali(boru([(x, y, .14), (x, y, .86)], .0155, kes=12, n=60), '26302f', 2, .3, k, .5)); uc.append(12)
            if k % 3 == 0: o = boru([(math.cos(q) * .115, 0, math.sin(q) * .115) for q in np.linspace(0, 2 * np.pi, 65)], .014, kes=12); hi.append(pirinc(tasi(o, (x, y, .50), -math.degrees(a)), 'c29644')); uc.append(80)
    return hi, uc, []
OLC = {'fn_boat_a': (1024, .012), 'fn_boat_b': (1024, .012), 'fn_boat_c': (1024, .012), 'fn_gallery': (1024, .014), 'fn_harbor': (2048, .025), 'fn_rock_a': (512, .05), 'fn_rock_b': (512, .05)}
if __name__ == '__main__': magara.calis(ISTE or OLC, OLC, globals())
