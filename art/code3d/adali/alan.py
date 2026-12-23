"""Adalı modelleri için yontma araçları: işaretli uzaklık alanı (SDF), gürültü, renk. Yalnız numpy/scipy/skimage.
Birim metre; Blender ekseni: x yan (+x karakterin SOLU), −y ön, z yukarı, zemin z = 0."""
import numpy as np
from skimage.measure import marching_cubes
from scipy.ndimage import map_coordinates

A = np.asarray


def hexc(h): return np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)]) / 255.


def smooth(a, b, x):
    t = np.clip((np.asarray(x, float) - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


def mix(a, b, t):
    a, b = np.asarray(a, float), np.asarray(b, float); t = np.asarray(t, float)
    if t.ndim and (a.ndim > 1 or b.ndim > 1 or t.ndim >= 1): t = t[..., None]
    return a + (b - a) * t


_rng = np.random.default_rng(7); _N = _rng.random((48, 48, 48)).astype(np.float32)


def noise(p, s, seed=0):
    """0..1 yumuşak gürültü; s: dalga boyu (m)."""
    q = np.asarray(p) / s + seed * 7.31 + 100
    return map_coordinates(_N, q.T, order=1 if len(q) > 3e6 else 3, mode='grid-wrap', prefilter=False)


def fbm(p, s, seed=0, k=3):
    return sum(noise(p, s / 2 ** i, seed + i) * .5 ** i for i in range(k)) / sum(.5 ** i for i in range(k))


def spots(p, cell, seed=0, dens=1.0):
    """Dağınık benek: en yakın rastgele noktaya uzaklık / hücre (0 merkez) ve noktanın rastgele değeri."""
    q = np.asarray(p) / cell; b = np.floor(q).astype(int); best = np.full(len(q), 9.); val = np.zeros(len(q))
    for dx in (-1, 0, 1):
        for dy in (-1, 0, 1):
            for dz in (-1, 0, 1):
                c = b + [dx, dy, dz]; h = [np.modf(np.sin(c @ np.array(k) + seed) * 43758.5453)[0] % 1 for k in ((12.9898, 78.233, 37.719), (39.346, 11.135, 83.155), (73.156, 52.235, 9.151), (27.17, 61.7, 45.3))]
                d = np.linalg.norm(q - (c + np.stack(h[:3], 1)), axis=1); d = np.where(h[3] < dens, d, 9); m = d < best; best[m] = d[m]; val[m] = h[3][m]
    return best, val


def spline(pts, n):
    """Catmull-Rom, uzunluğa göre eşit aralıklı n nokta (ilk 3 sütun konum; fazlası yarıçap vb.)."""
    p = np.asarray(pts, float); q = np.vstack([2 * p[0] - p[1], p, 2 * p[-1] - p[-2]]); out = []
    for i in range(1, len(q) - 2):
        t = np.linspace(0, 1, 24, endpoint=False)[:, None]; a, b, c, d = q[i - 1:i + 3]
        out.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t ** 2 + (3 * b - a - 3 * c + d) * t ** 3))
    out = np.vstack(out + [p[-1:]]); s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(out[:, :3], axis=0), axis=1))]; u = np.linspace(0, s[-1], n)
    return np.stack([np.interp(u, s, out[:, k]) for k in range(out.shape[1])], 1)


def rot(rx=0, ry=0, rz=0):
    """Derece; önce x, sonra y, sonra z."""
    a, b, c = np.radians([rx, ry, rz]); ca, sa, cb, sb, cc, sc = np.cos(a), np.sin(a), np.cos(b), np.sin(b), np.cos(c), np.sin(c)
    return A([[cc, -sc, 0], [sc, cc, 0], [0, 0, 1]]) @ A([[cb, 0, sb], [0, 1, 0], [-sb, 0, cb]]) @ A([[1, 0, 0], [0, ca, -sa], [0, sa, ca]])


class Field:
    def __init__(self, lo, hi, h):
        self.lo = A(lo, float); self.h = h; self.n = np.ceil((A(hi) - lo) / h).astype(int) + 1; self.d = np.full(self.n, 9., np.float32)

    def _box(self, lo, hi):
        a = np.clip(np.floor((lo - self.lo) / self.h).astype(int), 0, self.n); b = np.clip(np.ceil((hi - self.lo) / self.h).astype(int) + 1, 0, self.n)
        g = [(self.lo[k] + np.arange(a[k], b[k]) * self.h).astype(np.float32) for k in range(3)]
        return tuple(slice(i, j) for i, j in zip(a, b)), np.meshgrid(*g, indexing='ij', sparse=True)

    def join(self, s, d, k, cut=False):
        a = self.d[s]
        if a.size == 0: return
        if cut:
            m = np.maximum(k - np.abs(a + d), 0) / max(k, 1e-6); self.d[s] = np.maximum(a, -d) + m ** 3 * k / 6
        else:
            m = np.maximum(k - np.abs(a - d), 0) / max(k, 1e-6); self.d[s] = np.minimum(a, d) - m ** 3 * k / 6

    def ell(self, c, r, k=.05, R=None, cut=False):
        c = A(c, float); r = A(r, float) * np.ones(3); q = r.max() + k + .03; s, (x, y, z) = self._box(c - q, c + q); x, y, z = x - c[0], y - c[1], z - c[2]
        if R is not None: x, y, z = (R[0, i] * x + R[1, i] * y + R[2, i] * z for i in range(3))
        k0 = np.sqrt((x / r[0]) ** 2 + (y / r[1]) ** 2 + (z / r[2]) ** 2); k1 = np.sqrt((x / r[0] ** 2) ** 2 + (y / r[1] ** 2) ** 2 + (z / r[2] ** 2) ** 2) + 1e-6
        self.join(s, (k0 * (k0 - 1) / k1).astype(np.float32), k, cut); return self

    def tube(self, pts, n=12, k=.03, flat=None, cut=False):
        """pts: (x, y, z, r) denetim noktaları. flat=(yön, oran): kesit o yönde basılır."""
        c = spline(pts, n * 3) if n else A(pts, float); r = c[:, 3]; c = c[:, :3]; pad = r.max() * 1.05 + k + .02; s, (x, y, z) = self._box(c.min(0) - pad, c.max(0) + pad); best = None
        if flat is not None: f = A(flat[0], float); f = f / np.linalg.norm(f)
        for i in range(len(c) - 1):
            a, ab = c[i], c[i + 1] - c[i]; L = ab @ ab + 1e-9; px, py, pz = x - a[0], y - a[1], z - a[2]; t = np.clip((px * ab[0] + py * ab[1] + pz * ab[2]) / L, 0, 1)
            qx, qy, qz = px - t * ab[0], py - t * ab[1], pz - t * ab[2]
            if flat is not None: g = (1 / flat[1] - 1) * (qx * f[0] + qy * f[1] + qz * f[2]); qx, qy, qz = qx + g * f[0], qy + g * f[1], qz + g * f[2]
            d = np.sqrt(qx * qx + qy * qy + qz * qz) - (r[i] + (r[i + 1] - r[i]) * t); best = d if best is None else np.minimum(best, d)
        self.join(s, best.astype(np.float32) * (flat[1] ** .5 if flat else 1), k, cut); return self

    def apply(self, fn):
        """fn(d, x, y, z) → d: serbest işlem (düzlem kesimi, kabuk)."""
        g = [(self.lo[k] + np.arange(self.n[k]) * self.h).astype(np.float32) for k in range(3)]; self.d = np.asarray(fn(self.d, *np.meshgrid(*g, indexing='ij', sparse=True)), np.float32); return self

    def soft(self, s=1.):
        from scipy.ndimage import gaussian_filter
        self.d = gaussian_filter(np.minimum(self.d, 6 * self.h), s); return self

    def sample(self, p, out=.2):
        return map_coordinates(self.d, ((A(p) - self.lo) / self.h).T, order=1, mode='constant', cval=out)

    def grad(self, p):
        e = self.h; g = np.stack([self.sample(p + o * e) - self.sample(p - o * e) for o in np.eye(3)], 1); return g / (np.linalg.norm(g, axis=1)[:, None] + 1e-9)

    def mesh(self, step=1):
        d = self.d[::step, ::step, ::step]; d = np.pad(d, 1, constant_values=.1); v, f, _, _ = marching_cubes(d, 0., spacing=(self.h * step,) * 3); return v + self.lo - self.h * step, f


def normals(v, f):
    n = np.zeros_like(v); fn = np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]])
    for k in range(3): np.add.at(n, f[:, k], fn)
    return n / (np.linalg.norm(n, axis=1)[:, None] + 1e-12)


def grid(nu, nv, closed=True):
    f = []
    for j in range(nv - 1):
        for i in range(nu if closed else nu - 1): a, b = j * nu + i, j * nu + (i + 1) % nu; f += [(a, b, b + nu), (a, b + nu, a + nu)]
    return A(f)


def grid_uv(nu, nv, closed=True):
    """Kapalı şerit için yüz köşesi başına uv (dikişte sarma)."""
    f = []; N = nu if closed else nu - 1
    for j in range(nv - 1):
        for i in range(N): u0, u1, v0, v1 = i / N, (i + 1) / N, j / (nv - 1), (j + 1) / (nv - 1); f += [((u0, v0), (u1, v0), (u1, v1)), ((u0, v0), (u1, v1), (u0, v1))]
    return A(f)
