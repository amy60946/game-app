"""Karakterleri kliplerle oynatır, kareleri png yazar.
python oynat.py <klasör> <en> <boy> <bak z,genişlik[,eğim]> <örnek> <kare sayısı | hepsi> ad:klip[:dönüş[:x[:kaçkez]]] ...
Klipler: idle walk run jump happy wave sleep o1 o2. Kareler 30/sn; aynı sahnede en uzun klip bitene kadar döngüler sürer."""
import sys, os, time, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import karakterler as K, klipler as C; from iskelet import Iskelet; from sahne import *; from mathutils import Matrix; from scipy.spatial import cKDTree
from sdf import normals
kl, W, H, cam, SMP, kac = sys.argv[1], int(sys.argv[2]), int(sys.argv[3]), [float(q) for q in sys.argv[4].split(',')], int(sys.argv[5]), sys.argv[6]; os.makedirs(kl, exist_ok=True); t0 = time.time()


class Oyuncu:
    def __init__(s, a):
        q = a.split(':') + [''] * 5; s.ad, s.kn = q[0], q[1]; s.don, s.x = float(q[2] or 0), float(q[3] or 0); m = s.m = getattr(K, s.ad)(); s.i = Iskelet(s.ad, m); s.P = C.klip(s.ad, s.kn); s.dongu = s.kn in C.DONGU; s.E = s.i.zincir_coz(s.P, C.FPS, s.dongu, C.K[C.kim(s.ad)]['yay'])
        yer = Matrix.Translation((s.x, 0, 0)) @ Matrix.Rotation(np.radians(s.don), 4, 'Z'); s.o = [ag(s.ad, m.v, m.f, m.c, M[getattr(m, 'mal', 'deri')], yer)]
        for v, f, c, q in m.ek: s.o.append(ag(s.ad + 'e', v, f, c, M[q], yer))
        TY = float(os.environ.get('TUY', 1)); s.T = m.tuyler(**(m.tel | dict(n=int(m.tel['n'] * TY)))) if m.tel else None
        if s.T: j = cKDTree(m.v).query(s.T[0][:, 0])[1]; s.tw = (np.repeat(s.i.wi[j], s.T[0].shape[1], 0), np.repeat(s.i.ww[j], s.T[0].shape[1], 0)); tuy(s.ad + 'tuy', s.T[0], s.T[1], getattr(m, 'kalin', .0011) * TY ** -.5, yer); s.to = bpy.data.objects[-1] if False else [o for o in sc.objects if o.name.startswith(s.ad + 'tuy')][-1]
        s.es = []
        for tur, kem, t1, t2 in C.ESYA.get((C.kim(s.ad), s.kn), ()):
            v, f, c = esya(tur); s.es.append((ag(tur, v, f, c, M['parlak'], yer), kem, t1, t2, yer, tur))
        s.iz = []
        s.dal = []
        if hasattr(m, 'dalga0'):
            for j in range(3): t = M['yumusak'].copy(); t.node_tree.nodes['Principled BSDF'].inputs['Emission Color'].default_value = (1, .80, .30, 1); s.o[m.dalga0 + 1 + j].data.materials[0] = t; s.dal.append(t)
        if s.kn in ('walk', 'run'):                       # yerde akan benekler: ayağın yere bastığı okunur
            kk = C.K[C.kim(s.ad)][s.kn]; s.yol = 2 * kk[1]; rng = np.random.default_rng(3); V, F = [], []
            for u in range(9):
                bx, by, br = rng.uniform(-.42, .42), rng.uniform(0, s.yol), rng.uniform(.016, .034)
                for d in range(-3, 4):
                    n = len(V); V += [(bx + br * np.cos(w) * 1.2, by + d * s.yol + br * np.sin(w), .0015) for w in np.linspace(0, 2 * np.pi, 14, endpoint=False)]; F += [(n, n + w, n + w + 1) for w in range(1, 13)]
            s.iz = ag('iz', np.array(V), np.array(F), np.tile([[.70, .80, .82]], (len(V), 1)), M['mat'], yer); s.yer = yer

    def kare(s, n):
        n = n % len(s.P) if s.dongu else min(n, len(s.P) - 1); p, i, m = s.P[n], s.i, s.m; G = i.coz(p, s.E[n]); v = i.agiz(m.v, p); b = p.get('burun', 0.); B = None
        if b: B = m.donus(np.array(m.burun)); w = lambda x: np.exp(-(((x - B) / .10) ** 2).sum(1))[:, None]; v = v + w(v) * [0, 0, .018 * b]
        _yaz(s.o[0], i.uygula(G, v, i.wi, i.ww))
        for j, q in enumerate(p['isik'] if isinstance(p.get('isik'), tuple) else ()): s.dal[j].node_tree.nodes['Principled BSDF'].inputs['Emission Strength'].default_value = 1.6 * q
        yz = i.yuz(p)
        for j, (x, f, c, q) in enumerate(m.ek):
            if m.yuz0 <= j < m.yuz0 + 6:
                x, _, c, _ = yz[j - m.yuz0]
                if (j - m.yuz0) % 3: s.o[j + 1].data.color_attributes['Col'].data.foreach_set('color', np.c_[lin(c), np.ones(len(c))].astype(np.float32).ravel())
            else:
                x = i.agiz(x, p)
                if B is not None: x = x + w(x) * [0, 0, .018 * b]
            _yaz(s.o[j + 1], i.uygula(G, x, *i.ek_w[j]))
        if s.T: x = s.T[0].reshape(-1, 3); x = i.agiz(x, p); x = i.uygula(G, x, *s.tw); d = s.to.data; d.attributes['position'].data.foreach_set('vector', x.astype(np.float32).ravel()); d.update_tag()
        for o, kem, t1, t2, yer, tur in s.es:                     # avucun önünde taşınır, belirip kaybolurken yumuşak büyür
            t = n / C.FPS; b = float(np.clip((t - t1) / .12, 0, 1) * np.clip((t2 - t) / .15, 0, 1)); o.hide_render = b <= 0; q = np.mean([G[k][0] @ (i.B[k]['p'] * .25 + i.B[k]['u'] * .75) + G[k][1] for k in kem], 0) + [0, -.075, .04 if len(kem) > 1 else .055 if tur != 'kehribar' else .125]
            o.matrix_world = yer @ Matrix.Translation(q) @ Matrix.Scale(max(b, .001), 4)
        if s.iz: s.iz.matrix_world = s.yer @ Matrix.Translation((0, s.yol * ((n % len(s.P)) / len(s.P)), 0))


def esya(tur):
    from ekler import kure
    if tur == 'kabuk':                                       # tarak kabuğu: yivli yelpaze
        u = np.radians(np.linspace(-72, 72, 91)); w = np.linspace(0, 1, 24); U, Q = np.meshgrid(u, w); R = .125 * Q * (1 + .05 * np.cos(U * 7.5 * 2) * Q); V = []; F = []; n = len(u)
        for sg in (1, -1): V.append(np.stack([R * np.sin(U), -sg * .042 * np.sin(np.pi * Q ** .8) * (1 + .30 * np.cos(U * 15) * Q), R * np.cos(U) - .05], -1).reshape(-1, 3)); b = len(F) and n * len(w); F += [t for a in range(len(w) - 1) for k in range(n - 1) for j in [b + a * n + k] for t in ((j, j + 1, j + n + 1)[::sg], (j, j + n + 1, j + n)[::sg])]
        c = np.where((np.cos(U * 15) > 0)[..., None], [1., .62, .58], [1., .82, .74]); return np.vstack(V), np.array(F), np.vstack([c.reshape(-1, 3)] * 2)
    r, k = dict(meyve=((.052, .052, .050), 'E2463F'), fistik=((.040, .040, .056), 'C98B43'), kehribar=((.085, .070, .078), 'FFB52E'))[tur]; v, f, c, _ = kure((0, 0, 0), r, renk=k, mal='parlak'); return v, f, c


def _yaz(o, v): o.data.vertices.foreach_set('co', v.astype(np.float32).ravel()); o.data.update()


O = [Oyuncu(a) for a in sys.argv[7:]]; N = max(len(o.P) for o in O); print('kurulum', round(time.time() - t0, 1), N, 'kare', flush=True); kur(cam, W, H, SMP); sc.render.use_persistent_data = os.environ.get('KALICI') == '1'
if kac.startswith('hepsi:'): N, kac = int(kac[6:]), 'hepsi'
KR = range(N) if kac == 'hepsi' else [round(j * (N - 1) / max(int(kac) - 1, 1)) for j in range(int(kac))] if kac[0] != '@' else [int(q) for q in kac[1:].split(',')]
for n in KR:
    y = f'{kl}/{n:04d}.png'
    if kac == 'hepsi' and os.path.exists(y): continue
    [o.kare(n) for o in O]; sc.render.filepath = y; bpy.ops.render.render(write_still=True)
print('bitti', round(time.time() - t0, 1), flush=True)
