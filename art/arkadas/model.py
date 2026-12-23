"""Arkadaş taslakları için genel kurucu: yumuşak birleşen parçalar (her parçanın kendi rengi ve tüy boyu) → ağ + renk + tüy telleri.

Eksen Blender'ınki: x yan, −y ön, z yukarı; ölçü metre, boy 1,70. Yalnız numpy; çizim ciz.py'de."""
import os, sys, numpy as np
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'okti'))
from sdf import spline, subdivide, normals                      # ortak araçlar
from skimage.measure import marching_cubes
from scipy.spatial import cKDTree


def hexc(s): return np.array([int(s[i:i + 2], 16) for i in (0, 2, 4)]) / 255.
def smooth(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def mix(a, b, t): t = np.asarray(t)[..., None]; return a * (1 - t) + b * t


def rot(rx=0, ry=0, rz=0):
    a, b, c = np.radians([rx, ry, rz]); X = np.array([[1, 0, 0], [0, np.cos(a), -np.sin(a)], [0, np.sin(a), np.cos(a)]]); Y = np.array([[np.cos(b), 0, np.sin(b)], [0, 1, 0], [-np.sin(b), 0, np.cos(b)]]); Z = np.array([[np.cos(c), -np.sin(c), 0], [np.sin(c), np.cos(c), 0], [0, 0, 1]])
    return Z @ Y @ X


class Parca:
    def __init__(s, tip, renk, k, tuy, ad, ayna, **g): s.tip, s.renk, s.k, s.tuy, s.ad, s.ayna = tip, renk, k, tuy, ad, ayna; s.__dict__.update(g)

    def kutu(s):
        p = s.k + .02
        if s.tip == 'e': R = np.sqrt((s.R * s.r) ** 2 @ np.ones(3)); return s.c - R - p, s.c + R + p
        if s.tip == 'm': q = np.array([s.w, s.derin, s.h + abs(s.gul)]) + p; return s.c - q, s.c + q
        r = s.rr.max() + p; return s.pts.min(0) - r, s.pts.max(0) + r

    def d(s, x, y, z):
        """uzaklık; borularda eğri oranı da (renk geçişi için)"""
        if s.tip == 'e':
            x, y, z = x - s.c[0], y - s.c[1], z - s.c[2]; M = s.R.T; a, b, c = (M[i, 0] * x + M[i, 1] * y + M[i, 2] * z for i in range(3))
            k0 = np.sqrt((a / s.r[0]) ** 2 + (b / s.r[1]) ** 2 + (c / s.r[2]) ** 2); k1 = np.sqrt((a / s.r[0] ** 2) ** 2 + (b / s.r[1] ** 2) ** 2 + (c / s.r[2] ** 2) ** 2) + 1e-6
            return k0 * (k0 - 1) / k1, None
        if s.tip == 'm':                                        # gülümseyen ağız: üstü kavisli, altı dolgun yarım ay; y boyunca derin
            X, Z, Y = (x - s.c[0]) / s.w, z - s.c[2], y - s.c[1]; ku = s.gul * X ** 2; e_ = np.sqrt(np.maximum(1 - X ** 2, 0)); ust = Z - ku - s.ince * e_; alt = ku - s.h * e_ - Z
            return np.maximum(np.maximum(np.maximum(ust, alt), (np.abs(X) - 1) * s.w), np.abs(Y) - s.derin), None
        best = u = None; n = len(s.pts) - 1
        for i in range(n):
            a, b = s.pts[i], s.pts[i + 1]; ab = b - a; L = ab @ ab + 1e-9; px, py, pz = x - a[0], y - a[1], z - a[2]
            t = np.clip((px * ab[0] + py * ab[1] + pz * ab[2]) / L, 0, 1); d = np.sqrt((px - t * ab[0]) ** 2 + (py - t * ab[1]) ** 2 + (pz - t * ab[2]) ** 2) - (s.rr[i] + (s.rr[i + 1] - s.rr[i]) * t)
            if best is None: best, u = d, (i + t) / n
            else: m = d < best; u = np.where(m, (i + t) / n, u); best = np.where(m, d, best)
        return best, u


class Model:
    def __init__(s, ad, lo=(-.95, -.75, -.02), hi=(.95, .75, 1.95), h=.0085): s.ad, s.lo, s.hi, s.h = ad, np.array(lo), np.array(hi), h; s.P = []; s.goz = []; s.ek = []; s.desen = None; s.zemin = True; s.tel = {}

    def e(s, c, r, renk, k=.05, aci=(0, 0, 0), tuy=0., ad='', oy=False, ayna=None):
        """elipsoit; x ≠ 0 ise kendiliğinden aynalanır. oy = oyar (ağız, kulak içi)"""
        c = np.array(c, float); s.P.append(Parca('e', renk, k, tuy, ad, abs(c[0]) > 1e-6 if ayna is None else ayna, c=c, r=np.array(r, float), R=rot(*aci), oy=oy)); return s.P[-1]

    def t(s, pts, renk, k=.04, tuy=0., ad='', n=22, ayna=None):
        q = spline(pts, n); s.P.append(Parca('t', renk, k, tuy, ad, abs(pts[-1][0]) > 1e-6 if ayna is None else ayna, pts=q[:, :3], rr=q[:, 3], oy=False)); return s.P[-1]

    def agiz(s, c, w, h, gul=.02, derin=.05, ince=.004, renk='6B1F35', k=.012, tuy=0.):
        s.P.append(Parca('m', renk, k, tuy, 'agiz', False, c=np.array(c, float), w=w, h=h, gul=gul, derin=derin, ince=ince, oy=True)); return s.P[-1]

    def _aynali(s):
        for i, p in enumerate(s.P):
            yield i, p, 1
            if p.ayna: yield i, p, -1

    def sdf(s, v):
        """noktalarda uzaklık (parçalar sırayla, kurucuyla aynı birleşme)"""
        v = np.atleast_2d(v); D = np.full(len(v), 9.)
        for i, p, sd in s._aynali():
            d = p.d(v[:, 0] * sd, v[:, 1], v[:, 2])[0]; k = p.k; m = np.maximum(k - np.abs(D + d if p.oy else D - d), 0) / k; D = np.maximum(D, -d) + m ** 3 * k / 6 if p.oy else np.minimum(D, d) - m ** 3 * k / 6
        return D

    def on(s, x, z, y0=-.9):
        """(x, z) hizasında yüzün en ön noktası (y)"""
        y = np.linspace(y0, .3, 1400); return y[np.argmax(s.sdf(np.c_[np.full(1400, x), y, np.full(1400, z)]) < 0)]

    def gozler(s, x, z, r, cik=.5, **g):
        """göz yerini yüzeyden bulur; cik = yarıçapın ne kadarı dışarıda"""
        q = dict(c=(x, s.on(x, z) + r * (.92 - cik), z), r=r, **g); s.goz.append(q); return q

    def kur(s, sub=0):
        n = np.ceil((s.hi - s.lo) / s.h).astype(int) + 1; g = [(s.lo[i] + np.arange(n[i]) * s.h).astype(np.float32) for i in range(3)]; D = np.full(n, 9., np.float32)
        for i, p, sd in s._aynali():
            lo, hi = p.kutu()
            if sd < 0: lo, hi = lo * [1, 1, 1], hi * [1, 1, 1]; lo[0], hi[0] = -hi[0], -lo[0]
            a = np.clip(((lo - s.lo) / s.h).astype(int), 0, n); b = np.clip(((hi - s.lo) / s.h).astype(int) + 2, 0, n); S = tuple(slice(i_, j_) for i_, j_ in zip(a, b)); x, y, z = np.meshgrid(*[g[q][S[q]] for q in range(3)], indexing='ij', sparse=True)
            d = p.d(x * sd, y, z)[0].astype(np.float32); o = D[S]; k = p.k
            if p.oy: m = np.maximum(k - np.abs(o + d), 0) / k; D[S] = np.maximum(o, -d) + m ** 3 * k / 6
            else: m = np.maximum(k - np.abs(o - d), 0) / k; D[S] = np.minimum(o, d) - m ** 3 * k / 6
        if s.zemin: zz = np.broadcast_to(g[2] - .003, D.shape); m = np.maximum(.02 - np.abs(D + zz), 0) / .02; D = np.maximum(D, -zz) + m ** 3 * .02 / 6
        v, f, _, _ = marching_cubes(D, 0); v = v * s.h + s.lo; f = f[:, ::-1] if _ters(v, f) else f
        e = np.vstack([f[:, [0, 1]], f[:, [1, 2]], f[:, [2, 0]]])
        dg = np.bincount(e[:, 0], minlength=len(v))[:, None]
        for w in (.5, -.52) * 3: v = v + w * (np.stack([np.bincount(e[:, 0], v[e[:, 1], q], len(v)) for q in range(3)], 1) / dg - v)          # Taubin: basamak gider, hacim kalır
        for _ in range(sub): v, f = subdivide(v, f)
        s.v, s.f, s.n = v, f, normals(v, f); s._boya(); return s

    def _boya(s):
        v = s.v; ds, cs, ts, ad = [], [], [], []
        for i, p, sd in s._aynali():
            q = v * [sd, 1, 1]; d, u = p.d(q[:, 0], q[:, 1], q[:, 2]); d = np.abs(d) - .004 if p.oy else d; r = p.renk
            c = r(q, u) if callable(r) else np.broadcast_to(hexc(r), v.shape) if isinstance(r, str) else mix(hexc(r[0]), hexc(r[1]), smooth(r[2] if len(r) > 2 else 0, r[3] if len(r) > 3 else 1, u if u is not None else np.zeros(len(v))))
            if p.oy: oyuk = getattr(s, '_oy', []) + [(d, c)]; s._oy = oyuk; continue
            ds.append(d); cs.append(c); ts.append(np.broadcast_to(p.tuy(q, u) if callable(p.tuy) else p.tuy, len(v))); ad.append(p.ad)
        ds = np.array(ds); W = np.exp(-(ds - ds.min(0)) / .008); W /= W.sum(0); s.c = np.einsum('ij,ijk->jk', W, np.array(cs)); s.tb = (W * np.array(ts)).sum(0); s.yakin = np.array(ad)[ds.argmin(0)]
        for d, c in getattr(s, '_oy', []): k = smooth(.006, -.001, d); s.c = mix(s.c, c, k); s.tb = s.tb * (1 - k)
        for g in s.goz:                                         # göz çevresinde tüy yok, sonra kısa
            for sd in (1, -1): s.tb = s.tb * (.12 + .88 * smooth(g['r'] * 1.08, g['r'] * 1.75, np.linalg.norm(v - np.array(g['c']) * [sd, 1, 1], axis=1))) * (np.linalg.norm(v - np.array(g['c']) * [sd, 1, 1], axis=1) > g['r'] * 1.02)
        if s.desen: s.desen(s)
        s.c = np.clip(s.c, 0, 1)

    def tuyler(s, n=90000, adim=6, yon=(0, .35, -1.), kalk=.55, tutam=.010, tutma=.55, yercekimi=.35, titre=.22, tohum=7, kirpik=.0):
        """tüy telleri: (n, adım, 3) noktalar + renk. yon: tarama yönü; kalk: yüzeyden kalkma; tutam: tutam aralığı."""
        rng = np.random.default_rng(tohum); T = s.v[s.f]; ar = np.linalg.norm(np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]), axis=1); L = s.tb[s.f].mean(1); ar = ar * np.clip(L / .012, 0, 1) ; ar = ar * (L > .0015)
        if ar.sum() <= 0: return None
        i = rng.choice(len(ar), n, p=ar / ar.sum()); a, b = rng.random((2, n)); m = a + b > 1; a[m], b[m] = 1 - a[m], 1 - b[m]; w = np.stack([1 - a - b, a, b], 1); F = s.f[i]
        o = (s.v[F] * w[..., None]).sum(1); nr = (s.n[F] * w[..., None]).sum(1); nr /= np.linalg.norm(nr, axis=1)[:, None]; c = (s.c[F] * w[..., None]).sum(1); ln = (s.tb[F] * w).sum(1) * rng.uniform(.72, 1.12, n)
        y = s.akis(o, nr) if hasattr(s, 'akis') else np.broadcast_to(np.array(yon, float), o.shape); tg = y - nr * (y * nr).sum(1)[:, None]; tg /= np.linalg.norm(tg, axis=1)[:, None] + .15
        q = _gurultu(o, rng, .09) * .55 + rng.normal(0, titre, o.shape); d = nr * kalk + tg + q; d += nr * np.maximum(.12 - (d * nr).sum(1), 0)[:, None]; d /= np.linalg.norm(d, axis=1)[:, None]
        t = np.linspace(0, 1, adim)[None, :, None]; g = np.array([0, 0, -1.]) * yercekimi; P = o[:, None] - nr[:, None] * .002 + d[:, None] * ln[:, None, None] * t + (g + tg * .35)[:, None] * ln[:, None, None] * t ** 2 * .6
        ti = rng.choice(n, max(int(ar.sum() / 2 / tutam ** 2), 8)); D, j = cKDTree(o[ti]).query(o); k = tutma * rng.uniform(.4, 1.15, n)                                  # tutam: uçlar komşu bir telin ucuna toplanır
        ok = ((nr * nr[ti[j]]).sum(1) > .6); P = P + (P[ti[j]] - P) * (np.clip(k, 0, .95) * ok)[:, None, None] * t ** 1.6
        c = np.clip(c * rng.normal(1, .055, n)[:, None] + rng.normal(0, .012, (n, 1)), 0, 1); return P, c, ln


def _gurultu(p, rng, l):
    k = rng.normal(0, 1 / l, (3, 5, 3)); f = rng.uniform(0, 6.28, (3, 5)); return np.stack([np.sin(p @ k[i].T + f[i]).mean(1) for i in range(3)], 1) * 1.6


def _ters(v, f): a, b, c = v[f[:, 0]], v[f[:, 1]], v[f[:, 2]]; return (a * np.cross(b, c)).sum() < 0
