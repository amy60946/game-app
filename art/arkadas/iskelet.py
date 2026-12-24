"""İskelet, ağırlık ve poz: beş karakter aynı kemik düzenini kullanır; ekler (kuyruk, kulak, huni, baş kolu) zincirdir.

Dönüşler dinlenme duruşunun dünya eksenindedir: +rx öne eğilme, +ry (sol +x) yana, +rz sola dönme. Yalnız numpy: hem film hem FBX dışa aktarımı bunu kullanır."""
import numpy as np
from scipy.spatial import cKDTree
from scipy.interpolate import PchipInterpolator
from model import smooth, rot
from sdf import spline
from ekler import goz, kapak

T = {      # kaynak ölçüde eklemler (sol yan); kol: omuz dirsek bilek uç · bac: kalça diz bilek uç
 'cit': dict(kol=[(.17, .02, .83), (.30, -.03, .71), (.345, -.16, .56), (.33, -.22, .44)], bac=[(.12, .03, .42), (.15, .01, .26), (.155, 0, .10), (.165, -.20, .05)], boyun=1.0, kalca=.46,
    zincir=dict(kulakL=('bas', [(.33, .045, 1.42), (.48, .05, 1.55), (.60, .055, 1.685)]), kulakR=('bas', [(-.33, .045, 1.42), (-.48, .05, 1.55), (-.60, .055, 1.685)]), kuyruk=('kalca', [(0, .20, .50), (.10, .40, .50), (.30, .50, .66), (.42, .46, .90), (.43, .345, 1.14)]))),
 'seki': dict(kol=[(.15, .01, .99), (.30, -.03, .84), (.38, -.14, .66), (.395, -.20, .46)], bac=[(.115, .02, .56), (.157, .01, .33), (.16, 0, .12), (.165, -.19, .04)], boyun=1.09, kalca=.60,
    zincir=dict(kuyruk=('kalca', [(0, .16, .60), (-.09, .33, .43), (-.22, .46, .30), (-.42, .46, .24), (-.58, .38, .28), (-.64, .30, .38)]))),
 'tini': dict(kol=[(.235, 0, .83), (.40, -.035, .72), (.525, -.13, .56), (.585, -.19, .455)], bac=[(.155, .01, .34), (.165, 0, .22), (.17, 0, .11), (.175, -.20, .06)], boyun=.95, kalca=.40,
    zincir=dict(huniL=('bas', [(.17, .01, 1.38), (.33, .02, 1.485), (.528, -.12, 1.37)]), huniR=('bas', [(-.155, .01, 1.39), (-.26, .03, 1.565), (-.448, -.092, 1.566)]))),
 'komur': dict(kol=[(.21, .03, .88), (.36, -.02, .73), (.416, -.14, .54), (.415, -.25, .30)], bac=[(.15, .03, .36), (.16, .01, .22), (.16, 0, .11), (.17, -.24, .06)], boyun=1.05, kalca=.45,
    zincir=dict(kuyruk=('kalca', [(0, .26, .46), (0, .36, .47), (0, .44, .53)]))),
 'okti_kisa4': dict(kol=[(.15, .03, .755), (.445, .02, .61), (.655, .005, .458), (.72, -.036, .272)], bac=[(.118, .03, .44), (.166, .032, .25), (.178, .005, .10), (.20, -.20, .06)], boyun=.90, kalca=.50),
 'okti_uzun4': dict(kol=[(.09, .005, .955), (.335, .01, .795), (.535, .005, .60), (.61, -.032, .39)], bac=[(.078, .01, .64), (.130, .002, .34), (.148, -.005, .10), (.175, -.21, .06)], boyun=1.07, kalca=.72)}


def R3(rx=0, ry=0, rz=0): return rot(rx, ry, rz)


def rv(p):
    """dönüş vektörü (radyan) → matris"""
    a = np.linalg.norm(p)
    if a < 1e-9: return np.eye(3)
    k = p / a; K = np.array([[0, -k[2], k[1]], [k[2], 0, -k[0]], [-k[1], k[0], 0]]); return np.eye(3) + np.sin(a) * K + (1 - np.cos(a)) * K @ K


def arasi(a, b):
    """a yönünü b yönüne götüren en kısa dönüş"""
    a = a / np.linalg.norm(a); b = b / np.linalg.norm(b); c = np.cross(a, b); s = np.linalg.norm(c); return rv(c / max(s, 1e-9) * np.arctan2(s, a @ b))


class Iskelet:
    def __init__(s, ad, m):
        s.ad, s.m = ad, m; q = T[ad]; D = m.donus; s.ayna = np.array([-1, 1, 1.]); B = s.B = {}; s.sira = []; okti = ad.startswith('okti')
        def ekle(n, ana, bas, uc): B[n] = dict(ana=ana, p=np.array(bas, float), u=np.array(uc, float)); s.sira.append(n)
        zk, zb = q['kalca'], q['boyun']; zg = zk + (zb - zk) * .52; P = lambda z, y=.02: D((0, y, z))
        ekle('kok', None, (0, 0, 0), P(zk)); ekle('kalca', 'kok', P(zk), P(zk + (zg - zk) * .5)); ekle('bel', 'kalca', P(zk + (zg - zk) * .5), P(zg)); ekle('gogus', 'bel', P(zg), P(zb - .02)); ekle('bas', 'gogus', P(zb - .02), P(1.6))
        for sd, sg in (('L', 1), ('R', -1)):
            k = [D(np.array(p) * [sg, 1, 1]) for p in q['kol']]; b = [D(np.array(p) * [sg, 1, 1]) for p in q['bac']]
            for i, n in enumerate(('kolU', 'kolA', 'el')): ekle(n + sd, 'gogus' if i == 0 else ('kolU', 'kolA')[i - 1] + sd, k[i], k[i + 1])
            for i, n in enumerate(('bacU', 'bacA', 'ayak')): ekle(n + sd, 'kalca' if i == 0 else ('bacU', 'bacA')[i - 1] + sd, b[i], b[i + 1])
        s.Z = {}
        zin = dict(q.get('zincir', {}))
        if okti:
            for l in m.L:
                if l.name.startswith('head'): zin[l.name] = ('bas', [l.c[int(round(x * (len(l.c) - 1)))] for x in (.14, .42, .70, 1.)])
        for n, (ana, pts) in zin.items():
            pts = [D(p) for p in pts]; s.Z[n] = [f'{n}{i}' for i in range(len(pts) - 1)]
            for i in range(len(pts) - 1): ekle(f'{n}{i}', ana if i == 0 else f'{n}{i - 1}', pts[i], pts[i + 1])
        s.no = {n: i for i, n in enumerate(s.sira)}; s.W = s._okti_agirlik() if okti else s._agirlik(); s._ekler(); s.taban = {}
        for sd in 'LR':
            w = s.W[:, s.no['ayak' + sd]] > .4; q_ = m.v[w]; s.taban[sd] = q_[q_[:, 2] < .05][::5] * [1, 1, 1] - [0, 0, max(0, q_[:, 2].min())]
        if 'kuyruk' in s.Z:
            s.kuy = []
            for n in s.Z['kuyruk']: w = np.argmax(s.W, 1) == s.no[n]; q_ = m.v[w]; q_ = q_[::max(1, len(q_) // 150)]; s.kuy.append(q_)
            if hasattr(m, 'kuy0'): X = np.vstack([e[0] for e in m.ek[m.kuy0:]])[::9]; u = np.array([np.linalg.norm(X - (s.B[n]['p'] + s.B[n]['u']) / 2, axis=1) for n in s.Z['kuyruk']]).argmin(0); s.kuy = [X[u == i] for i in range(4)]

    # ---- ağırlık
    def _zincir(s, W, sec, g, v, ad, gen):
        """grup ağırlığını zincir boyunca kemiklere böler: eklem düzlemine uzaklığa göre yumuşak geçiş"""
        k = np.ones(len(v))
        for i, n in enumerate(ad):
            if i + 1 < len(ad):
                a = s.B[n]; b = s.B[ad[i + 1]]; t = (a['u'] - a['p']) / np.linalg.norm(a['u'] - a['p']) + (b['u'] - b['p']) / np.linalg.norm(b['u'] - b['p']); t /= np.linalg.norm(t); x = smooth(-gen, gen, (v - b['p']) @ t)
            else: x = 0.
            W[sec, s.no[n]] += g * k * (1 - x); k = k * x

    def _grup(s, G, v):
        W = np.zeros((len(v), len(s.sira))); al = slice(None)
        for sd in 'LR': s._zincir(W, al, G['kol' + sd], v, ['kolU' + sd, 'kolA' + sd, 'el' + sd], .055); s._zincir(W, al, G['bac' + sd], v, ['bacU' + sd, 'bacA' + sd, 'ayak' + sd], .035)
        s._zincir(W, al, G['govde'], v, ['kalca', 'bel', 'gogus'], .10); W[:, s.no['bas']] += G['bas']
        for n, z in s.Z.items():
            if n in G: s._zincir(W, al, G[n], v, z, .05)
        return W / W.sum(1, keepdims=True)

    def _agirlik(s):
        m = s.m; v = m.v0; ds, gr = [], []; q = T[s.ad]; s.rapor = []
        for i, p, sd in m._aynali():
            if p.oy: continue
            c = (p.c if p.tip == 'e' else p.pts[0]) * [sd, 1, 1]; son = c if p.tip == 'e' else p.pts[-1] * [sd, 1, 1]; Y = 'L' if son[0] > 0 else 'R'; g = 'govde'
            if c[2] > q['boyun'] + .08:
                g = 'bas'
                for n, (ana, pts) in q['zincir'].items():
                    if ana == 'bas' and min(np.linalg.norm(son - w) for w in [np.array(x) for x in pts[1:]]) < .16: g = n
            elif 'kuyruk' in q['zincir'] and (son[1] if p.tip == 'e' else max(x[1] for x in p.pts)) > .30: g = 'kuyruk'
            elif c[2] > .30 and min(np.linalg.norm(son - np.array(x) * [1 if Y == 'L' else -1, 1, 1]) for x in q['kol'][1:]) < .13 or (p.tip == 't' and c[2] > .75 and abs(son[0]) > .25): g = 'kol' + Y
            elif c[2] < q['kalca'] + .02 and abs(c[0]) > .08: g = 'bac' + Y
            d, _ = p.d(v[:, 0] * sd, v[:, 1], v[:, 2]); ds.append(d); gr.append(g); s.rapor.append((g, tuple(np.round(son, 2))))
        ds = np.array(ds); w = np.exp(-(ds - ds.min(0)) / .016); w /= w.sum(0); G = {g: w[[i for i, x in enumerate(gr) if x == g]].sum(0) for g in set(gr)}
        for g in ('kolL', 'kolR', 'bacL', 'bacR', 'govde', 'bas'): G.setdefault(g, np.zeros(len(v)))
        return s._yumusat(s._grup(G, m.v))

    def _okti_agirlik(s):
        m = s.m; v = m.v; n_ = [l.name for l in m.L]; ds = []; H = m.F.part; import copy; Pf = copy.copy(m.F); Pf.d = H; hb = 1 - np.clip(Pf.sample(v), 0, 1)
        for l in m.L: d, j = cKDTree(l.c).query(v); ds.append(d - l.r[j])
        ds = np.array(ds); G = {g: np.zeros(len(v)) for g in ('kolL', 'kolR', 'bacL', 'bacR', 'govde', 'bas')}; bod = 1 - hb; zb = T[s.ad]['kalca']
        dh = ds[[i for i, x in enumerate(n_) if x.startswith('head')]].min(0)
        for sd in 'LR':                                                # kol ve bacak yüzeyi başa bağlanamaz
            a = np.minimum(ds[n_.index('arm' + sd)], ds[n_.index('thumb' + sd)]); k = s.B['kolU' + sd]; e = k['u'] - k['p']; x = (v - k['p']) @ e / (e @ e); hb = hb * (1 - np.maximum(smooth(.05, .02, a), a < .10) * smooth(.30, .45, x) * (v[:, 2] < .74) * (a < dh)); hb = hb * smooth(zb - .12, zb - .04, v[:, 2])
        bod = 1 - hb
        for sd in 'LR':
            a = np.minimum(ds[n_.index('arm' + sd)], ds[n_.index('thumb' + sd)]); g = ds[n_.index('leg' + sd)]; sg = 1 if sd == 'L' else -1; k = s.B['kolU' + sd]; e = (k['u'] - k['p']); L_ = np.linalg.norm(e); x = (v - k['p']) @ e / L_
            G['kol' + sd] = bod * np.maximum(smooth(.045, .0, a), smooth(.38, .52, x) * (a < .14)) * smooth(-.01, .11, x) * (v[:, 0] * sg > 0); u = s.B['bacU' + sd]; G['bac' + sd] = bod * np.maximum(smooth(.05, .0, g), smooth(u['p'][2] - .10, u['p'][2] - .22, v[:, 2])) * smooth(u['p'][2] + .02, u['p'][2] - .10, v[:, 2]) * smooth(-.012, .03, v[:, 0] * sg) * (1 - G['kol' + sd])
        G['govde'] = np.clip(bod - sum(G[g] for g in ('kolL', 'kolR', 'bacL', 'bacR')), 0, 1); kal = hb.copy()
        for l, d in zip(m.L, ds):
            if not l.name.startswith('head'): continue
            c = np.array(s.B[l.name + '0']['p']); t = s.B[l.name + '0']['u'] - c; t /= np.linalg.norm(t); u = cKDTree(l.c).query(v)[1] / (len(l.c) - 1); w = hb * smooth(.022, -.004, d - np.minimum(0, 0)) * smooth(.10, .26, u) * (d <= ds[[i for i, x in enumerate(n_) if x.startswith('head')]].min(0) + 1e-9); G[l.name] = w; kal = kal - w
        G['bas'] = np.clip(kal, 0, 1); return s._yumusat(s._grup(G, v), 3)

    def _yumusat(s, W, n=2):
        f = s.m.f; e = np.vstack([f[:, [0, 1]], f[:, [1, 2]], f[:, [2, 0]]]); from scipy.sparse import csr_matrix, diags
        A = csr_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), shape=(len(W), len(W))); A = diags(1 / np.maximum(np.asarray(A.sum(1)).ravel(), 1)) @ A
        for _ in range(n * 4): W = .4 * W + .6 * (A @ W)
        i = np.argsort(-W, 1)[:, :4]; w = np.take_along_axis(W, i, 1); w /= w.sum(1, keepdims=True); s.wi, s.ww = i, w; return W

    def _ekler(s):
        m = s.m; kd = cKDTree(m.v); s.ek_w = []
        for i, (v, f, c, q) in enumerate(m.ek):
            if m.yuz0 <= i < m.yuz0 + 6: s.ek_w.append((np.full((len(v), 1), s.no['bas']), np.ones((len(v), 1)))); continue
            if hasattr(m, 'kuy0') and i >= m.kuy0:                        # kozalak pulu tek parça döner
                W = np.zeros((1, len(s.sira))) if i > m.kuy0 else np.zeros((len(v), len(s.sira))); x = v.mean(0)[None] if i > m.kuy0 else v; s._zincir(W, slice(None), np.ones(len(x)), x, s.Z['kuyruk'], .07); W = np.repeat(W, len(v), 0) if i > m.kuy0 else W; k = np.argsort(-W, 1)[:, :3]; w = np.take_along_axis(W, k, 1); s.ek_w.append((k, w / w.sum(1, keepdims=True))); continue
            j = kd.query(v if len(v) > 6000 else v.mean(0)[None])[1] if not (s.ad == 'tini' and i >= m.yuz0 + 7) else kd.query(v)[1]
            if len(j) == 1: j = np.repeat(j, len(v))
            if s.ad.startswith('okti') and i == 0:                       # vantuz: tek nokta gibi taşınır
                n = 0; b = np.concatenate([[0], np.cumsum(np.bincount(m.sk_no))]); j = np.concatenate([np.repeat(kd.query(v[a_:b_].mean(0))[1], b_ - a_) for a_, b_ in zip(b[:-1], b[1:]) if b_ > a_])
            s.ek_w.append((s.wi[j], s.ww[j]))

    # ---- poz
    def coz(s, p, ek=None):
        """poz sözlüğü → kemik başına (R, t): x' = R x + t. otur: kalça tam yere değene kadar iner"""
        if not p.get('otur'): return s._coz(p, ek)
        if not hasattr(s, 'dip'): w = s.W[:, [s.no[n] for n in ('kalca', 'bel', 'bacUL', 'bacUR')]].sum(1) > .8; w &= s.m.v[:, 1] < .15; q = np.flatnonzero(w)[::7]; s.dip = (s.m.v[q], s.wi[q], s.ww[q])
        p = dict(p)
        for _ in range(4): p['hz'] = p.get('hz', 0) - s.uygula(s._coz(p, ek), *s.dip)[:, 2].min() + .002
        return s._coz(p, ek)

    def _coz(s, p, ek=None):
        g = lambda k, d=0.: p.get(k, d); B = s.B; G = {}; ez = g('ez', 1.); Rk = R3(g('ox'), g('oy'), g('don')); o = np.array([g('x'), g('y'), g('z')])

        def koy(n, R, yer=None):
            b = B[n]; a = b['ana']; j = G[a][0] @ b['p'] + G[a][1] if yer is None else yer; G[n] = (R, j - R @ b['p'])
        G['kok'] = (Rk, o)
        h = B['kalca']['p'] + [g('hx'), g('hy'), g('hz')]; R = Rk @ R3(g('kx'), g('ky'), g('kz')); koy('kalca', R, Rk @ h + o)
        R = R @ R3(g('gx') * .4, g('gy') * .4, g('gz') * .4); koy('bel', R); R = R @ R3(g('gx') * .6, g('gy') * .6, g('gz') * .6); koy('gogus', R); Rg = R
        Rb = R @ R3(g('bx'), g('by'), g('bz')); koy('bas', Rb)
        for sd, sg in (('L', 1), ('R', -1)):
            def yon(kal, il, ic=0):
                v = R3(-il) @ np.array([np.sin(np.radians(kal)) * sg, 0, -np.cos(np.radians(kal))]); return R3(0, 0, -sg * ic) @ v
            k, i, d, y = g(f'k{sd}k', 28), g(f'k{sd}i'), g(f'k{sd}d', 14), g(f'k{sd}y', 10); u = R3(0, 0, -sg * g(f'k{sd}o')) @ yon(k, i); a = yon(k * (1 - g(f'k{sd}b', .3)), i + d, y); e = yon(k * (1 - g(f'k{sd}b', .3)) + g(f'k{sd}s'), i + d + g(f'k{sd}e', 4), y)
            for n, w in (('kolU', u), ('kolA', a), ('el', e)): b = B[n + sd]; ek_ = b['u'] - b['p']; koy(n + sd, Rg @ arasi(ek_, w) @ rv(ek_ / np.linalg.norm(ek_) * np.radians(sg * g(f'k{sd}t') * dict(kolU=.12, kolA=.55, el=1.)[n])))
            # bacak: ayak hedefinden iki eklemli çözüm
            U, A, Y = B['bacU' + sd], B['bacA' + sd], B['ayak' + sd]; Rh, th = G['kalca']; kp = Rh @ U['p'] + th; F_ = Rk if not g('ayak_serbest') else Rh
            Ray = R3(g(f'a{sd}p'), 0, sg * g(f'a{sd}d')); hed = Rk @ (Y['p'] + np.array([g(f'a{sd}x') * sg, g(f'a{sd}y'), g(f'a{sd}z')])) + (o if not g('yerde') else 0); l1, l2 = np.linalg.norm(A['p'] - U['p']), np.linalg.norm(Y['p'] - A['p']); tz = ((s.taban[sd] - Y['p']) @ (Rk @ Ray)[2]).min() + hed[2]; hed = hed + [0, 0, max(0, -tz)]; w = hed - kp; L = np.linalg.norm(w); mx = (l1 + l2) * 1.0; esn = max(1., min(L / mx, 1.22)); l1, l2 = l1 * esn, l2 * esn; L_ = np.clip(L, abs(l1 - l2) + 1e-3, l1 + l2 - 1e-5); w = w / L
            on = Rh @ np.array([sg * .18, -1, 0]) if not g('otur') else np.array([sg * .35, -.2, 1.]); on = on - w * (on @ w); on /= np.linalg.norm(on); c = (l1 * l1 + L_ * L_ - l2 * l2) / (2 * l1 * L_); c = np.clip(c, -1, 1); dz = kp + w * l1 * c + on * l1 * np.sqrt(1 - c * c); bl = kp + w * L_
            Ru = Rh @ arasi(U['u'] - U['p'], Rh.T @ (dz - kp)); Ra = Rh @ arasi(A['u'] - A['p'], Rh.T @ (bl - dz)); koy('bacU' + sd, Ru, kp); koy('bacA' + sd, Ra, dz); koy('ayak' + sd, Rk @ Ray, bl)
        for n, z in s.Z.items():
            R = G[B[z[0]]['ana']][0]
            for i, b in enumerate(z):
                R = R @ (rv(ek[b]) if ek is not None and b in ek else np.eye(3)) @ R3(*[g(f'{n}:{x}') + g(f'{b}:{x}') for x in 'xyz']); koy(b, R)
        if 'kuyruk' in s.Z: s._kuyruk_yer(G)
        if ez != 1.:                                                  # ezilme ve uzama: yerden, hacim korunur
            S = np.diag([ez ** -.5, ez ** -.5, ez]); o_ = o * [1, 1, 0] + [0, 0, g('z') if not g('yerde') else 0]; G = {n: (S @ R, S @ (t - o_) + o_) for n, (R, t) in G.items()}
        return G

    def _kuyruk_yer(s, G):
        """kuyruk yere girmesin: kökten uca sırayla yalnız gereken kadar kaldırılır"""
        z = s.Z['kuyruk']
        for _ in range(5):
            for i, n in enumerate(z):
                en = 0.; J = G[n][0] @ s.B[n]['p'] + G[n][1]
                for b, X in zip(z[i:], s.kuy[i:]):
                    if len(X): Y = X @ G[b][0].T + G[b][1]; j = Y[:, 2].argmin(); en = max(en, (.004 - Y[j, 2]) / max(np.linalg.norm((Y[j] - J)[:2]), .12)); yon = Y[j] - J if en and (.004 - Y[j, 2]) > 0 else None if not en else yon
                if en <= 0: continue
                e = np.cross([yon[0], yon[1], 0], [0, 0, 1.]); e /= np.linalg.norm(e) + 1e-9; Q = rv(e * min(en, .5) * .45)
                for b in z[i:]: R, t = G[b]; G[b] = (Q @ R, Q @ (t - J) + J)

    def uygula(s, G, v, wi, ww):
        M = np.stack([np.c_[G[n][0], G[n][1]] for n in s.sira]); A = np.einsum('ij,ijkl->ikl', ww, M[wi]); return np.einsum('ikl,il->ik', A[:, :, :3], v) + A[:, :, 3]

    def zincir_coz(s, pozlar, fps, dongu, ayar):
        """eklerin kendiliğinden gecikmesi: her kemiğin ucu, taşıyıcısının ivmesine yaylı bir sarkaç gibi yanıt verir. pozlar: kare listesi → kare başına {kemik: dönüş vektörü}"""
        n = len(pozlar); FK = [s.coz(p) for p in pozlar]; out = [dict() for _ in range(n)]; alt = 6; dt = 1 / fps / alt
        for ad, z in s.Z.items():
            f0, ze, kz, li = next((ayar[k] for k in ayar if ad.startswith(k)), (2.2, .32, 1., 26))      # doğal sıklık (Hz), sönüm, kazanç, sınır (°)
            ana = s.B[z[0]]['ana']; hep = np.zeros(3)
            for i, b in enumerate(z):
                P = np.array([G[ana][0] @ s.B[b]['u'] + G[ana][1] for G in FK]); Rm = np.array([G[ana][0] for G in FK]); k = np.arange(-1, n + 1); k = k % n if dongu else np.clip(k, 0, n - 1)
                a = (P[k[2:]] - 2 * P[k[1:-1]] + P[k[:-2]]) * fps * fps; a = np.array([Rm[j].T @ a[j] for j in range(n)]); 
                if not dongu: a[[0, -1]] = 0
                d = s.B[b]['u'] - s.B[z[0]]['p']; L = np.linalg.norm(d); F = -np.cross(d / L, a) * kz * .055 / (1 + .0 * i); w0 = 2 * np.pi * f0 * (1 - .13 * i); x = np.zeros(3); hz = np.zeros(3); son = None
                for tur in range(4 if dongu else 1):
                    X = []
                    for j in range(n):
                        for _ in range(alt): hz = hz + dt * (w0 * w0 * (F[j] - x) - 2 * ze * w0 * hz); x = x + dt * hz
                        X.append(x.copy())
                for j in range(n): q = X[j]; m_ = np.linalg.norm(q); lim = np.radians(li); out[j][b] = q * (lim * np.tanh(m_ / lim) / max(m_, 1e-9)) * (.55 if i else .75)
        return out

    # ---- yüz
    def yuz(s, p):
        """yüz pozundan göz + kapak ağları (dinlenme uzayında) ve ağız/yanak biçimi için ayar"""
        import copy
        g, rk, ust, alt, eg, kal = s.m.yuz; out = []
        for sd, n in ((1, 'L'), (-1, 'R')):
            q = dict(g); q['bak'] = (p.get('gx_', 0) , p.get('gz_', 0)); b = p.get('bb', 1.); bb = g.get('bebek', (.62, .62)); q['bebek'] = (bb[0] * b, bb[1] * b); a = np.clip(p.get('kp' + n, 1.), 0, 1.25); al = np.clip(p.get('al', 0.), 0, 1); el = 20 - 24 * al      # al: alt kapağın kalkması (gülen göz)
            out.append(goz(q, sd)); u = -el - 5 * np.clip(1 - a * 2, 0, 1) + (ust + el) * a; A = alt + (el + 1 - alt) * np.clip(max(al * .75, 1 - a), 0, 1) if a < .995 or al > 0 else alt; k = kapak(q | dict(bak=(0, 0)), sd, rk, u, A, eg * a + p.get('ke', 0.), kal, kav=.50 * al * al * np.clip(1.15 - a, 0, 1)); out += k; bs = 1 - .26 * np.clip(1 - a, 0, 1) ** 1.5      # kapanan göz içeri yatar, top gibi kalmaz
            for v_, *_ in out[-3:]: on_ = v_[:, 1] < g['c'][1]; v_[on_, 1] = g['c'][1] + (v_[on_, 1] - g['c'][1]) * bs
        for i, (v, f, c, q) in enumerate(out):                         # kapanınca kirpik çizgisi belirir
            al = p.get('al', 0.)
            if i % 3: a = p.get('kp' + 'LR'[i // 3], 1.); k = np.clip((.55 - a) / .4, 0, 1) * (np.repeat(np.arange(26), 64) < (4 if al > .5 else 5))[:, None] * (1. if i % 3 == 1 else .8); out[i] = (v, f, c * (1 - k) + np.array([.13, .09, .20]) * k, q)
        return [(s.m.donus(v), f, c, q) for v, f, c, q in out]

    def agiz(s, v, p):
        """gülümseme biçimi: aw en, ah açıklık, ag kavis, yn yanak; yalnız ağız çevresi oynar"""
        a = s.m.agz if hasattr(s.m, 'agz') else next(q for q in s.m.P if q.tip == 'm'); c = s.m.donus(a.c); H, W, gl = a.h, a.w, a.gul; X, Z = v[:, 0] / W, v[:, 2] - c[2] - gl * np.clip(v[:, 0] / W, -1.6, 1.6) ** 2; on = smooth(c[1] + .17, c[1] + .07, v[:, 1]); q = np.sqrt((X / 1.05) ** 2 + ((Z + .45 * H) / (.95 * H)) ** 2); w = smooth(2.5, 1.0, q) * on
        aw, ah, ag = p.get('aw', 1.), p.get('ah', 1.), p.get('ag', 0.); o = v.copy(); o[:, 0] += w * v[:, 0] * (aw - 1); o[:, 2] += w * (Z * (ah - 1) + ag * gl * (np.clip(X, -1.5, 1.5) ** 2 - .35)); y = p.get('yn', 0.)
        if y: g = s.m.yuz[0]; k = s.m.donus(np.array(g['c'])); r = g['r']; e = np.exp(-(((np.abs(v[:, 0]) - k[0] * 1.10) / (r * .95)) ** 2 + ((v[:, 2] - k[2] + r * 1.55) / (r * .60)) ** 2)) * on_yuz(v, k); o[:, 2] += e * y * .022; o[:, 1] -= e * y * .012
        return o


def on_yuz(v, k): return smooth(k[1] + .28, k[1] + .10, v[:, 1])


def anahtar(K, sure, n, dongu=False):
    """anahtar pozlar [(sn, {..})] → n kare; değinilmeyen değer son yazılanda kalır (taşmasız eğri)"""
    ad = sorted({k for _, p in K for k in p}); t = np.linspace(0, sure, n, endpoint=not dongu); V = {}
    for k in ad:
        x, y = [], []
        for sn, p in K:
            if k in p: x.append(sn); y.append(p[k])
        if x[0] > 0: x.insert(0, 0.); y.insert(0, y[-1] if dongu else VARS.get(k, 0.))
        if x[-1] < sure: x.append(sure); y.append(y[0] if dongu else y[-1])
        V[k] = PchipInterpolator(x, y)(t) if len(x) > 1 else np.full(n, y[0])
    return [{k: float(V[k][i]) for k in ad} for i in range(n)]


VARS = dict(ez=1., kpL=1., kpR=1., bb=1., aw=1., ah=1., kLk=28, kRk=28, kLd=14, kRd=14, kLy=10, kRy=10)
