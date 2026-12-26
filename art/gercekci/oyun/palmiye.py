"""Gerçekçi hindistan cevizi palmiyesi: her yaprakçık gerçek ağ (saydam resim yok), dördü tek dokuyu paylaşır (Env/palm).
python -B art/gercekci/oyun/palmiye.py [--onizle cikti.png]   (bpy, numpy, PIL)   → Resources/Env/{palm,t_palm_tall0..2}/<ad>.fbx + _lod.fbx, palm_basecolor.png, palm_normal.png
UV2: x = kuytuluk (gövde 0..1, yaprak 1..2: içinden ışık geçer) · y = rüzgârda salınma payı (m)."""
import bpy, sys, os, json, math, numpy as np
from PIL import Image
R = 'Assets/_Pofi/Resources'; N = 2048; X = dict(kabuk=(0, .25), y=(.25, .65, 4), kuru=(.65, .80, 2), sap=(.80, .89), koz=(.89, 1.0))
nz = np.linalg.norm; bir = lambda v: v / max(nz(v), 1e-9); kar = lambda a, b, t: a + (b - a) * t
Z = np.array([0, 0, 1.])


# ---------- doku ----------
def gur(h, w, us, sx, sy, tohum):
    """dikişsiz gürültü, 0..1 (sx, sy: iri leke boyu px)"""
    r = np.random.default_rng(tohum); f = np.fft.rfft2(r.standard_normal((h, w))); fy, fx = np.fft.fftfreq(h)[:, None] * sy, np.fft.rfftfreq(w)[None] * sx
    q = np.fft.irfft2(f / (1 + (fx ** 2 + fy ** 2) * 6.0) ** us, s=(h, w)); q -= q.mean(); return np.clip(.5 + q / (q.std() * 5), 0, 1)


def ss(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


def boya(*k):
    """[(t, (r,g,b))…] sRGB basamakları"""
    t = [a for a, _ in k]; return lambda q: np.stack([np.interp(q, t, [c[i] for _, c in k]) for i in range(3)], -1)


def doku():
    C, H = np.zeros((N, N, 3)), np.zeros((N, N)); x = lambda a, b: slice(int(a * N), int(b * N))
    # kabuk: yaprak izlerinin halkaları (4 m / karo, 44 halka), dikey çatlaklar, liken
    w = N // 4; v = np.arange(N)[:, None] / N; m = 44; r = np.random.default_rng(4); kay = np.cumsum(r.uniform(.75, 1.25, m)); kay = np.concatenate([[0], kay / kay[-1] * m])
    dal = (gur(N, w, 1.5, 260, 60, 1) - .5) * .9 + (gur(N, w, 1.2, 40, 24, 2) - .5) * .35; q = np.mod(np.interp(v, np.linspace(0, 1, m + 1), kay) + dal, m); f = q - np.floor(q); hal = np.floor(q).astype(int) % m
    basamak = ss(0, .10, f) * (1 - .55 * f); lif = gur(N, w, 1.1, 7, 90, 3); cat = ss(.40, .22, gur(N, w, 1.3, 22, 150, 5)); ince = gur(N, w, .8, 5, 5, 6); iri = gur(N, w, 1.6, 200, 300, 7); lik = ss(.60, .74, gur(N, w, 1.4, 60, 70, 8)) * (1 - cat)
    h = basamak * .62 + lif * .30 + ince * .10 - cat * .55; t = np.clip(.12 + basamak * .50 + (lif - .5) * .60 + (ince - .5) * .35 - cat * .26 + (iri - .5) * .30 + r.uniform(-.09, .09, m)[hal], 0, 1)
    c = boya((0, (74, 60, 47)), (.30, (112, 94, 75)), (.55, (141, 122, 101)), (.8, (178, 162, 141)), (1, (206, 195, 178)))(t); c = c * (1 - .55 * lik[..., None]) + np.array([172, 176, 154]) * .55 * lik[..., None]; C[:, x(*X['kabuk'])] = c; H[:, x(*X['kabuk'])] = h * 5.0
    # yaprakçıklar: v dipten uca; orta damar, koşut damarlar, uçta sararma, kenarda kuru leke
    def serit(u0, u1, n, renk, uc, kuru, tohum):
        for i in range(n):
            a, b = u0 + (u1 - u0) * i / n, u0 + (u1 - u0) * (i + 1) / n; s = x(a, b); W = s.stop - s.start; k = (np.arange(W)[None] + .5) / W * 2 - 1; e = np.abs(k); vv = 1 - v
            dam = gur(N, W, 1.0, 5, 700, tohum + i); lek = gur(N, W, 1.5, 60, 130, tohum + 20 + i); orta = np.exp(-(e / .055) ** 2); t = np.clip(.5 + (dam - .5) * .75 + (lek - .5) * .7, 0, 1)
            c = boya((0, renk[i][0]), (1, renk[i][1]))(t); yan = np.clip(ss(.70, 1.0, vv) * (.35 + .9 * lek) + ss(.90, 1.0, e) * ss(.35, .7, lek) * .7, 0, 1)[..., None] * uc[i]; c = c * (1 - yan) + np.array([176, 142, 70]) * yan
            ben = (ss(.66, .72, gur(N, W, 1.2, 12, 26, tohum + 40 + i)) * (.75 if kuru else .32))[..., None]; c = c * (1 - ben) + np.array([92, 66, 34]) * ben; c = c + orta[..., None] * (np.array([176, 184, 96]) - c) * (.25 if kuru else .62); C[:, s] = c; H[:, s] = (orta * 1.1 + (dam - .5) * .9 - e * .5) * 1.6
    serit(*X['y'], [((74, 108, 34), (124, 160, 60)), ((88, 120, 38), (142, 172, 68)), ((66, 100, 36), (112, 148, 60)), ((108, 130, 42), (164, 176, 76))], [.55, .75, .35, 1.], False, 100)
    serit(*X['kuru'], [((104, 74, 42), (168, 130, 82)), ((86, 60, 36), (146, 108, 66))], [.4, .4], True, 200)
    # sap: dipte kahve, sonra sarı yeşil
    s = x(*X['sap']); W = s.stop - s.start; g = gur(N, W, 1.0, 8, 260, 300); vv = 1 - v; C[:, s] = boya((0, (112, 84, 50)), (.16, (150, 132, 66)), (.4, (142, 150, 66)), (1, (128, 148, 62)))(np.clip(vv + (g - .5) * .16, 0, 1)) * (.80 + .4 * g)[..., None]; H[:, s] = g * 1.2
    # ceviz kabuğu ve lif
    s = x(*X['koz']); W = s.stop - s.start; g = gur(N, W, 1.0, 6, 120, 310); l = gur(N, W, 1.5, 70, 90, 311); C[:, s] = boya((0, (88, 74, 30)), (.45, (138, 128, 48)), (.75, (164, 142, 66)), (1, (140, 100, 56)))(np.clip(.45 + (l - .5) * 1.1 + (g - .5) * .5, 0, 1)); H[:, s] = g * 1.4
    gx, gy = np.roll(H, -1, 1) - np.roll(H, 1, 1), np.roll(H, -1, 0) - np.roll(H, 1, 0); n = np.stack([-gx, gy, np.full_like(gx, 1.15)], -1); n /= nz(n, axis=-1, keepdims=True)
    d = f'{R}/Env/palm'; Image.fromarray(np.clip(C, 0, 255).astype(np.uint8)).save(f'{d}/palm_basecolor.png', optimize=True); Image.fromarray(((n * .5 + .5) * 255).astype(np.uint8)).resize((1024, 1024), Image.LANCZOS).save(f'{d}/palm_normal.png', optimize=True)


# ---------- ağ ----------
class Ag:
    def __init__(s): s.p, s.n, s.u, s.w, s.f = [], [], [], [], []
    def k(s, p, n, u, w): s.p.append(p); s.n.append(bir(n)); s.u.append(u); s.w.append(w); return len(s.p) - 1
    def boru(s, P, r, yan, u0, u1, vf, wf, kapak=False):
        """P boyunca halkalar; r(i) yarıçap; u u0..u1; v = vf(i)"""
        on = None; yk = None
        for i, p in enumerate(P):
            t = bir(P[min(i + 1, len(P) - 1)] - P[max(i - 1, 0)]); yk = bir(np.cross(t, Z if yk is None and abs(t[2]) < .9 else np.array([0, 1., 0]) if yk is None else np.cross(yk, t))); b = np.cross(t, yk); eg = (r(min(i + 1, len(P) - 1)) - r(max(i - 1, 0))) / max(nz(P[min(i + 1, len(P) - 1)] - P[max(i - 1, 0)]), 1e-6); h = []
            for j in range(yan + 1): a = j / yan * 2 * math.pi; d = yk * math.cos(a) + b * math.sin(a); h.append(s.k(p + d * r(i), d - t * eg, (kar(u0, u1, j / yan), vf(i)), wf(i)))
            if on: [s.f.extend([(on[j], on[j + 1], h[j]), (on[j + 1], h[j + 1], h[j])]) for j in range(yan)]
            on = h


def yaprakcik(a, o, yon, boy, en, seg, ser, sal, ao, kivir, r):
    """ince uzun şerit: V katlı görünsün diye iki kenarın dikeyi ayrı yöne bakar; ucu tek köşe"""
    t = bir(yon); yan = bir(np.cross(t, -Z)); p, y = o.copy(), t.copy(); on = None; u0, u1 = ser
    for i in range(seg + 1):
        f = i / seg; w = en * (0 if i == seg else math.sin(min(1, f * 2.4 + .30) * 1.5708) * (1 - f ** 2.6)); n = bir(np.cross(yan, y)); n = n if n[2] > -.2 else -n; s_ = (1 + ao * (1 - .15 * (1 - f)), sal + .11 * f)
        if i == seg: h = a.k(p, n, ((u0 + u1) / 2, .985), s_); a.f.append((on[0], on[1], h)); break
        L, Q = a.k(p - yan * w, n - yan * .42, (u0, .015 + .97 * f), s_), a.k(p + yan * w, n + yan * .42, (u1, .015 + .97 * f), s_)
        if on: a.f += [(on[0], on[1], L), (L, on[1], Q)]
        on = (L, Q); p = p + y * boy / seg; y = bir(y - Z * kivir / seg)


def dal(a, r, taban, yon, boy, kuru, ayr, kaba, diri=1., yb=1.):
    """diri < 1: dal az sarkar (hurma); yb: yaprakçık boyu payı"""
    n = 16; y = bir(yon); P, D = [taban], [y]; eg = (2.7 if kuru else 1.6) * r.uniform(.85, 1.2) * diri
    for i in range(n): f = i / n; y = bir(y - Z * eg / n * (.35 + 1.4 * f)); P.append(P[-1] + y * boy / n); D.append(y)
    ad = 4 if kaba else 2; sel = list(range(0, n + 1, ad)); ic = lambda i: .42 + .58 * min(1, sel[i] / n * 2.2); u = X['kuru'] if kuru else X['sap']; ub = (u[0] + .01, u[0] + .05) if kuru else (u[0] + .005, u[1] - .005)
    a.boru([P[i] for i in sel], lambda i: boy * .0135 * (1 - sel[i] / n * .86) * (1.9 if i == 0 else 1), 3, ub[0], ub[1], lambda i: .01 + .98 * sel[i] / n, lambda i: (ic(i), (sel[i] / n) ** 1.7 * .30))
    for i in range(ayr):
        f = .12 + .88 * (i + .5) / ayr; q = f * n; j = min(n - 1, int(q)); o = kar(P[j], P[j + 1], q - j); dy = D[j]; yan = bir(np.cross(dy, Z)); ust = bir(np.cross(yan, dy)); L = boy * .285 * math.sin(min(1, f * 1.15 + .13) * 2.55) ** .7 * r.uniform(.86, 1.1) * yb + .05
        for s in (-1, 1):
            if r.random() < (.24 if kuru else .03): continue
            b = yan * s + dy * kar(.45, 1.5, f) + ust * (kar(.42, .10, f) * (-1 if kuru else 1) + (r.random() - .5) * .24)
            k = X['kuru'] if kuru else X['y']; e = (k[1] - k[0]) / k[2]; t = int(r.integers(k[2])) if kuru or r.random() < .22 else int(r.integers(3)); ser = (k[0] + e * t + .008, k[0] + e * (t + 1) - .008)
            yaprakcik(a, o, b, L, boy * (.033 if kaba else .0128) * r.uniform(.85, 1.15), 1 if kaba else 2, ser, f ** 1.7 * .30, (.45 + .55 * min(1, f * 1.8)) * (.8 if kuru else 1), 1.5 if kuru else .62 + r.random() * .45, r)


def palmiye(tohum, boy, uc, dalboy, nd, ayr, kuru, kaba, kal):
    """boy: tepenin yüksekliği; uc: tepenin yatay kayması (x, y); kal: gövde kalınlığı (dip, tepe)"""
    r = np.random.default_rng(tohum); a = Ag(); M = (7 if kaba else 18); uc = np.array([uc[0], uc[1], 0.]); yan = bir(np.array([-uc[1], uc[0], 0]))
    P = [uc * (1 - (1 - i / M) ** 1.75) * .97 + yan * math.sin(i / M * 3.1) * boy * .018 + Z * (i / M * (boy + .35) - .35) for i in range(M + 1)]; yk = [0]; [yk.append(yk[-1] + nz(P[i + 1] - P[i])) for i in range(M)]
    rad = lambda i: kar(kal[0], kal[1], (yk[i] / yk[-1]) ** .7) + kal[0] * .95 * math.exp(-max(yk[i] - .25, 0) * 3.2) + (kal[1] * .30 if i >= M else 0)
    a.boru(P, rad, 7 if kaba else 14, X['kabuk'][0] + .001, X['kabuk'][1] - .001, lambda i: yk[i] / 4, lambda i: ((.55 if yk[i] < .4 else 1) * (1 - .5 * (yk[i] / yk[-1]) ** 9), .10 * (yk[i] / yk[-1]) ** 3)); T = P[-1]; es = .10
    # lif yastığı ve eski sap dipleri, cevizler
    u = X['koz']
    def top(c, rr, sv, ao, uz=1.):
        hk = 4 if kaba else 6; a.boru([c + Z * rr * uz * math.cos(math.pi * (1 - i / hk)) for i in range(hk + 1)], lambda i: max(rr * math.sin(math.pi * i / hk), .002), 6 if kaba else 9, u[0] + .008, u[1] - .008, lambda i: sv + .22 * i / hk, lambda i: (ao, es))
    top(T + Z * .02, kal[1] * 1.55, .0, .45, 1.2); nk = 0 if kaba and boy > 8 else 7
    for i in range(nk): q = i * 2.4 + r.random() * .5; top(T + np.array([math.cos(q), math.sin(q), 0]) * (kal[1] + .085) + Z * r.uniform(-.24, -.10), dalboy * r.uniform(.038, .047), r.random() * .7, .72, 1.18)
    for i in range(nd + kuru):
        k = i >= nd; f = i / max(nd - 1, 1); az = i * 2.39996 + r.uniform(-.2, .2); el = math.radians(r.uniform(-62, -34)) if k else math.radians(kar(82, -14, f ** .8) + r.uniform(-7, 7)); d = np.array([math.cos(az) * math.cos(el), math.sin(az) * math.cos(el), math.sin(el)])
        dal(a, r, T + np.array([math.cos(az), math.sin(az), 0]) * kal[1] * (.35 + .5 * f) + Z * kar(.14, -.02, f), d, dalboy * (r.uniform(.72, .9) if k else kar(.80, 1.04, min(1, f * 2.2)) * r.uniform(.94, 1.06)), k, ayr if not k else int(ayr * .7), kaba)
    return a


def yaz(a, yol):
    # yüzün önü köşe dikeyleriyle aynı yana baksın (ışık iki yüzde de doğru)
    q, n, f = np.array(a.p), np.array(a.n), np.array(a.f); g = np.cross(q[f[:, 1]] - q[f[:, 0]], q[f[:, 2]] - q[f[:, 0]]); ters = np.einsum('ij,ij->i', g, n[f].sum(1)) < 0; f[ters] = f[ters][:, ::-1]; a.f = f.tolist()
    bpy.ops.wm.read_factory_settings(use_empty=True); m = bpy.data.meshes.new('model'); m.from_pydata([tuple(p) for p in a.p], [], a.f); m.polygons.foreach_set('use_smooth', [True] * len(m.polygons)); li = np.array([l.vertex_index for l in m.loops])
    for ad, d in (('UVMap', np.array(a.u)), ('ek', np.array(a.w))): l = m.uv_layers.new(name=ad); q = d[li].astype(np.float32).copy(); q[:, 1] = 1 - q[:, 1] if ad == 'UVMap' else q[:, 1]; l.data.foreach_set('uv', q.ravel())
    m.normals_split_custom_set_from_vertices([tuple(n) for n in a.n]); o = bpy.data.objects.new('model', m); bpy.context.scene.collection.objects.link(o); o.select_set(True); bpy.context.view_layer.objects.active = o
    bpy.ops.export_scene.fbx(filepath=yol, use_selection=True, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='FACE', add_leaf_bones=False); return o


AGAC = {  # ad: (tohum, tepe yüksekliği, tepe kayması, dal boyu, dal, yaprakçık/yan, kuru dal, gövde dip/tepe)
    'palm': (7, 5.0, (1.45, 0), 2.55, 24, 29, 3, (.165, .105)), 't_palm_tall0': (11, 8.3, (1.6, .1), 2.9, 25, 28, 4, (.170, .105)),
    't_palm_tall1': (23, 11.7, (1.9, -1.6), 3.1, 25, 28, 4, (.185, .110)), 't_palm_tall2': (31, 14.6, (-2.9, -.9), 3.3, 26, 28, 5, (.200, .115))}
if __name__ == '__main__':
    a_ = sys.argv[1:]; doku() if '--yalniz-ag' not in a_ else None; boylar = json.load(open(f'{R}/Data/env_v6_sizes.json'))
    for ad, (t, b, uc, db, nd, ay, ku, kal) in AGAC.items():
        for kaba in (True, False):
            g = palmiye(t, b, uc, db, nd if not kaba else nd - 2, ay if not kaba else 13, ku if not kaba else 2, kaba, kal); yaz(g, f'{R}/Env/{ad}/{ad}{"_lod" if kaba else ""}.fbx'); p = np.array(g.p); print('PALM', ad, 'uzak' if kaba else 'yakın', 'üçgen', len(g.f), 'köşe', len(p), p.min(0).round(2), p.max(0).round(2))
        if ad in boylar: boylar[ad] = round(float(np.ptp(p[:, 2])), 4)
    json.dump(boylar, open(f'{R}/Data/env_v6_sizes.json', 'w'), indent=1, ensure_ascii=False)
